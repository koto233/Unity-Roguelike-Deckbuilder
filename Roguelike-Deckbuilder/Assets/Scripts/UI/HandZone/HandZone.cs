using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LitFramework.EventBus;
using LitFramework.ObjectPool;
using UnityEngine;

public partial class HandZone : MonoBehaviour
{
    [SerializeField] private FanLayout _fanLayout;
    [SerializeField] private Transform _handContainer;
    [SerializeField] private Transform _cardDetailTrans;
    private readonly Dictionary<int, HandCard> _cardItems = new();
    private readonly HashSet<int> _pendingAddCards = new();
    private ObjectPoolService _poolService;
    private BattleView _battleWindow;
    private CancellationTokenSource _fxCts;
    private bool _isClosing;

    public event Action<Card> OnAnyCardPlay;
    public event Action<Card, Vector2> OnAnyCardDragStart;
    public event Action<Card> OnAnyCardDragEnd;
    public event Action<Enemy, Vector2> OnAnyCardDrag;
    public event Action<Card> OnAnyCardDown;
    public event Action OnAnyCardUp;

    private struct CardLayoutSnapshot
    {
        public Vector2 Position;
        public Quaternion Rotation;
    }

    public void Init(ObjectPoolService poolService, BattleView battleWindow)
    {
        _poolService = poolService;
        _battleWindow = battleWindow;
        _cardItems.Clear();
        _pendingAddCards.Clear();

        if (_fxCts != null)
        {
            _fxCts.Cancel();
            _fxCts.Dispose();
        }
        _fxCts = new CancellationTokenSource();
        _isClosing = false;
        _cardDetailTrans.gameObject.SetActive(false);
    }

    public void RefreshHand(
        IReadOnlyList<Card> handCards,
        IReadOnlyList<Card> changedCards,
        ChangeType type,
        bool isExhausted = false)
    {
        switch (type)
        {
            case ChangeType.Remove:
                HandleRemoveCards(changedCards, isExhausted);
                break;

            case ChangeType.Add:
                HandleAddCards(changedCards);
                break;

            case ChangeType.Refresh:
                RebuildUI(handCards);
                break;
        }
    }

    private void HandleAddCards(IReadOnlyList<Card> changedCards)
    {
        var previousLayout = CaptureLayouts();

        var added = new List<HandCard>();
        foreach (var card in changedCards)
        {
            if (_cardItems.ContainsKey(card.InstanceId)) continue;
            var uiCard = CreateCard(card);
            _cardItems.Add(card.InstanceId, uiCard);
            added.Add(uiCard);
        }

        if (added.Count == 0) return;

        _fanLayout.Refresh();
        foreach (var item in _cardItems.Values)
        {
            if (IsInHandContainer(item))
                item.OnLayoutComplete();
        }

        // 已经在手里的牌平滑滑到新位置，新牌做弹出动画
        AnimateExistingCards(previousLayout);
        PlayAddAnimations(added);
    }

    private void HandleRemoveCards(IReadOnlyList<Card> changedCards, bool isExhausted)
    {
        var previousLayout = CaptureLayouts();
        var removedItems = new List<HandCard>();
        var pendingRemovedItems = new List<HandCard>();

        foreach (var card in changedCards)
        {
            if (_cardItems.TryGetValue(card.InstanceId, out var item))
            {
                _cardItems.Remove(card.InstanceId);
                bool wasPending = _pendingAddCards.Remove(card.InstanceId);
                // 拖拽/按压动画先停掉，再交给离场动画处理
                item.transform.DOKill();
                item.transform.SetParent(transform.parent, worldPositionStays: true);
                if (wasPending)
                    pendingRemovedItems.Add(item);
                else
                    removedItems.Add(item);
            }
        }

        if (removedItems.Count == 0 && pendingRemovedItems.Count == 0) return;

        if (_cardDetailTrans.gameObject.activeSelf && _cardDetailTrans.childCount == 0)
            _cardDetailTrans.gameObject.SetActive(false);

        _fanLayout.Refresh();
        foreach (var item in _cardItems.Values)
        {
            if (IsInHandContainer(item))
                item.OnLayoutComplete();
        }

        // 剩余手牌平滑归位
        AnimateExistingCards(previousLayout);

        // 还在等待飞入的牌尚未显示过，直接回池，不需要再播放离场动画
        foreach (var item in pendingRemovedItems)
            ReturnCardToPool(item);

        foreach (var item in removedItems)
            PlayRemoveAnimation(item, isExhausted);
    }

    private Dictionary<int, CardLayoutSnapshot> CaptureLayouts()
    {
        var snapshots = new Dictionary<int, CardLayoutSnapshot>();
        foreach (var kv in _cardItems)
        {
            if (_pendingAddCards.Contains(kv.Key)) continue;
            if (!IsInHandContainer(kv.Value)) continue;
            var rect = (RectTransform)kv.Value.transform;
            snapshots[kv.Key] = new CardLayoutSnapshot
            {
                Position = rect.anchoredPosition,
                Rotation = rect.localRotation
            };
        }
        return snapshots;
    }

    private bool IsInHandContainer(HandCard item)
    {
        return item != null && item.transform.parent == _handContainer;
    }

    private void AnimateExistingCards(Dictionary<int, CardLayoutSnapshot> previousLayout)
    {
        if (previousLayout == null || previousLayout.Count == 0) return;

        foreach (var kv in _cardItems)
        {
            if (!previousLayout.TryGetValue(kv.Key, out var oldLayout)) continue;
            if (_pendingAddCards.Contains(kv.Key)) continue;
            if (!IsInHandContainer(kv.Value)) continue;

            var rect = (RectTransform)kv.Value.transform;
            Vector2 targetPos = rect.anchoredPosition;
            Quaternion targetRot = rect.localRotation;

            bool changed = (targetPos - oldLayout.Position).sqrMagnitude > 0.01f
                           || Quaternion.Angle(targetRot, oldLayout.Rotation) > 0.01f;
            if (!changed) continue;

            rect.DOKill();
            rect.localScale = Vector3.one;
            rect.anchoredPosition = oldLayout.Position;
            rect.localRotation = oldLayout.Rotation;
            rect.DOAnchorPos(targetPos, 0.16f).SetEase(Ease.OutCubic);
            rect.DORotateQuaternion(targetRot, 0.16f).SetEase(Ease.OutCubic);
        }
    }

    private void PlayAddAnimations(List<HandCard> items)
    {
        if (items == null || items.Count == 0) return;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item == null) continue;

            int cardId = item.Card.InstanceId;
            _pendingAddCards.Add(cardId);

            item.transform.DOKill();
            // 先隐藏真实手牌（保持 active 以便 FanLayout 正常排版），等飞行特效到达后再显示并放大
            item.transform.localScale = Vector3.zero;
            PlayAddAnimationAsync(cardId, item, i * 0.05f).Forget();
        }
    }

    private async UniTask PlayAddAnimationAsync(int cardId, HandCard item, float delay)
    {
        var token = CurrentFxToken;
        try
        {
            if (delay > 0f)
                await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: token);

            if (!IsCurrentHandCard(cardId, item)) return;

            Vector3 targetWorldPos = item.transform.position;
            await PlayFlyFxAsync(_battleWindow.DrawPileTrans.position, targetWorldPos, 0.18f, token);

            if (!IsCurrentHandCard(cardId, item)) return;

            // 飞行到达后才显示手牌并弹出放大
            _pendingAddCards.Remove(cardId);
            item.transform.DOKill();
            item.transform.localScale = Vector3.one * 0.82f;
            _ = item.transform.DOScale(Vector3.one, 0.16f).SetEase(Ease.OutBack);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private bool IsCurrentHandCard(int cardId, HandCard item)
    {
        return _cardItems.TryGetValue(cardId, out var current)
               && current == item
               && IsInHandContainer(item);
    }

    private async UniTask PlayFlyFxAsync(Vector3 from, Vector3 to, float duration, CancellationToken token)
    {
        var flyFx = _poolService.GetComponent<CardFlyFx>();
        if (flyFx == null) return;

        var go = flyFx.gameObject;
        try
        {
            await flyFx.FlyToTarget(from, to, transform.parent, token, duration);
        }
        finally
        {
            if (!_isClosing && go != null)
                _poolService.ReturnGameObject<CardFlyFx>(go);
        }
    }

    private void PlayRemoveAnimation(HandCard item, bool isExhausted)
    {
        if (item == null) return;
        PlayRemoveAnimationAsync(item, isExhausted).Forget();
    }

    private async UniTask PlayRemoveAnimationAsync(HandCard item, bool isExhausted)
    {
        var token = CurrentFxToken;
        try
        {
            item.transform.DOKill();

            if (isExhausted)
            {
                // 消耗牌：原地缩小消散，不飞向弃牌堆
                await item.transform.DOScale(Vector3.zero, 0.12f)
                    .SetEase(Ease.InBack)
                    .ToUniTask(cancellationToken: token);
            }
            else
            {
                await item.transform.DOScale(Vector3.zero, 0.1f)
                    .ToUniTask(cancellationToken: token);

                var flyFx = _poolService.GetComponent<CardFlyFx>();
                if (flyFx != null)
                {
                    var go = flyFx.gameObject;
                    try
                    {
                        await flyFx.FlyToTarget(
                            item.transform.position,
                            _battleWindow.DiscardPileTrans.position,
                            transform.parent, token, 0.2f);
                    }
                    finally
                    {
                        if (!_isClosing && go != null)
                            _poolService.ReturnGameObject<CardFlyFx>(go);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (!_isClosing)
                ReturnCardToPool(item);
        }
    }

    private CancellationToken CurrentFxToken => _fxCts != null ? _fxCts.Token : CancellationToken.None;

    public void CancelAnimations()
    {
        _isClosing = true;
        _pendingAddCards.Clear();
        if (_fxCts != null)
        {
            _fxCts.Cancel();
            _fxCts.Dispose();
            _fxCts = null;
        }
    }

    private HandCard CreateCard(Card card)
    {
        var go = _poolService.GetGameObject<HandCard>();
        go.transform.SetParent(_handContainer, false);

        var uiCard = go.GetComponent<HandCard>();
        var cardDisplay = CardDisplayData.FromConfig(card.Config);
        uiCard.Init(card, cardDisplay, _cardDetailTrans);
        uiCard.OnPlay += (c) => OnAnyCardPlay?.Invoke(c);
        uiCard.OnDragStart += (c, pos) => OnAnyCardDragStart?.Invoke(c, pos);
        uiCard.OnDragEnd += (c) => OnAnyCardDragEnd?.Invoke(c);
        uiCard.OnCardDrag += (c, enemy) => OnAnyCardDrag?.Invoke(c, enemy);
        uiCard.OnUp += () => OnAnyCardUp?.Invoke();
        uiCard.OnDown += (card) => OnAnyCardDown?.Invoke(card);
        return uiCard;
    }

    private void RebuildUI(IReadOnlyList<Card> handCards)
    {
        ClearHandContainer();
        _cardItems.Clear();
        foreach (var card in handCards)
        {
            var uiCard = CreateCard(card);
            _cardItems.Add(card.InstanceId, uiCard);
        }
        _fanLayout.Refresh();
        foreach (var item in _cardItems.Values)
        {
            if (IsInHandContainer(item))
                item.OnLayoutComplete();
        }
    }

    private void ClearHandContainer()
    {
        for (int i = _handContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = _handContainer.GetChild(i);
            var item = child.GetComponent<HandCard>();
            if (item != null)
                ReturnCardToPool(item);
            else
                Destroy(child.gameObject);
        }
        _cardItems.Clear();
        _pendingAddCards.Clear();
    }

    private void ReturnCardToPool(HandCard item)
    {
        if (item == null) return;
        if (item.Card != null)
            _pendingAddCards.Remove(item.Card.InstanceId);
        item.transform.DOKill();
        item.transform.SetParent(transform.parent, worldPositionStays: false);
        item.transform.localScale = Vector3.one;
        item.transform.localRotation = Quaternion.identity;
        item.gameObject.SetActive(false);
        _poolService.ReturnGameObject<HandCard>(item.gameObject);
    }

    public void RefreshHandState(int currentEnergy)
    {
        foreach (var item in _cardItems.Values)
            item.RefreshState(currentEnergy);
    }

    public void ResetCard()
    {
        foreach (var item in _cardItems.Values)
            item.ResetCard();
    }
}

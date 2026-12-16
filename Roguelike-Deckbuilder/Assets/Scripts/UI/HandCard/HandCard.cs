using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using LitFramework;
using LitFramework.Asset;
using LitFramework.UI.Core.Window;
using UnityEngine;
using UnityEngine.EventSystems;

public partial class HandCard
    : UIBase,
        IBeginDragHandler,
        IDragHandler,
        IEndDragHandler,
        IPointerDownHandler,
        IPointerUpHandler
{
    public Card Card { get; private set; }
    private Transform _cardDetailTrans;
    private Vector2 _dragStartOffset; // 开始拖拽时鼠标与卡牌的偏移
    private Vector2 _originalPos;
    private float _selectPositionY; // 拖拽时鼠标与卡牌的偏移
    private float _maxDragY = 200f;
    private Quaternion _originalRotation;
    private Transform _originalParent;
    private int _originalSiblingIndex;
    public event Action<Card> OnPlay;
    public event Action<Card, Vector2> OnDragStart;
    public event Action<Enemy, Vector2> OnCardDrag;
    public event Action<Card> OnDragEnd;
    public event Action OnUp;
    public event Action<Card> OnDown;
    private Enemy _Target;
    private bool _canUse = true;
    private bool _isScaleNormalized = false;
    private bool _isPlaying = false;
    private RectTransform _rect;
    private BattleInteractionService _battleInteraction;
    private NotificationService _noticeService;
    public void Init(Card card, CardDisplayData cardDisplay, Transform cardDetailTrans)
    {
        // 对象池会复用 HandCard，所有事件都必须重置，避免 OnUp/OnDown 累积重复订阅
        OnPlay = null;
        OnDragStart = null;
        OnCardDrag = null;
        OnDragEnd = null;
        OnUp = null;
        OnDown = null;
        _Target = null;
        _isScaleNormalized = false;
        _isPlaying = false;
        _dragStartOffset = Vector2.zero;

        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;

        _rect = GetComponent<RectTransform>();
        _cardDetailTrans = cardDetailTrans;
        RefreshUI(card, cardDisplay);
        _battleInteraction = ServiceLocator.Get<BattleInteractionService>();
        _noticeService = ServiceLocator.Get<NotificationService>();
    }

    private void OnDisable()
    {
        // 拖拽中卡牌被回收/界面关闭时，必须释放拖拽状态，否则会永久卡住交互
        if (_battleInteraction != null && _battleInteraction.DraggingCard == this)
            _battleInteraction.EndDrag();
    }

    public void OnLayoutComplete()
    {
        _originalPos = _rect.localPosition;
        _originalRotation = _rect.localRotation;
        _originalParent = transform.parent;
        _originalSiblingIndex = transform.GetSiblingIndex();
        var parentRect = _rect.parent as RectTransform;
        var localBottom = parentRect.rect.yMin;
        float cardHeight = _rect.rect.height * 1.6f;
        _selectPositionY = localBottom + cardHeight / 2f;
        _maxDragY = _originalPos.y + cardHeight / 2f;
    }

    public void RefreshUI(Card card, CardDisplayData cardDisplay)
    {
        Card = card;
        _canUse = card.CanUse;
        Color targetColor = _canUse ? Color.white : Color.red;
        b_CostText.color = targetColor;
        b_CostText.SetText(cardDisplay.EnergyCost.ToString());
        b_Icon.sprite = cardDisplay.Icon;
        b_NameText.SetText(cardDisplay.Name);
        b_DescText.SetText(cardDisplay.Description);
        b_PortraitBorder.sprite = cardDisplay.PortraitBorderSprite;
        b_Frame.sprite = cardDisplay.FrameSprite;
        b_type_text.SetText(cardDisplay.Type);
    }


    public void RefreshState(int currentEnergy)
    {
        _canUse = currentEnergy >= Card.CurrentCost;
        Color targetColor = _canUse ? Color.white : Color.red;
        // 只改变费用文字颜色；不要直接移动 transform（每次能量变化都会偏移，且 ResetCard 会跳回旧位置）
        b_CostText.color = targetColor;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!_battleInteraction.CanInteract())
            return;
        if (!_canUse)
        {
            _noticeService.ShowToast("能量不足！").Forget();
            return;
        }

        _battleInteraction.StartDrag(this);
        _Target = null;
        transform.DOKill();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _rect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localMousePos
        );
        _dragStartOffset = _rect.anchoredPosition - localMousePos;
        Vector2 localStartPos = _rect.parent.InverseTransformPoint(b_ArrowStartRoot.position);
        OnDragStart?.Invoke(Card, localStartPos);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_battleInteraction.IsDragging)
            return;
        if (_battleInteraction.DraggingCard != this)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _rect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localMousePos
        );
        Vector2 targetPos = localMousePos + _dragStartOffset;
        if (!_canUse)
        {
            targetPos.y = Mathf.Min(targetPos.y, _maxDragY);
        }
        if (Card.NeedTarget)
        {
            if (!_isScaleNormalized)
            {
                transform.DOScale(1f, 0.1f);
                _isScaleNormalized = true;
            }
            targetPos = new Vector2(_originalPos.x, _selectPositionY);
            _Target = IsOverTarget(eventData);
        }

        _rect.anchoredPosition = targetPos;
        OnCardDrag?.Invoke(_Target, localMousePos);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_isPlaying) return;
        if (!_battleInteraction.IsDragging || _battleInteraction.DraggingCard != this)
            return;

        _battleInteraction.EndDrag();
        OnDragEnd?.Invoke(Card);
        if (ShouldCancelDrag())
        {
            ResetCard();
            return;
        }
        _isPlaying = true;
        OnPlay?.Invoke(Card);
    }

    private bool ShouldCancelDrag()
    {
        return !_canUse || (Card.NeedTarget ? _Target == null : transform.localPosition.y < _maxDragY);
    }

    private Enemy IsOverTarget(PointerEventData eventData)
    {
        // int layerMask = 1 << LayerMask.NameToLayer("Target");
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (var result in results)
        {
            // ✅ 用 Tag 判断具体类型
            if (result.gameObject.CompareTag("Enemy"))
            {
                // ✅ 用 Tag 获取目标
                var enemy = result.gameObject.GetComponent<EnemyItem>();
                if (enemy != null)
                {
                    return enemy.Enemy;
                }
            }
        }
        // 判断鼠标位置是否在目标区域（由 View 层的碰撞检测负责）
        return null;
    }

    public void ResetCard()
    {
        _isPlaying = false;
        _isScaleNormalized = false;
        _Target = null;
        transform.DOKill();
        transform.DOLocalMove(_originalPos, 0.2f);
        transform.DOScale(1f, 0.1f);
        transform.DORotateQuaternion(_originalRotation, 0.1f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_isPlaying || !_battleInteraction.CanInteract())
            return;
        _cardDetailTrans.gameObject.SetActive(true);
        // Debug.Log("卡牌位置刷新" + _selectPositionY);
        transform.DOKill();
        transform.SetParent(_cardDetailTrans, worldPositionStays: true);
        transform.DOScale(1.6f, 0.1f);
        transform.DOLocalMove(
            new Vector3(transform.localPosition.x, _selectPositionY, transform.localPosition.z),
            0.1f
        );
        transform.rotation = Quaternion.Euler(0, 0, 0);
        OnDown?.Invoke(Card);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_isPlaying)
        {
            // 这张牌已经打出，HandZone 正在负责移出/飞向弃牌堆，不能在这里抢回手牌位置或 Kill 位移画
            _cardDetailTrans.gameObject.SetActive(false);
            OnUp?.Invoke();
            return;
        }

        transform.DOKill();
        transform.SetParent(_originalParent, worldPositionStays: true);
        _cardDetailTrans.gameObject.SetActive(false);
        transform.SetSiblingIndex(_originalSiblingIndex);
        _dragStartOffset = Vector2.zero;
        OnUp?.Invoke();
        if (_battleInteraction.IsDragging)
        {
            return;
        }
        ResetCard();
    }
}

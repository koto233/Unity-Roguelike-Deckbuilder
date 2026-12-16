using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using LitFramework;
using LitFramework.Config;
using LitFramework.EventBus;
using LitFramework.ObjectPool;
using UnityEngine;

public class BattlePresenter : BasePresenter<BattleView>, IHasData<BattleContext>
{
    private Enemy _currentTargetEnemy;
    private Card _selectedCard;
    private BattleContext _context;
    private readonly BattleController _controller;
    private readonly IConfigService _configService;
    private readonly Dictionary<int, int> _intentRefreshVersions = new();

    public BattlePresenter(BattleView view, BattleController controller, IConfigService configService) : base(view)
    {
        _controller = controller;
        _configService = configService;
    }

    public void SetData(BattleContext context)
    {
        _context = context;
    }

    protected override async UniTask OnInitAsync()
    {
        SubscribeEvents();
        await InitPlayer();
        await InitEnemies();
    }
    private void SubscribeEvents()
    {
        EventBus<HandChangedEvent>.Subscribe(OnHandChanged);
        EventBus<HpChangedEvent>.Subscribe(OnHpChanged);
        EventBus<EnergyChangedEvent>.Subscribe(OnEnergyChanged);
        EventBus<BlockChangedEvent>.Subscribe(OnBlockChanged);
        EventBus<PlayerMaxHpChangedEvent>.Subscribe(OnPlayerMaxHpChanged);
        EventBus<BuffAppliedEvent>.Subscribe(OnBuffApplied);
        EventBus<BuffRemovedEvent>.Subscribe(OnBuffRemoved);
        EventBus<BuffStacksChangedEvent>.Subscribe(OnBuffStacksChanged);
        EventBus<TooltipShowEvent>.Subscribe(OnHoverEvent);
        EventBus<IntentEvent>.Subscribe(OnEnemyIntentChanged);
        EventBus<FloatingTextEvent>.Subscribe(OnFloatingTextEvent);
        EventBus<DrawPileChangedEvent>.Subscribe(OnDrawPileChanged);
        EventBus<DiscardPileChangedEvent>.Subscribe(OnDiscardPileChanged);
        View.OnOpenPile += OpenPile;
        View.OnEndTurn += EndTurn;
        View.OnCardDragStartRequested += OnDragStart;
        View.OnCardDragRequested += OnDragCard;
        View.OnCardDragEndRequested += OnDragEnd;
        View.OnCardPlayRequested += OnCardPlay;
        View.OnCardDown += OnCardDown;
        View.OnCardUp += OnCardUp;

    }



    private void UnSubscribeEvents()
    {
        EventBus<HandChangedEvent>.Unsubscribe(OnHandChanged);
        EventBus<HpChangedEvent>.Unsubscribe(OnHpChanged);
        EventBus<EnergyChangedEvent>.Unsubscribe(OnEnergyChanged);
        EventBus<BlockChangedEvent>.Unsubscribe(OnBlockChanged);
        EventBus<PlayerMaxHpChangedEvent>.Unsubscribe(OnPlayerMaxHpChanged);
        EventBus<BuffAppliedEvent>.Unsubscribe(OnBuffApplied);
        EventBus<BuffRemovedEvent>.Unsubscribe(OnBuffRemoved);
        EventBus<BuffStacksChangedEvent>.Unsubscribe(OnBuffStacksChanged);
        EventBus<TooltipShowEvent>.Unsubscribe(OnHoverEvent);
        EventBus<IntentEvent>.Unsubscribe(OnEnemyIntentChanged);
        EventBus<FloatingTextEvent>.Unsubscribe(OnFloatingTextEvent);
        EventBus<DrawPileChangedEvent>.Unsubscribe(OnDrawPileChanged);
        EventBus<DiscardPileChangedEvent>.Unsubscribe(OnDiscardPileChanged);
        View.OnOpenPile -= OpenPile;
        View.OnEndTurn -= EndTurn;
        View.OnCardDragStartRequested -= OnDragStart;
        View.OnCardDragRequested -= OnDragCard;
        View.OnCardDragEndRequested -= OnDragEnd;
        View.OnCardPlayRequested -= OnCardPlay;
        View.OnCardDown -= OnCardDown;
        View.OnCardUp -= OnCardUp;

    }
    public async UniTask InitPlayer()
    {
        await View.CreatePlayerView();
        RefreshHp(_context.Player.CurrentHp, _context.Player.MaxHp, EntityType.Player, -1);
        RefreshHand(_context.Player.Hand, _context.Player.Hand, ChangeType.Add);
        RefreshBlock(0, _context.Player.Block, EntityType.Player);
        RefreshEnergy(_context.Player.Energy, _context.Player.MaxEnergy);
        RefreshDrawPileCount(_context.Player.DrawPileCount);
        RefreshDiscardPileCount(_context.Player.DiscardPileCount);
    }
    public async UniTask InitEnemies()
    {
        await View.CreateEnemyViews(_context.Enemies);
        RefreshAllEnemy();
    }

    private void EndTurn()
    {
        _controller.EndPlayerTurn();
    }


    private void OnPlayerMaxHpChanged(PlayerMaxHpChangedEvent evt)
    {

    }

    private void OnBlockChanged(BlockChangedEvent evt)
    {
        RefreshBlock(evt.OldBlock, evt.NewBlock, evt.EntityType, evt.EntityId);
    }

    private void OnHandChanged(HandChangedEvent evt)
    {
        RefreshHand(evt.Cards, evt.ChangedCards, evt.Type, evt.IsExhausted);
    }
    private void OnHpChanged(HpChangedEvent evt)
    {
        RefreshHp(evt.NewHp, evt.MaxHp, evt.EntityType, evt.EntityId);
    }
    private void OnEnergyChanged(EnergyChangedEvent evt)
    {
        RefreshEnergy(evt.CurrentEnergy, evt.MaxEnergy);

    }
    private void OnDiscardPileChanged(DiscardPileChangedEvent @event)
    {
        RefreshDiscardPileCount(@event.CurrentCount);
    }

    private void OnDrawPileChanged(DrawPileChangedEvent @event)
    {
        RefreshDrawPileCount(@event.CurrentCount);
    }
    // private void RefreshAllHp(BattleContext context)
    // {
    //     RefreshHp(context.Player.CurrentHp, context.Player.MaxHp, EntityType.Player, -1);
    // }
    public void RefreshAllEnemy()
    {
        foreach (var enemy in _context.Enemies)
        {
            View.RefreshBlock(0, enemy.Block, EntityType.Enemy, enemy.InstanceId);
            View.RefreshHp(enemy.CurrentHp, enemy.MaxHp, EntityType.Enemy, enemy.InstanceId);
        }
    }

    private void RefreshHp(int currentHp, int maxHp, EntityType entityType, int entityId)
    {
        View.RefreshHp(currentHp, maxHp, entityType, entityId);
    }

    private void RefreshBlock(int oldBlock, int newBlock, EntityType entityType, int entityId = -1)
    {
        View.RefreshBlock(oldBlock, newBlock, entityType, entityId);
    }
    private void RefreshHand(IReadOnlyList<Card> handCards, IReadOnlyList<Card> changedCards, ChangeType type, bool isExhausted = false)
    {
        _controller.UpdateCardUsability();
        View.RefreshHand(handCards, changedCards, type, isExhausted);
    }

    private void RefreshDrawPileCount(int count)
    {
        View.RefreshDrawPileCount(count);
    }

    private void RefreshDiscardPileCount(int count)
    {
        View.RefreshDiscardPileCount(count);
    }

    private void OnDragStart(Card card, Vector2 position)
    {
        // Debug.Log("OnDragStart:" + cardId);
        _selectedCard = card;
        if (card.NeedTarget)
        {
            View.ShowArrow(position, position, Vector2.up * 150);
        }
    }
    private void OnDragCard(Enemy enemy, Vector2 position)
    {

        _currentTargetEnemy = enemy;
        View.UpdateArrow(position);
        // Debug.Log("OnDragCard:" + enemy == null);
    }


    private void OnCardPlay(Card card)
    {
        if (_selectedCard != card)
        {
            Debug.LogError("拖拽的卡牌不一致");
            return;
        }
        if (!_controller.PlayCard(_selectedCard, _currentTargetEnemy))
        {
            View.ResetCard();
        }
    }
    private void OnDragEnd(Card card)
    {
        View.HideArrow();
    }

    private void RefreshEnergy(int energy, int maxEnergy)
    {
        View.RefreshEnergy(energy, maxEnergy);
    }
    private void OnCardUp()
    {
        View.ShowCardDesc("");
    }

    private void OnCardDown(Card card)
    {
        if (card.Config.HasTrait(CardTrait.Exhaust))
        {
            View.ShowCardDesc("消耗：使用后不会进入弃牌堆");
        }
        else if (card.Config.HasTrait(CardTrait.Retain))
        {
            View.ShowCardDesc("保留：回合结束后保留在手牌中");
        }
        else
        {
            View.ShowCardDesc("");
        }
    }
    /// <summary>
    /// 打开牌组 0 : 抽牌组 1 : 弃牌组 
    /// </summary>
    /// <param name="index"></param>
    private void OpenPile(int index)
    {
        var pile = _controller.GetPile(index);
        View.ClearCardsInPileUI();
        var displayData = new List<CardDisplayData>();
        foreach (var card in pile)
        {
            displayData.Add(CardDisplayData.FromConfig(card.Config));
        }
        View.SpawnCardInList(displayData);
        View.OpenPilePanel();
    }


    private void OnBuffApplied(BuffAppliedEvent evt)
    {
        RefreshOwnerBuffs(evt.Owner);
    }

    private void OnBuffRemoved(BuffRemovedEvent evt)
    {
        RefreshOwnerBuffs(evt.Owner);
    }

    private void OnBuffStacksChanged(BuffStacksChangedEvent evt)
    {
        // 可以只更新单个 Slot，但简单起见全量刷新
        RefreshOwnerBuffs(evt.Owner);
    }

    private void RefreshOwnerBuffs(CharacterBase owner)
    {
        if (owner is Player)
        {
            View.PlayerView.RefreshBuffs(owner.BuffManager.AllBuffs.ToList());
            // 玩家身上的易伤等减益会改变敌人攻击的预览伤害，刷新全部敌人的意图
            RefreshAllEnemyIntents();
        }
        else if (owner is Enemy enemy)
        {
            var enemyView = View.GetEnemyView(enemy.InstanceId);
            enemyView?.RefreshBuffs(owner.BuffManager.AllBuffs.ToList());
            // 敌人的力量/虚弱/缩小会改变它当前攻击意图的预览数字
            RefreshEnemyIntent(enemy.InstanceId, enemy.CurrentActionId);
        }
    }

    private void RefreshAllEnemyIntents()
    {
        if (_context == null) return;
        foreach (var enemy in _context.Enemies)
            RefreshEnemyIntent(enemy.InstanceId, enemy.CurrentActionId);
    }
    private void OnHoverEvent(TooltipShowEvent evt)
    {
        if (!evt.IsHovering)
        {
            View.HideAllTooltips();
            return;
        }
        switch (evt.Type)
        {
            case TooltipType.Buff:
                {
                    View.ShowBuffTooltip(evt.Data, evt.Position);
                    break;
                }
            case TooltipType.Intent:
                {
                    View.ShowIntentToolTip(evt.Data, evt.Position);
                    break;
                }
        }

    }

    private void OnEnemyIntentChanged(IntentEvent evt)
    {
        RefreshEnemyIntent(evt.InstanceId, evt.ActionId);
    }

    /// <summary>
    /// 异步生成并刷新一个敌人的意图预览。用版本号防止旧的异步加载结果覆盖新结果。
    /// </summary>
    private void RefreshEnemyIntent(int instanceId, int actionId)
    {
        if (_context == null || actionId < 0) return;
        var enemy = _context.Enemies.FirstOrDefault(e => e.InstanceId == instanceId);
        if (enemy == null) return;
        var action = _configService.GetTable<ActionConfig>().Get(actionId);
        if (action == null) return;

        int version = _intentRefreshVersions.TryGetValue(instanceId, out var oldVersion) ? oldVersion + 1 : 1;
        _intentRefreshVersions[instanceId] = version;
        RefreshEnemyIntentAsync(enemy, action, version).Forget();
    }

    private async UniTaskVoid RefreshEnemyIntentAsync(Enemy enemy, ActionConfig action, int version)
    {
        var displayDataList = await IntentDisplayData.CreateForActionAsync(action, enemy, _context.Player);
        if (View == null) return;
        if (!_intentRefreshVersions.TryGetValue(enemy.InstanceId, out var currentVersion)
            || currentVersion != version)
            return;
        View.RefreshEnemyIntent(enemy.InstanceId, displayDataList);
    }
    public override void Dispose()
    {

        UnSubscribeEvents();
        _intentRefreshVersions.Clear();
        base.Dispose();
    }

    private void OnFloatingTextEvent(FloatingTextEvent evt)
    {
        Vector3 position = View.GetEntityPosition(evt.EntityType, evt.EntityId);
        View.ShowFloatingText(evt.Text, position, evt.IsCritical).Forget();
    }


}

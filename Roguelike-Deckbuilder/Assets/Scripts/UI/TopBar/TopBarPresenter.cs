using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using LitFramework.Config;
using LitFramework.EventBus;
using LitFramework.UI.Core.Service;

public class TopBarPresenter : BasePresenter<TopBar>
{
    private readonly UIService _uiService;
    private readonly PlayerDataService _playerData;
    private readonly IConfigService _configService;

    public TopBarPresenter(
        TopBar view,
        UIService uiService,
        PlayerDataService playerData,
        IConfigService configService) : base(view)
    {
        _uiService = uiService;
        _playerData = playerData;
        _configService = configService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        View.RefreshHp(_playerData.CurrentHp, _playerData.MaxHp);
        View.RefreshCoin(0, _playerData.Coin);
        RefreshRelics(_playerData.RelicIds.ToList()).Forget();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnClickSetting += HandleClickSetting;
        View.OnClickMap += HandleClickMap;
        View.OnClickDeck += HandleClickDeck;
        EventBus<CoinChangedEvent>.Subscribe(HandleCoinChanged);
        EventBus<HpChangedEvent>.Subscribe(HandleHpChanged);
        EventBus<RelicChangedEvent>.Subscribe(HandleRelicChanged);
        EventBus<TooltipShowEvent>.Subscribe(OnHoverEvent);
    }

    private void UnsubscribeEvents()
    {
        View.OnClickSetting -= HandleClickSetting;
        View.OnClickMap -= HandleClickMap;
        View.OnClickDeck -= HandleClickDeck;
        EventBus<CoinChangedEvent>.Unsubscribe(HandleCoinChanged);
        EventBus<HpChangedEvent>.Unsubscribe(HandleHpChanged);
        EventBus<RelicChangedEvent>.Unsubscribe(HandleRelicChanged);
        EventBus<TooltipShowEvent>.Unsubscribe(OnHoverEvent);
    }

    private void HandleRelicChanged(RelicChangedEvent @event)
    {
        RefreshRelics(@event.RelicIds).Forget();
    }

    private async UniTask RefreshRelics(List<int> ids)
    {
        var table = _configService.GetTable<RelicConfig>();
        var relicDataList = new List<RelicDisplayData>();
        foreach (var relicId in ids)
        {
            var relicConfig = table.Get(relicId);
            if (relicConfig == null) continue;
            var relicData = await RelicDisplayData.FromConfig(relicConfig);
            // 重开游戏时 TopBar 会被关闭并重建，异步加载可能仍在进行
            if (View == null) return;
            relicDataList.Add(relicData);
        }
        if (View == null) return;
        View.RefreshRelics(relicDataList);
    }

    private void HandleClickSetting()
    {
        _uiService.OpenAsync<SettingPanel>().Forget();
    }

    private void OnHoverEvent(TooltipShowEvent @event)
    {
        if (!@event.IsHovering || @event.Type != TooltipType.Relic)
        {
            View.HideToolTip();
            return;
        }
        View.ShowToolTip(@event.Data, @event.Position);
    }

    private void HandleClickMap()
    {
    }

    private void HandleClickDeck()
    {
        _uiService.OpenAsync<DeckView>().Forget();
    }

    private void HandleHpChanged(HpChangedEvent @event)
    {
        if (@event.EntityType != EntityType.Player) return;
        View.RefreshHp(@event.NewHp, @event.MaxHp);
    }

    private void HandleCoinChanged(CoinChangedEvent @event)
    {
        View.RefreshCoin(@event.OldValue, @event.NewValue);
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}

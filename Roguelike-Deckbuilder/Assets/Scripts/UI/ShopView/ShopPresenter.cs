using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using LitFramework.Config;
using LitFramework.EventBus;
using LitFramework.UI.Core.Service;

public class ShopPresenter : BasePresenter<ShopView>
{
    private readonly UIService _uiService;
    private readonly ShopService _shopService;
    private readonly IConfigService _configService;
    private readonly NotificationService _noticeService;
    private readonly Dictionary<int, CardDisplayData> _cardDisplays = new();
    private readonly Dictionary<int, RelicDisplayData> _relicDisplays = new();
    private int _selectedCardId;

    public ShopPresenter(
        ShopView view,
        UIService uiService,
        ShopService shopService,
        IConfigService configService,
        NotificationService noticeService) : base(view)
    {
        _uiService = uiService;
        _shopService = shopService;
        _configService = configService;
        _noticeService = noticeService;
    }

    protected override async UniTask OnInitAsync()
    {
        SubscribeEvents();
        _shopService.OpenShop();
        RefreshCardOffers();
        await RefreshRelicOffersAsync();
        View.RefreshRemoveCost(_shopService.RemoveCost);
    }

    private void SubscribeEvents()
    {
        View.OnClickContinue += HandleClickContinue;
        View.OnClickRemove += HandleClickRemove;
        View.OnClickShopCard += HandleClickCard;
        View.OnClickRelic += HandleClickRelic;
        View.OnClickCardToRemove += HandleClickCardToRemove;
        View.OnClickConfirm += HandleClickConfirm;
        EventBus<TooltipShowEvent>.Subscribe(OnHoverEvent);
    }

    private void UnsubscribeEvents()
    {
        View.OnClickContinue -= HandleClickContinue;
        View.OnClickRemove -= HandleClickRemove;
        View.OnClickShopCard -= HandleClickCard;
        View.OnClickRelic -= HandleClickRelic;
        View.OnClickCardToRemove -= HandleClickCardToRemove;
        View.OnClickConfirm -= HandleClickConfirm;
        EventBus<TooltipShowEvent>.Unsubscribe(OnHoverEvent);
    }

    private void RefreshCardOffers()
    {
        _cardDisplays.Clear();
        foreach (var offer in _shopService.CardOffers)
        {
            _cardDisplays[offer.Config.Id] = CardDisplayData.FromConfig(offer.Config, offer.Price);
        }
        View.RefreshCards(_cardDisplays.Values.ToList());
    }

    private async UniTask RefreshRelicOffersAsync()
    {
        _relicDisplays.Clear();
        foreach (var offer in _shopService.RelicOffers)
        {
            _relicDisplays[offer.Config.Id] = await RelicDisplayData.FromConfig(offer.Config, offer.Price);
        }
        View.RefreshRelics(_relicDisplays.Values.ToList());
    }

    private void HandleClickRelic(int id)
    {
        if (!_shopService.TryBuyRelic(id, out var error))
        {
            _noticeService.ShowToast(error ?? "购买失败").Forget();
            return;
        }

        _relicDisplays.Remove(id);
        View.RefreshRelics(_relicDisplays.Values.ToList());
    }

    private void OnHoverEvent(TooltipShowEvent @event)
    {
        if (!@event.IsHovering)
        {
            View.HideToolTip();
            return;
        }
        View.ShowToolTip(@event.Data, @event.Position);
    }

    private void HandleClickCard(int id)
    {
        if (!_shopService.TryBuyCard(id, out var error))
        {
            _noticeService.ShowToast(error ?? "购买失败").Forget();
            return;
        }

        _cardDisplays.Remove(id);
        View.RefreshCards(_cardDisplays.Values.ToList());
    }

    /// <summary>
    /// 确认移除卡牌
    /// </summary>
    private void HandleClickConfirm()
    {
        if (!_shopService.TryRemoveCard(_selectedCardId, out var error))
        {
            _noticeService.ShowToast(error ?? "移除失败").Forget();
            return;
        }

        _selectedCardId = -1;
        View.HideRemovePanel();
        View.RefreshRemoveCost(_shopService.RemoveCost);
    }

    private void HandleClickRemove()
    {
        View.RefreshRemoveCost(_shopService.RemoveCost);

        if (!_shopService.CanRemoveCard(out var error))
        {
            _noticeService.ShowToast(error ?? "无法移除卡牌").Forget();
            return;
        }

        var displayDatas = new List<CardDisplayData>();
        foreach (var config in _shopService.GetDeckCardConfigs())
        {
            displayDatas.Add(CardDisplayData.FromConfig(config));
        }
        View.ShowRemovePanel(displayDatas);
    }

    private void HandleClickCardToRemove(int id)
    {
        var config = _configService.GetTable<CardConfig>().Get(id);
        if (config == null) return;

        _selectedCardId = id;
        View.ShowConfirmPanel(CardDisplayData.FromConfig(config));
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }

    private void HandleClickContinue()
    {
        _uiService.Close<ShopView>();
    }
}

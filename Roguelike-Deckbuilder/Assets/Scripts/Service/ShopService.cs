using System.Collections.Generic;
using System.Linq;
using LitFramework.Config;

public class ShopCardOffer
{
    public CardConfig Config;
    public int Price;
}

public class ShopRelicOffer
{
    public RelicConfig Config;
    public int Price;
}

/// <summary>
/// 商店用例：生成商品、购买卡牌/遗物、移除卡牌、计算移除费用。
/// 金币、卡组、遗物的修改都在这里完成，Presenter 只负责展示结果和提示。
/// </summary>
public class ShopService
{
    private readonly PlayerDataService _playerData;
    private readonly RelicService _relicService;
    private readonly IConfigService _configService;
    private readonly List<ShopCardOffer> _cardOffers = new();
    private readonly List<ShopRelicOffer> _relicOffers = new();

    public IReadOnlyList<ShopCardOffer> CardOffers => _cardOffers;
    public IReadOnlyList<ShopRelicOffer> RelicOffers => _relicOffers;
    public int RemoveCost => 75 + _playerData.RemoveCount * 25;

    public ShopService(PlayerDataService playerData, RelicService relicService, IConfigService configService)
    {
        _playerData = playerData;
        _relicService = relicService;
        _configService = configService;
    }

    public void OpenShop()
    {
        GenerateCardOffers(3);
        GenerateRelicOffers(3);
    }

    private void GenerateCardOffers(int count)
    {
        _cardOffers.Clear();

        var shopTable = _configService.GetTable<ShopConfig>();
        var cardTable = _configService.GetTable<CardConfig>();
        var candidates = shopTable
            .GetAll()
            .Where(p => p.ItemType == 1)
            .ToList();
        var selected = WeightedRandomPicker.Pick(candidates, count, p => p.Weight);

        foreach (var shopConfig in selected)
        {
            var config = cardTable.Get(shopConfig.ItemId);
            if (config != null)
                _cardOffers.Add(new ShopCardOffer { Config = config, Price = shopConfig.Price });
        }
    }

    private void GenerateRelicOffers(int count)
    {
        _relicOffers.Clear();

        var shopTable = _configService.GetTable<ShopConfig>();
        var relicTable = _configService.GetTable<RelicConfig>();
        var ownedRelicIds = _playerData.RelicIds;
        var candidates = shopTable
            .GetAll()
            .Where(p => p.ItemType == 2 && !ownedRelicIds.Contains(p.ItemId))
            .ToList();
        var selected = WeightedRandomPicker.Pick(candidates, count, p => p.Weight);

        foreach (var shopConfig in selected)
        {
            var config = relicTable.Get(shopConfig.ItemId);
            if (config != null)
                _relicOffers.Add(new ShopRelicOffer { Config = config, Price = shopConfig.Price });
        }
    }

    public bool TryBuyCard(int cardConfigId, out string error)
    {
        error = null;

        var offer = _cardOffers.FirstOrDefault(o => o.Config.Id == cardConfigId);
        if (offer == null)
        {
            error = "商品不存在";
            return false;
        }
        if (_playerData.Coin < offer.Price)
        {
            error = "金币不足";
            return false;
        }

        _playerData.SpendCoin(offer.Price);
        _playerData.AddCard(cardConfigId);
        _cardOffers.Remove(offer);
        return true;
    }

    public bool TryBuyRelic(int relicId, out string error)
    {
        error = null;

        var offer = _relicOffers.FirstOrDefault(o => o.Config.Id == relicId);
        if (offer == null)
        {
            error = "商品不存在";
            return false;
        }
        if (!_relicService.CanAddRelic(relicId))
        {
            error = "已拥有该遗物";
            return false;
        }
        if (_playerData.Coin < offer.Price)
        {
            error = "金币不足";
            return false;
        }

        _playerData.SpendCoin(offer.Price);
        if (!_relicService.AddRelic(relicId))
        {
            // 添加失败则退款
            _playerData.AddCoin(offer.Price);
            error = "获得遗物失败";
            return false;
        }

        _relicOffers.Remove(offer);
        return true;
    }

    public bool CanRemoveCard(out string error)
    {
        error = null;
        if (_playerData.Coin < RemoveCost)
        {
            error = "金币不足";
            return false;
        }
        return true;
    }

    public bool TryRemoveCard(int cardId, out string error)
    {
        if (!CanRemoveCard(out error)) return false;

        if (!_playerData.DeckCardIds.Contains(cardId))
        {
            error = "卡组中没有这张牌";
            return false;
        }

        _playerData.SpendCoin(RemoveCost);
        _playerData.RemoveCard(cardId);
        error = null;
        return true;
    }

    /// <summary>
    /// 给移除卡牌面板展示用的卡组配置列表。
    /// </summary>
    public List<CardConfig> GetDeckCardConfigs()
    {
        var table = _configService.GetTable<CardConfig>();
        var result = new List<CardConfig>();
        foreach (var cardId in _playerData.DeckCardIds)
        {
            var config = table.Get(cardId);
            if (config != null)
                result.Add(config);
        }
        return result;
    }
}

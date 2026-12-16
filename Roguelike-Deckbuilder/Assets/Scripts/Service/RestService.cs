using System.Collections.Generic;
using LitFramework.Config;

/// <summary>
/// 休息处用例：回复生命、获取可升级卡牌、升级卡牌。
/// </summary>
public class RestService
{
    private readonly PlayerDataService _playerData;
    private readonly IConfigService _configService;

    public RestService(PlayerDataService playerData, IConfigService configService)
    {
        _playerData = playerData;
        _configService = configService;
    }

    public int RestoreHp()
    {
        int heal = (int)(_playerData.MaxHp * 0.3f);
        int before = _playerData.CurrentHp;
        _playerData.CurrentHp += heal;
        return _playerData.CurrentHp - before;
    }

    public List<Card> GetUpgradeableCards()
    {
        var table = _configService.GetTable<CardConfig>();
        var result = new List<Card>();
        foreach (var cardId in _playerData.DeckCardIds)
        {
            var config = table.Get(cardId);
            if (config != null && config.UpgradeId > 0)
                result.Add(new Card(config));
        }
        return result;
    }

    public bool TryUpgradeCard(int cardId, out string error)
    {
        error = null;

        var table = _configService.GetTable<CardConfig>();
        var config = table.Get(cardId);
        if (config == null)
        {
            error = "卡牌配置不存在";
            return false;
        }
        if (config.UpgradeId <= 0)
        {
            error = "这张牌无法升级";
            return false;
        }

        bool found = false;
        foreach (var id in _playerData.DeckCardIds)
        {
            if (id == cardId)
            {
                found = true;
                break;
            }
        }
        if (!found)
        {
            error = "卡组中没有这张牌";
            return false;
        }

        _playerData.UpgradeCard(config.Id, config.UpgradeId);
        return true;
    }
}

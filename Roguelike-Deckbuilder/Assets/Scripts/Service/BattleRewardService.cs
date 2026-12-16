using System.Collections.Generic;

/// <summary>
/// 战斗结算奖励用例。同一场战斗只发放一次金币，重复打开结算面板不会重复加钱。
/// </summary>
public class BattleRewardService
{
    private readonly BattleController _battleController;
    private readonly PlayerDataService _playerData;
    private BattleContext _claimedContext;
    private List<Reward> _lastRewards = new();

    public BattleRewardService(BattleController battleController, PlayerDataService playerData)
    {
        _battleController = battleController;
        _playerData = playerData;
    }

    public List<Reward> ClaimBattleRewards()
    {
        var context = _battleController.Context;
        if (context == null) return new List<Reward>();

        if (!ReferenceEquals(_claimedContext, context))
        {
            _claimedContext = context;
            _lastRewards = new List<Reward>
            {
                new Reward { Type = RewardType.Coin, Value = context.GoldReward }
            };
            _playerData.AddCoin(context.GoldReward);
        }

        return new List<Reward>(_lastRewards);
    }
}

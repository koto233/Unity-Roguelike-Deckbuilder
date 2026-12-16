using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class BattleResultPresenter : BasePresenter<BattleResultPanel>
{
    private readonly UIService _uiService;
    private readonly BattleRewardService _rewardService;
    private readonly GameFlowService _gameFlowService;
    private List<Reward> _rewards = new();

    public BattleResultPresenter(
        BattleResultPanel view,
        UIService uiService,
        BattleRewardService rewardService,
        GameFlowService gameFlowService) : base(view)
    {
        _uiService = uiService;
        _rewardService = rewardService;
        _gameFlowService = gameFlowService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        _rewards = _rewardService.ClaimBattleRewards();
        View.ShowReward(_rewards);
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnSkipClick += HandleSkipClick;
        View.OnRewardItemClick += HandleRewardItemClick;
    }

    private void UnsubscribeEvents()
    {
        View.OnSkipClick -= HandleSkipClick;
        View.OnRewardItemClick -= HandleRewardItemClick;
    }

    private void HandleRewardItemClick()
    {
    }

    private void HandleSkipClick()
    {
        _uiService.Close<BattleResultPanel>();
        _gameFlowService.ReturnToMap();
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}

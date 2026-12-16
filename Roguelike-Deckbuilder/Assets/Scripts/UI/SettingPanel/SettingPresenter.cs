using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class SettingPresenter : BasePresenter<SettingPanel>
{
    private readonly UIService _uiService;
    private readonly GameFlowService _gameFlowService;

    public SettingPresenter(SettingPanel view, UIService uiService, GameFlowService gameFlowService) : base(view)
    {
        _uiService = uiService;
        _gameFlowService = gameFlowService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnClickContinue += HandleClickContinue;
        View.OnClickGiveUp += HandleClickGiveUp;
        View.OnClickQuit += HandleClickQuit;
    }

    private void UnsubscribeEvents()
    {
        View.OnClickContinue -= HandleClickContinue;
        View.OnClickGiveUp -= HandleClickGiveUp;
        View.OnClickQuit -= HandleClickQuit;
    }

    private void HandleClickContinue()
    {
        _uiService.Close<SettingPanel>();
    }

    private void HandleClickGiveUp()
    {
        _uiService.Close<SettingPanel>();
    }

    private void HandleClickQuit()
    {
        _gameFlowService.SaveAndQuit();
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}

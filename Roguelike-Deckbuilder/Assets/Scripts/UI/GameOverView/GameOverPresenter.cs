using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class GameOverPresenter : BasePresenter<GameOverView>
{
    private readonly UIService _uiService;
    private readonly GameFlowService _gameFlowService;
    private bool _isRestarting;

    public GameOverPresenter(GameOverView view, UIService uiService, GameFlowService gameFlowService) : base(view)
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
        View.OnRestart += HandleRestart;
        View.OnQuit += HandleQuit;
    }

    private void UnsubscribeEvents()
    {
        View.OnRestart -= HandleRestart;
        View.OnQuit -= HandleQuit;
    }

    private void HandleQuit()
    {
        _gameFlowService.Quit();
    }

    private void HandleRestart()
    {
        if (_isRestarting) return;
        _isRestarting = true;

        // 上一局的战斗界面、TopBar，以及可能还打开的牌组/设置等窗口全部先关掉；
        // 否则 MapView 打开后仍会被旧的 BattleView 盖住，TopBar 也会残留旧数据。
        _uiService.CloseAll();
        _gameFlowService.StartNewGame();
        OpenTopBarAsync().Forget();
    }

    private async UniTask OpenTopBarAsync()
    {
        await _uiService.OpenAsync<TopBar>();
    }

    public override void Dispose()
    {
        UnsubscribeEvents();
        base.Dispose();
    }
}

using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class GameOverPresenter : BasePresenter<GameOverView>
{
    private readonly UIService _uiService;
    private readonly GameFlowService _gameFlowService;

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
        _uiService.Close(View);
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

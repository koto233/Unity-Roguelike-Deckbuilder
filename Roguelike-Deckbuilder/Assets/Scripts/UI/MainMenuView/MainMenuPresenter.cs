using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class MainMenuPresenter : BasePresenter<MainMenuView>
{
    private readonly UIService _uiService;
    private readonly GameFlowService _gameFlowService;

    public MainMenuPresenter(MainMenuView view, UIService uiService, GameFlowService gameFlowService) : base(view)
    {
        _uiService = uiService;
        _gameFlowService = gameFlowService;
    }

    protected override UniTask OnInitAsync()
    {
        View.ShowContinue(_gameFlowService.HasSave());
        SubscribeEvents();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnClickNewGame += HandleClickNewGame;
        View.OnClickContinue += HandleClickContinue;
    }

    private void UnsubscribeEvents()
    {
        View.OnClickNewGame -= HandleClickNewGame;
        View.OnClickContinue -= HandleClickContinue;
    }

    private void HandleClickNewGame()
    {
        _gameFlowService.StartNewGame();
        OpenTopBarAsync().Forget();
    }

    private void HandleClickContinue()
    {
        if (_gameFlowService.ContinueGame())
        {
            OpenTopBarAsync().Forget();
        }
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

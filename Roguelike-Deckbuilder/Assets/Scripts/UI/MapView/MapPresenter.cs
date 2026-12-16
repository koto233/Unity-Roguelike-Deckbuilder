using Cysharp.Threading.Tasks;
using LitFramework.UI.Core.Service;

public class MapPresenter : BasePresenter<MapView>
{
    private readonly MapService _mapService;
    private readonly UIService _uiService;
    private readonly GameFlowService _gameFlowService;

    public MapPresenter(
        MapView view,
        MapService mapService,
        UIService uiService,
        GameFlowService gameFlowService) : base(view)
    {
        _mapService = mapService;
        _uiService = uiService;
        _gameFlowService = gameFlowService;
    }

    protected override UniTask OnInitAsync()
    {
        SubscribeEvents();
        CreateMapUI();
        return UniTask.CompletedTask;
    }

    private void SubscribeEvents()
    {
        View.OnNodeClicked += OnNodeClicked;
    }

    private void UnSubscribeEvents()
    {
        View.OnNodeClicked -= OnNodeClicked;
    }

    public void CreateMapUI()
    {
        View.CreateMap(_mapService.CurrentMapList);
    }

    private void OnNodeClicked(string nodeId)
    {
        if (!_mapService.TryVisitNode(nodeId, out var data)) return;

        // 刷新 UI
        View.RefreshMap(_mapService.CurrentMap);

        // 节点类型决定后续界面/流程
        switch (data.Type)
        {
            case MapNodeType.Battle:
            case MapNodeType.Boss:
            case MapNodeType.Elite:
                _gameFlowService.RequestBattle(data.Type);
                break;
            case MapNodeType.Rest:
                _uiService.OpenAsync<RestView>().Forget();
                break;
            case MapNodeType.Shop:
                _uiService.OpenAsync<ShopView>().Forget();
                break;
            case MapNodeType.Event:
                _uiService.OpenAsync<EventView>().Forget();
                break;
        }
    }

    public override void Dispose()
    {
        UnSubscribeEvents();
        base.Dispose();
    }
}

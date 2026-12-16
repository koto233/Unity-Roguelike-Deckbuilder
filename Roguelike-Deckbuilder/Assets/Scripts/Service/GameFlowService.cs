using UnityEngine;
using LitFramework.EventBus;
using LitFramework.FSM.Procedure;

/// <summary>
/// 游戏流程用例：新游戏、继续游戏、重开、回地图、战斗请求、存盘退出。
/// Presenter 只调用这里的方法，不直接操作 PlayerData/Map/Relic/Procedure。
/// </summary>
public class GameFlowService
{
    private readonly PlayerDataService _playerData;
    private readonly MapService _mapService;
    private readonly RelicService _relicService;
    private readonly SaveService _saveService;
    private readonly ProcedureManager _procedureManager;

    public GameFlowService(
        PlayerDataService playerData,
        MapService mapService,
        RelicService relicService,
        SaveService saveService,
        ProcedureManager procedureManager)
    {
        _playerData = playerData;
        _mapService = mapService;
        _relicService = relicService;
        _saveService = saveService;
        _procedureManager = procedureManager;
    }

    public bool HasSave() => _saveService.HasSave();

    public void StartNewGame()
    {
        _playerData.Reset();
        _mapService.NewMap(1);
        _relicService.Init();
        _procedureManager.ChangeProcedure<ProcedureMap>();
    }

    public bool ContinueGame()
    {
        if (!_saveService.HasSave()) return false;

        var saveData = _saveService.LoadSaveData();
        if (saveData == null)
        {
            Debug.Log("读档失败");
            return false;
        }

        _playerData.Load(saveData.PlayerData);
        _relicService.Init();
        _mapService.LoadMap(saveData.MapData);

        if (saveData.CurrentProcedure == "Map")
        {
            _procedureManager.ChangeProcedure<ProcedureMap>();
        }
        else if (saveData.CurrentProcedure == "Battle")
        {
            var args = new BattleStartParams { EnemyKeys = saveData.EnemyIds };
            _procedureManager.ChangeProcedure<ProcedureBattle, BattleStartParams>(args);
        }
        return true;
    }

    public void ReturnToMap()
    {
        _procedureManager.ChangeProcedure<ProcedureMap>();
    }

    public void RequestBattle(MapNodeType type)
    {
        EventBus<BattleStartEvent>.Publish(new BattleStartEvent { Type = type });
    }

    public void SaveAndQuit()
    {
        var procedure = _procedureManager.CurrentProcedure;
        _saveService.SaveGame(procedure?.Name ?? "Map");
        Application.Quit();
    }

    public void Quit()
    {
        Application.Quit();
    }
}

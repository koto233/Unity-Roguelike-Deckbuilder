using System.Threading.Tasks;
using LitFramework.Asset;
using LitFramework.Audio;
using LitFramework.Config;
using LitFramework.FSM;
using LitFramework.FSM.Procedure;
using LitFramework.ObjectPool;
using LitFramework.UI.Core.Service;
using UnityEngine;
namespace LitFramework
{
    /// <summary>
    /// 游戏根对象，负责管理全局服务和游戏状态
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }
        [SerializeField] private Canvas _uiRoot;
        private ProcedureManager _procedureManager;
        private ShopService _shopService;
        private RestService _restService;
        private BattleRewardService _battleRewardService;
        private GameFlowService _gameFlowService;
        public Canvas UIRoot => _uiRoot;
        public YooAsset.EPlayMode PlayMode = YooAsset.EPlayMode.EditorSimulateMode;
        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Init();
        }
        void Start()
        {

        }
        void Update()
        {
            _procedureManager.Update();
        }


        private void Init()
        {
            InitGameServices();
            InitProcedureManager();
            InitUI();
            _procedureManager.ChangeProcedure<ProcedureInit>();
        }
        private void InitGameServices()
        {
            ServiceLocator.Register<ILogger>(new UnityLogger());
            ServiceLocator.Register<IConfigService>(new ConfigService());
            ServiceLocator.Register(new ObjectPoolService());
            ServiceLocator.Register(new InputService());
            ServiceLocator.Register<IAudioService>(new AudioService());
            ServiceLocator.Register(new UIService());
            ServiceLocator.Register(new BattleInteractionService());
            ServiceLocator.Register<ISceneLoader>(new SceneLoader());
            ServiceLocator.Register(new MapService());
            ServiceLocator.Register(new SaveService(new JsonSaveStorage()));
            ServiceLocator.Register(new PlayerDataService());
            ServiceLocator.Register(new CardIconService());
            ServiceLocator.Register(new UIAtlasService());
            ServiceLocator.Register(new BattleController());
            ServiceLocator.Register(new RelicService());
            ServiceLocator.Register(new EffectExecutor());
            ServiceLocator.Register(new NotificationService());

            // 应用层用例服务：Presenter 通过构造函数拿到具体实例
            var playerData = ServiceLocator.Get<PlayerDataService>();
            var configService = ServiceLocator.Get<IConfigService>();
            var relicService = ServiceLocator.Get<RelicService>();
            var battleController = ServiceLocator.Get<BattleController>();
            _shopService = new ShopService(playerData, relicService, configService);
            _restService = new RestService(playerData, configService);
            _battleRewardService = new BattleRewardService(battleController, playerData);
            ServiceLocator.Register(_shopService);
            ServiceLocator.Register(_restService);
            ServiceLocator.Register(_battleRewardService);
        }
        private void InitProcedureManager()
        {
            var fsm = new StateMachine();
            _procedureManager = new ProcedureManager(fsm);
            ServiceLocator.Register(_procedureManager);
            _procedureManager.RegisterProcedure(new ProcedureInit(_procedureManager));
            _procedureManager.RegisterProcedure(new ProcedureTitle(_procedureManager));
            _procedureManager.RegisterProcedure(new ProcedureBattle(_procedureManager));
            _procedureManager.RegisterProcedure(new ProcedureMap(_procedureManager));
            // 监听状态变化（可选）
            fsm.OnStateChanged += (from, to) =>
            {
                Debug.Log($"流程状态变化: {from?.Name} → {to?.Name}");
            };

            _gameFlowService = new GameFlowService(
                ServiceLocator.Get<PlayerDataService>(),
                ServiceLocator.Get<MapService>(),
                ServiceLocator.Get<RelicService>(),
                ServiceLocator.Get<SaveService>(),
                _procedureManager);
            ServiceLocator.Register(_gameFlowService);
        }
        private void InitUI()
        {
            var uiService = ServiceLocator.Get<UIService>();
            uiService.Register<MainMenuView>(UIPath.MainMenuView, UILayer.Normal);
            uiService.Register<TopBar>(UIPath.TopBar, UILayer.Overlay);
            uiService.Register<SettingPanel>(UIPath.SettingPanel, UILayer.Popup);
            uiService.Register<BattleResultPanel>(UIPath.BattleResultPanel, UILayer.Normal);
            uiService.Register<BattleView>(UIPath.BattleView, UILayer.Normal);
            uiService.Register<MapView>(UIPath.MapView, UILayer.Normal);
            uiService.Register<DeckView>(UIPath.DeckView, UILayer.Normal);
            uiService.Register<RestView>(UIPath.RestView, UILayer.Normal);
            uiService.Register<ShopView>(UIPath.ShopView, UILayer.Normal);
            uiService.Register<EventView>(UIPath.EventView, UILayer.Normal);
            uiService.Register<GameOverView>(UIPath.GameOverView, UILayer.Normal);
            uiService.Register<ToastView>(UIPath.ToastView, UILayer.Popup);
            uiService.Register<ConfirmDialogView>(UIPath.ConfirmDialogView, UILayer.Popup);

            var playerData = ServiceLocator.Get<PlayerDataService>();
            var configService = ServiceLocator.Get<IConfigService>();
            var battleController = ServiceLocator.Get<BattleController>();
            var mapService = ServiceLocator.Get<MapService>();
            var notificationService = ServiceLocator.Get<NotificationService>();

            uiService.Bind<BattleResultPanel>(view => new BattleResultPresenter(view, uiService, _battleRewardService, _gameFlowService));
            uiService.Bind<MainMenuView>(view => new MainMenuPresenter(view, uiService, _gameFlowService));
            uiService.Bind<TopBar>(view => new TopBarPresenter(view, uiService, playerData, configService));
            uiService.Bind<SettingPanel>(view => new SettingPresenter(view, uiService, _gameFlowService));
            uiService.Bind<BattleView>(view => new BattlePresenter(view, battleController, configService));
            uiService.Bind<MapView>(view => new MapPresenter(view, mapService, uiService, _gameFlowService));
            uiService.Bind<DeckView>(view => new DeckPresenter(view, uiService, playerData, configService));
            uiService.Bind<RestView>(view => new RestPresenter(view, uiService, _restService, configService));
            uiService.Bind<ShopView>(view => new ShopPresenter(view, uiService, _shopService, configService, notificationService));
            uiService.Bind<EventView>(view => new EventPresenter(view));
            uiService.Bind<GameOverView>(view => new GameOverPresenter(view, uiService, _gameFlowService));
            uiService.Bind<ToastView>(view => new ToastPresenter(view, uiService));
            uiService.Bind<ConfirmDialogView>(view => new ConfirmDialogPresenter(view, uiService));
        }
    }

}

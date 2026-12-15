using System.IO;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Physics.Systems;
using SQ2.Core;
using SQ2.GamePlay.PauseMenu;
using SQ2.VFX;

namespace SQ2.RescueSequence;

internal sealed class RescueSequenceBehaviorFactory : ISceneBehaviorFactory
{
    private const string SceneBehaviorName = GlobalSettings.SceneNames.RescueSequence;
    private readonly EntityFactory _entityFactory;
    private readonly MapLoader _mapLoader;
    private readonly IPhysicsSystem _physicsSystem;
    private readonly GameStateService _gameStateService;

    public RescueSequenceBehaviorFactory(EntityFactory entityFactory, MapLoader mapLoader, IPhysicsSystem physicsSystem, GameStateService gameStateService)
    {
        _entityFactory = entityFactory;
        _mapLoader = mapLoader;
        _physicsSystem = physicsSystem;
        _gameStateService = gameStateService;
    }

    public string BehaviorName => SceneBehaviorName;
    public SceneBehavior Create(Scene scene) => new RescueSequenceBehavior(scene, _entityFactory, _mapLoader, _physicsSystem, _gameStateService);

    private sealed class RescueSequenceBehavior : SceneBehavior
    {
        private readonly EntityFactory _entityFactory;
        private readonly MapLoader _mapLoader;
        private readonly IPhysicsSystem _physicsSystem;
        private readonly GameStateService _gameStateService;

        public RescueSequenceBehavior(Scene scene, EntityFactory entityFactory, MapLoader mapLoader, IPhysicsSystem physicsSystem,
            GameStateService gameStateService) : base(scene)
        {
            _entityFactory = entityFactory;
            _mapLoader = mapLoader;
            _physicsSystem = physicsSystem;
            _gameStateService = gameStateService;
        }

        public override string Name => SceneBehaviorName;

        protected override void OnLoaded()
        {
            var camera = _entityFactory.CreateCamera(Scene);

            var uiRoot = Scene.CreateEntity();
            uiRoot.Name = GlobalSettings.SpecialEntities.UIRoot;
            uiRoot.Parent = camera;

            _entityFactory.CreateUI_CoinCounter(uiRoot, 160, 110);

            var pauseMenu = uiRoot.CreateChildEntity();
            pauseMenu.CreateComponent<PauseMenuComponent>();

            var rescueMap = _gameStateService.GetRescueMapFile();
            _mapLoader.LoadMap(Scene, rescueMap);

            _physicsSystem.SynchronizePhysicsState();

            var rescueSequenceEntity = Scene.CreateEntity();
            rescueSequenceEntity.CreateComponent<RescueSequenceComponent>();

            var fadeInEntity = camera.CreateChildEntity();
            var fadeInOutComponent = fadeInEntity.CreateComponent<FadeInOutComponent>();
            fadeInOutComponent.Mode = FadeInOutComponent.FadeMode.In;
            fadeInOutComponent.OnComplete = fadeInEntity.RemoveAfterFullFrame;
        }
    }
}
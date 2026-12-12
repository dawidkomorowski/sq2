using System;
using System.IO;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Physics.Systems;
using Geisha.Engine.Rendering.Components;
using SQ2.Core;
using SQ2.GamePlay.Player;
using SQ2.MainMenu.MainView;
using SQ2.MainMenu.SelectLevelView;
using SQ2.MainMenu.SettingsView;
using SQ2.MainMenu.StatsView;
using SQ2.VFX;

namespace SQ2.MainMenu;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class MainMenuBehaviorFactory : ISceneBehaviorFactory
{
    private const string SceneBehaviorName = GlobalSettings.SceneNames.MainMenu;
    private readonly GameStateService _gameStateService;
    private readonly MapLoader _mapLoader;
    private readonly IPhysicsSystem _physicsSystem;

    public MainMenuBehaviorFactory(GameStateService gameStateService, MapLoader mapLoader, IPhysicsSystem physicsSystem)
    {
        _gameStateService = gameStateService;
        _mapLoader = mapLoader;
        _physicsSystem = physicsSystem;
    }

    public SceneBehavior Create(Scene scene) => new MainMenuSceneBehavior(scene, _gameStateService, _mapLoader, _physicsSystem);

    public string BehaviorName => SceneBehaviorName;

    private sealed class MainMenuSceneBehavior : SceneBehavior
    {
        private readonly GameStateService _gameStateService;
        private readonly MapLoader _mapLoader;
        private readonly IPhysicsSystem _physicsSystem;

        public MainMenuSceneBehavior(Scene scene, GameStateService gameStateService, MapLoader mapLoader, IPhysicsSystem physicsSystem) : base(scene)
        {
            _gameStateService = gameStateService;
            _mapLoader = mapLoader;
            _physicsSystem = physicsSystem;
        }

        public override string Name => SceneBehaviorName;

        protected override void OnLoaded()
        {
            _gameStateService.InitializeGameSave();

            var cameraEntity = Scene.CreateEntity();
            cameraEntity.CreateComponent<Transform2DComponent>();
            var cameraComponent = cameraEntity.CreateComponent<CameraComponent>();
            cameraComponent.ViewRectangle = GlobalSettings.ViewSize;
            cameraComponent.AspectRatioBehavior = AspectRatioBehavior.Underscan;

            CreateAnimatedBackground(cameraEntity);

            var mainViewEntity = Scene.CreateEntity();
            mainViewEntity.Parent = cameraEntity;
            mainViewEntity.CreateComponent<Transform2DComponent>();
            var mainViewComponent = mainViewEntity.CreateComponent<MainViewComponent>();

            var selectLevelViewEntity = Scene.CreateEntity();
            selectLevelViewEntity.Parent = cameraEntity;
            selectLevelViewEntity.CreateComponent<Transform2DComponent>();
            var selectLevelViewComponent = selectLevelViewEntity.CreateComponent<SelectLevelViewComponent>();

            var statsViewEntity = Scene.CreateEntity();
            statsViewEntity.Parent = cameraEntity;
            statsViewEntity.CreateComponent<Transform2DComponent>();
            var statsViewComponent = statsViewEntity.CreateComponent<StatsViewComponent>();

            var settingsViewEntity = Scene.CreateEntity();
            settingsViewEntity.Parent = cameraEntity;
            settingsViewEntity.CreateComponent<Transform2DComponent>();
            var settingsViewComponent = settingsViewEntity.CreateComponent<SettingsViewComponent>();

            var viewTransitionEntity = Scene.CreateEntity();
            var viewTransitionComponent = viewTransitionEntity.CreateComponent<ViewTransitionComponent>();
            viewTransitionComponent.MainViewComponent = mainViewComponent;
            viewTransitionComponent.SelectLevelViewComponent = selectLevelViewComponent;
            viewTransitionComponent.StatsViewComponent = statsViewComponent;
            viewTransitionComponent.SettingsViewComponent = settingsViewComponent;

            mainViewComponent.ViewTransitionComponent = viewTransitionComponent;
            selectLevelViewComponent.ViewTransitionComponent = viewTransitionComponent;
            statsViewComponent.ViewTransitionComponent = viewTransitionComponent;
            settingsViewComponent.ViewTransitionComponent = viewTransitionComponent;

            var fadeInEntity = cameraEntity.CreateChildEntity();
            var fadeInOutComponent = fadeInEntity.CreateComponent<FadeInOutComponent>();
            fadeInOutComponent.Mode = FadeInOutComponent.FadeMode.In;
            fadeInOutComponent.Duration = TimeSpan.FromMilliseconds(300);
            fadeInOutComponent.OnComplete = fadeInEntity.RemoveAfterFullFrame;
        }

        private void CreateAnimatedBackground(Entity cameraEntity)
        {
            cameraEntity.CreateComponent<AnimatedBackgroundComponent>();

            var menuBackground = Path.Combine("Assets", "Maps", "Menu.tmx");
            _mapLoader.LoadMap(Scene, menuBackground);

            // Remove PlayerComponent as it requires additional systems and components to be set up.
            foreach (var entity in Scene.AllEntities)
            {
                if (entity.HasComponent<PlayerComponent>())
                {
                    entity.RemoveComponent(entity.GetComponent<PlayerComponent>());

                    foreach (var child in entity.Children)
                    {
                        if (child.HasComponent<SpriteRendererComponent>())
                        {
                            child.GetComponent<SpriteRendererComponent>().Visible = false;
                        }
                    }
                }
            }

            _physicsSystem.SynchronizePhysicsState();
        }
    }
}
using System.Reflection;
using Geisha.Engine;
using Geisha.Engine.Rendering;
using SQ2.Core;
using SQ2.Development;
using SQ2.GamePlay;
using SQ2.GamePlay.Boss;
using SQ2.GamePlay.Boss.Bat;
using SQ2.GamePlay.Boss.Blue;
using SQ2.GamePlay.Boss.Pumpkin;
using SQ2.GamePlay.Boss.Worm;
using SQ2.GamePlay.Collectibles;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.Enemies;
using SQ2.GamePlay.Hints;
using SQ2.GamePlay.LevelGeometry;
using SQ2.GamePlay.PauseMenu;
using SQ2.GamePlay.Player;
using SQ2.LevelSummary;
using SQ2.LoadingScreen;
using SQ2.MainMenu;
using SQ2.MainMenu.MainView;
using SQ2.MainMenu.SelectLevelView;
using SQ2.MainMenu.SettingsView;
using SQ2.MainMenu.StatsView;
using SQ2.RescueSequence;
using SQ2.UI;
using SQ2.VFX;

namespace SQ2;

// ReSharper disable once InconsistentNaming
internal class SQ2Game : Game
{
    private static string EngineInformation => $"Geisha Engine {Assembly.GetAssembly(typeof(Game))?.GetName().Version?.ToString(3)}";
    private static string GameInformation => $"SQ2 {Assembly.GetAssembly(typeof(SQ2Game))?.GetName().Version?.ToString(3)}";
    public override string WindowTitle => $"{GameInformation} - {EngineInformation}";

    public override Configuration Configure(Configuration configuration)
    {
        var settings = SettingsService.LoadSettings();

        return configuration with
        {
            Core = configuration.Core with
            {
                StartUpSceneBehavior = DevConfig.MapFile is not null ? GlobalSettings.SceneNames.GameWorld : GlobalSettings.SceneNames.MainMenu,
                CustomGameLoopSteps = new[]
                {
                    "CheckPointSystem",
                    "ProximityActivationSystem",
                    "RespawnSystem"
                },
                ShowFps = DevConfig.ShowPerfStats,
                ShowRootEntitiesCount = DevConfig.ShowPerfStats,
                ShowAllEntitiesCount = DevConfig.ShowPerfStats,
                ShowGameLoopStatistics = false,
                FixedUpdatesPerSecond = 60, // Game logic is tuned for 60 FPS, changing this may cause issues with gameplay and physics.
                FixedUpdatesPerFrameLimit = 5
            },
            Rendering = configuration.Rendering with
            {
                SortingLayersOrder = new[]
                {
                    GlobalSettings.SortingLayers.Background,
                    GlobalSettings.SortingLayers.DecorBackground,
                    RenderingConfiguration.DefaultSortingLayerName,
                    GlobalSettings.SortingLayers.DecorForeground,
                    GlobalSettings.SortingLayers.Atmospherics,
                    GlobalSettings.SortingLayers.Hud,
                    GlobalSettings.SortingLayers.UI,
                    GlobalSettings.SortingLayers.MenuAnimatedBackground,
                    GlobalSettings.SortingLayers.Menu,
                    GlobalSettings.SortingLayers.MenuForeground,
                    GlobalSettings.SortingLayers.CameraEffects
                },
                EnableVSync = settings.VSyncEnabled,
                BufferingMode = settings.BufferingMode
            },
            Physics = configuration.Physics with
            {
                TileSize = GlobalSettings.TileSize,
                EnableDebugRendering = false
            },
            Windowing = configuration.Windowing with
            {
                WindowClientSize = DevConfig.WindowSize ?? GlobalSettings.WindowSize,
                AllowWindowResizing = true,
                CursorVisible = settings.CursorVisible,
                DisplayMode = settings.DisplayMode
            }
        };
    }

    public override void RegisterComponents(IComponentsRegistry componentsRegistry)
    {
        // Common services
        componentsRegistry.RegisterSingleInstance<EntityFactory>();
        componentsRegistry.RegisterSingleInstance<GameSaveService>();
        componentsRegistry.RegisterSingleInstance<GameStateService>();
        componentsRegistry.RegisterSingleInstance<MapLoader>();

        // Scene behaviors
        componentsRegistry.RegisterSceneBehaviorFactory<MainMenuBehaviorFactory>();
        componentsRegistry.RegisterSceneBehaviorFactory<GameWorldBehaviorFactory>();
        componentsRegistry.RegisterSceneBehaviorFactory<LoadingScreenBehaviorFactory>();
        componentsRegistry.RegisterSceneBehaviorFactory<LevelSummaryBehaviorFactory>();
        componentsRegistry.RegisterSceneBehaviorFactory<RescueSequenceBehaviorFactory>();

        // Development components
        componentsRegistry.RegisterComponentFactory<DevControlsComponentFactory>();

        // Gameplay systems and services
        componentsRegistry.RegisterSingleInstance<RespawnService>();
        componentsRegistry.RegisterSystem<RespawnSystem>();
        componentsRegistry.RegisterSystem<CheckPointSystem>();
        componentsRegistry.RegisterSingleInstance<ProximityActivationService>();
        componentsRegistry.RegisterSystem<ProximityActivationSystem>();

        // Gameplay components

        // Boss: bat
        componentsRegistry.RegisterComponentFactory<BatBossTriggerComponentFactory>();
        componentsRegistry.RegisterComponentFactory<BatBossSpawnerComponentFactory>();
        componentsRegistry.RegisterComponentFactory<BatBossComponentFactory>();
        // Boss: blue
        componentsRegistry.RegisterComponentFactory<BlueBossComponentFactory>();
        componentsRegistry.RegisterComponentFactory<BlueBossProjectileComponentFactory>();
        // Boss: pumpkin
        componentsRegistry.RegisterComponentFactory<PumpkinBossComponentFactory>();
        // Boss: worm
        componentsRegistry.RegisterComponentFactory<WormBossComponentFactory>();
        // Collectibles
        componentsRegistry.RegisterComponentFactory<CoinComponentFactory>();
        componentsRegistry.RegisterComponentFactory<DiamondComponentFactory>();
        // Common
        componentsRegistry.RegisterComponentFactory<CinematicCameraComponentFactory>();
        componentsRegistry.RegisterComponentFactory<LevelCompleteTriggerComponentFactory>();
        componentsRegistry.RegisterComponentFactory<MoveUpComponentFactory>();
        componentsRegistry.RegisterComponentFactory<SquashDeathAnimationComponentFactory>();
        // Enemies
        componentsRegistry.RegisterComponentFactory<WalkingEnemyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<WalkingSpikeEnemyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<YellowEnemyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<FishEnemyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<BatEnemyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<Bat2EnemyComponentFactory>();
        // Hints
        componentsRegistry.RegisterComponentFactory<InteractiveHintComponentFactory>();
        // Level Geometry
        componentsRegistry.RegisterComponentFactory<WaterDeepComponentFactory>();
        componentsRegistry.RegisterComponentFactory<SpikesComponentFactory>();
        componentsRegistry.RegisterComponentFactory<DropPlatformComponentFactory>();
        componentsRegistry.RegisterComponentFactory<MovingPlatformComponentFactory>();
        componentsRegistry.RegisterComponentFactory<VanishPlatformComponentFactory>();
        componentsRegistry.RegisterComponentFactory<JumpPadComponentFactory>();
        componentsRegistry.RegisterComponentFactory<LadderComponentFactory>();
        componentsRegistry.RegisterComponentFactory<ButtonComponentFactory>();
        componentsRegistry.RegisterComponentFactory<DestructibleWallComponentFactory>();
        componentsRegistry.RegisterComponentFactory<KeyComponentFactory>();
        componentsRegistry.RegisterComponentFactory<RaisingWaterComponentFactory>();
        componentsRegistry.RegisterComponentFactory<DoorComponentFactory>();
        // Pause menu
        componentsRegistry.RegisterComponentFactory<PauseMenuComponentFactory>();
        // Player
        componentsRegistry.RegisterComponentFactory<CameraMovementComponentFactory>();
        componentsRegistry.RegisterComponentFactory<PlayerComponentFactory>();
        componentsRegistry.RegisterComponentFactory<PlayerSpawnPointComponentFactory>();
        componentsRegistry.RegisterComponentFactory<CheckPointComponentFactory>();
        componentsRegistry.RegisterComponentFactory<CheckPointReachedFlyOutComponentFactory>();
        componentsRegistry.RegisterComponentFactory<PlaytimeTrackingComponentFactory>();

        // Level summary
        componentsRegistry.RegisterComponentFactory<LevelSummaryAnimationComponentFactory>();

        // Loading screen
        componentsRegistry.RegisterComponentFactory<LoadGameComponentFactory>();

        // Main menu
        componentsRegistry.RegisterComponentFactory<AnimatedBackgroundComponentFactory>();
        componentsRegistry.RegisterComponentFactory<MenuCameraPointComponentFactory>();
        componentsRegistry.RegisterComponentFactory<ViewTransitionComponentFactory>();
        componentsRegistry.RegisterComponentFactory<MainViewComponentFactory>();
        componentsRegistry.RegisterComponentFactory<SelectLevelViewComponentFactory>();
        componentsRegistry.RegisterComponentFactory<LevelPreviewComponentFactory>();
        componentsRegistry.RegisterComponentFactory<SettingsViewComponentFactory>();
        componentsRegistry.RegisterComponentFactory<StatsViewComponentFactory>();

        // Rescue sequence
        componentsRegistry.RegisterComponentFactory<RescueSequenceComponentFactory>();
        componentsRegistry.RegisterComponentFactory<KeyGateComponentFactory>();
        componentsRegistry.RegisterComponentFactory<CharacterComponentFactory>();

        // UI
        componentsRegistry.RegisterComponentFactory<NumberRendererComponentFactory>();

        // VFX
        componentsRegistry.RegisterComponentFactory<BackgroundComponentFactory>();
        componentsRegistry.RegisterComponentFactory<FadeInOutComponentFactory>();
        componentsRegistry.RegisterComponentFactory<LensShutterComponentFactory>();
        componentsRegistry.RegisterComponentFactory<SnowAtmosphericsComponentFactory>();
        componentsRegistry.RegisterComponentFactory<WallParticleComponentFactory>();
    }
}
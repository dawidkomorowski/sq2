using System;
using System.IO;
using System.Linq;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Input;
using Geisha.Engine.Physics.Systems;
using Geisha.Engine.Rendering.Backend;
using Geisha.Engine.Rendering.Components;
using Geisha.Engine.Windowing;
using SQ2.Core;
using SQ2.GamePlay.Common;
using SQ2.UI;

namespace SQ2.Development;

internal sealed class DevControlsComponent : BehaviorComponent
{
    private readonly ISceneManager _sceneManager;
    private readonly IPhysicsSystem _physicsSystem;
    private readonly IWindowingSystem _windowingSystem;
    private readonly GameSaveService _gameSaveService;
    private readonly GameStateService _gameStateService;
    private readonly IRenderingBackend _renderingBackend;

    public DevControlsComponent
    (
        Entity entity,
        ISceneManager sceneManager,
        IPhysicsSystem physicsSystem,
        IWindowingSystem windowingSystem,
        GameSaveService gameSaveService,
        GameStateService gameStateService,
        IRenderingBackend renderingBackend
    ) : base(entity)
    {
        _sceneManager = sceneManager;
        _physicsSystem = physicsSystem;
        _windowingSystem = windowingSystem;
        _gameSaveService = gameSaveService;
        _gameStateService = gameStateService;
        _renderingBackend = renderingBackend;
    }

    public override void OnStart()
    {
        var inputComponent = Entity.CreateComponent<InputComponent>();
        inputComponent.InputMapping = InputMapping.CreateBuilder()
            .MapAction("LoadRescueSequence", Key.F1)
            .MapAction("CompleteLevel", Key.F2)
            .MapAction("CaptureScreenshot", Key.F3)
            .MapAction("HideHUD", Key.F4)
            .MapAction("Reload", Key.F5)
            .MapAction("ClearSave", Key.F6)
            .MapAction("UnlockLevels", Key.F7)
            .MapAction("Respawn", Key.F8)
            .MapAction("ToggleFullscreen", Key.F11)
            .MapAction("ToggleDebugPhysics", Key.F12)
            .Build();

        inputComponent.BindAction("LoadRescueSequence", LoadRescueSequence);
        inputComponent.BindAction("CompleteLevel", CompleteLevel);
        inputComponent.BindAction("CaptureScreenshot", CaptureScreenshot);
        inputComponent.BindAction("HideHUD", HideHUD);
        inputComponent.BindAction("Reload", () => { _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.GameWorld); });
        inputComponent.BindAction("ClearSave", _gameSaveService.ClearSave);
        inputComponent.BindAction("UnlockLevels", UnlockLevels);
        inputComponent.BindAction("Respawn", Respawn);
        inputComponent.BindAction("ToggleFullscreen", ToggleFullscreen);
        inputComponent.BindAction("ToggleDebugPhysics", () => { _physicsSystem.EnableDebugRendering = !_physicsSystem.EnableDebugRendering; });
    }

    private void LoadRescueSequence()
    {
        var playerComponent = Query.GetPlayerComponent(Scene);
        _gameStateService.CompleteLevel(playerComponent.CoinsCollected);
        _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.RescueSequence);
    }

    private void CompleteLevel()
    {
        var playerComponent = Query.GetPlayerComponent(Scene);
        _gameStateService.CompleteLevel(playerComponent.CoinsCollected);
        _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.LevelSummary);
    }

    private void CaptureScreenshot()
    {
        const string directory = "Screenshots";
        Directory.CreateDirectory(directory);

        var fileName = $"{DateTime.Now:s}.png".Replace(':', '-');
        using var fileStream = File.OpenWrite(Path.Combine(directory, fileName));
        _renderingBackend.Context2D.CaptureScreenshotAsPng(fileStream);
    }

    private void HideHUD()
    {
        var uiRoot = Scene.AllEntities.Single(e => e.Name == GlobalSettings.SpecialEntities.UIRoot);

        foreach (var entity in uiRoot.GetChildrenRecursivelyIncludingRoot())
        {
            if (entity.HasComponent<SpriteRendererComponent>())
            {
                var renderer = entity.GetComponent<SpriteRendererComponent>();
                renderer.Visible = !renderer.Visible;
            }

            if (entity.HasComponent<NumberRendererComponent>())
            {
                var renderer = entity.GetComponent<NumberRendererComponent>();
                renderer.Visible = !renderer.Visible;
            }
        }
    }

    private void UnlockLevels()
    {
        _gameSaveService.GameSave.UnlockedLevel = LevelInfo.Levels.Length - 1;
        _gameSaveService.SaveGame();
    }

    private void Respawn()
    {
        var playerComponent = Query.GetPlayerComponent(Scene);
        playerComponent.KillPlayer();
    }

    private void ToggleFullscreen()
    {
        SettingsService.ToggleDisplayMode(_windowingSystem);
    }
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class DevControlsComponentFactory : ComponentFactory<DevControlsComponent>
{
    private readonly ISceneManager _sceneManager;
    private readonly IPhysicsSystem _physicsSystem;
    private readonly IWindowingSystem _windowingSystem;
    private readonly GameSaveService _gameSaveService;
    private readonly GameStateService _gameStateService;
    private readonly IRenderingBackend _renderingBackend;

    public DevControlsComponentFactory
    (
        ISceneManager sceneManager,
        IPhysicsSystem physicsSystem,
        IWindowingSystem windowingSystem,
        GameSaveService gameSaveService,
        GameStateService gameStateService,
        IRenderingBackend renderingBackend
    )
    {
        _sceneManager = sceneManager;
        _physicsSystem = physicsSystem;
        _windowingSystem = windowingSystem;
        _gameSaveService = gameSaveService;
        _gameStateService = gameStateService;
        _renderingBackend = renderingBackend;
    }

    protected override DevControlsComponent CreateComponent(Entity entity) =>
        new(
            entity,
            _sceneManager,
            _physicsSystem,
            _windowingSystem,
            _gameSaveService,
            _gameStateService,
            _renderingBackend
        );
}
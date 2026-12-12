using System;
using System.Collections.Generic;
using System.Diagnostics;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Input;
using Geisha.Engine.Rendering;
using Geisha.Engine.Rendering.Components;
using SQ2.GamePlay.Common;
using SQ2.VFX;

namespace SQ2.GamePlay.PauseMenu;

internal sealed class PauseMenuComponent : BehaviorComponent
{
    private bool _isPaused;

    // Input
    private InputComponent _inputComponent = null!;
    private const string ActionPause = "Pause";
    private const string ActionSelect = "Select";
    private const string ActionNavigateUp = "NavigateUp";

    private const string ActionNavigateDown = "NavigateDown";

    // Services
    private readonly ITimeSystem _timeSystem;
    private readonly IEngineManager _engineManager;
    private readonly ISceneManager _sceneManager;
    private readonly RespawnService _respawnService;

    // Menu
    private sealed record MenuItem(string Text, bool StayPaused, Action Action)
    {
        public TextRendererComponent? TextRendererComponent { get; set; }
    }

    private readonly List<MenuItem> _menuItems = new();
    private MenuItem _selectedMenuItem = null!;

    // UI
    private readonly List<Renderer2DComponent> _uiElements = new();

    public PauseMenuComponent(Entity entity, ITimeSystem timeSystem, IEngineManager engineManager, ISceneManager sceneManager,
        RespawnService respawnService) : base(entity)
    {
        _timeSystem = timeSystem;
        _engineManager = engineManager;
        _sceneManager = sceneManager;
        _respawnService = respawnService;
    }

    public override void OnStart()
    {
        _inputComponent = Entity.CreateComponent<InputComponent>();
        _inputComponent.InputMapping = InputMapping.CreateBuilder()
            .MapAction(ActionPause, Key.Escape)
            .MapAction(ActionPause, GamepadIndex.One, GamepadButton.Start)
            .MapAction(ActionSelect, Key.Enter)
            .MapAction(ActionSelect, GamepadIndex.One, GamepadButton.FaceBottom)
            .MapAction(ActionNavigateUp, Key.Up)
            .MapAction(ActionNavigateUp, GamepadIndex.One, GamepadButton.DPadUp)
            .MapAction(ActionNavigateUp, GamepadIndex.One, GamepadAxis.LeftStickY, 0.5)
            .MapAction(ActionNavigateDown, Key.Down)
            .MapAction(ActionNavigateDown, GamepadIndex.One, GamepadButton.DPadDown)
            .MapAction(ActionNavigateDown, GamepadIndex.One, GamepadAxis.LeftStickY, -0.5)
            .Build();

        _inputComponent.BindAction(ActionPause, OnActionPause);
        _inputComponent.BindAction(ActionSelect, OnActionSelect);
        _inputComponent.BindAction(ActionNavigateUp, OnActionNavigateUp);
        _inputComponent.BindAction(ActionNavigateDown, OnActionNavigateDown);

        CreateMenuItems();
        BuildUI();
        SetVisible(false);
    }

    public override void OnUpdate(in TimeStep timeStep)
    {
        if (_isPaused)
        {
            foreach (var menuItem in _menuItems)
            {
                Debug.Assert(menuItem.TextRendererComponent != null, "TextRendererComponent should not be null");

                menuItem.TextRendererComponent.Color = menuItem == _selectedMenuItem ? Color.White : Color.FromArgb(255, 192, 192, 192);
            }
        }
    }

    public void Enable()
    {
        _inputComponent.Enabled = true;
    }

    public void Disable()
    {
        _inputComponent.Enabled = false;

        if (_isPaused)
        {
            OnActionPause();
        }
    }

    private void CreateMenuItems()
    {
        _menuItems.Add(new MenuItem("Resume", false, () => { }));
        _menuItems.Add(new MenuItem("Last Checkpoint", true, OnAction_LastCheckpoint));
        _menuItems.Add(new MenuItem("Restart Level", true, OnAction_RestartLevel));
        _menuItems.Add(new MenuItem("Main Menu", true, OnAction_MainMenu));
        _menuItems.Add(new MenuItem("Exit Game", false, _engineManager.ScheduleEngineShutdown));

        _selectedMenuItem = _menuItems[0];
    }

    private void OnAction_LastCheckpoint()
    {
        _inputComponent.Enabled = false;
        var cameraEffectEntity = Entity.CreateChildEntity();
        var lensShutterComponent = cameraEffectEntity.CreateComponent<LensShutterComponent>();
        lensShutterComponent.Close(TimeSpan.FromMilliseconds(750));
        lensShutterComponent.OnComplete = () =>
        {
            _inputComponent.Enabled = true;
            _respawnService.RequestRespawn();
            _timeSystem.TimeScale = 1;
            lensShutterComponent.Open();
            lensShutterComponent.OnComplete = cameraEffectEntity.RemoveAfterFullFrame;
        };
    }

    private void OnAction_RestartLevel()
    {
        _inputComponent.Enabled = false;
        var fadeOutEntity = Entity.CreateChildEntity();
        var fadeInOutComponent = fadeOutEntity.CreateComponent<FadeInOutComponent>();
        fadeInOutComponent.Duration = TimeSpan.FromMilliseconds(300);
        fadeInOutComponent.OnComplete = () =>
        {
            _inputComponent.Enabled = true;
            _timeSystem.TimeScale = 1;
            _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.LoadingScreen);
        };
    }

    private void OnAction_MainMenu()
    {
        _inputComponent.Enabled = false;
        var fadeOutEntity = Entity.CreateChildEntity();
        var fadeInOutComponent = fadeOutEntity.CreateComponent<FadeInOutComponent>();
        fadeInOutComponent.Duration = TimeSpan.FromMilliseconds(300);
        fadeInOutComponent.OnComplete = () =>
        {
            _inputComponent.Enabled = true;
            _timeSystem.TimeScale = 1;
            _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.MainMenu);
        };
    }


    private void OnActionPause()
    {
        _isPaused = !_isPaused;
        _timeSystem.TimeScale = _isPaused ? 0 : 1;

        SetVisible(_isPaused);

        var playerComponent = Query.GetPlayerComponent(Scene);
        if (_isPaused)
        {
            playerComponent.DisableInput();
        }
        else
        {
            playerComponent.EnableInput();
        }

        _selectedMenuItem = _menuItems[0];
    }

    private void OnActionSelect()
    {
        if (_isPaused)
        {
            _selectedMenuItem.Action.Invoke();
            var stayPaused = _selectedMenuItem.StayPaused;

            OnActionPause();

            _timeSystem.TimeScale = stayPaused ? 0 : 1;
        }
    }

    private void OnActionNavigateUp()
    {
        if (_isPaused)
        {
            var currentIndex = _menuItems.IndexOf(_selectedMenuItem);
            var previousIndex = (currentIndex - 1 + _menuItems.Count) % _menuItems.Count;
            _selectedMenuItem = _menuItems[previousIndex];
        }
    }

    private void OnActionNavigateDown()
    {
        if (_isPaused)
        {
            var currentIndex = _menuItems.IndexOf(_selectedMenuItem);
            var nextIndex = (currentIndex + 1) % _menuItems.Count;
            _selectedMenuItem = _menuItems[nextIndex];
        }
    }

    private void SetVisible(bool visible)
    {
        foreach (var uiElement in _uiElements)
        {
            uiElement.Visible = visible;
        }
    }

    // ReSharper disable once InconsistentNaming
    private void BuildUI()
    {
        var pauseMenuSize = new Vector2(175, 110);

        var background = Entity.CreateChildEntity();
        background.CreateComponent<Transform2DComponent>();
        var backgroundRenderer = background.CreateComponent<RectangleRendererComponent>();
        backgroundRenderer.SortingLayerName = GlobalSettings.SortingLayers.UI;
        backgroundRenderer.Color = Color.FromArgb(192, 0, 0, 0);
        backgroundRenderer.Dimensions = pauseMenuSize;
        backgroundRenderer.FillInterior = true;
        _uiElements.Add(backgroundRenderer);


        var verticalOffset = 10;
        foreach (var menuItem in _menuItems)
        {
            var textEntity = Entity.CreateChildEntity();
            var textTransform = textEntity.CreateComponent<Transform2DComponent>();
            textTransform.Translation = new Vector2(-pauseMenuSize.X / 2, pauseMenuSize.Y / 2 - verticalOffset);
            var textRenderer = textEntity.CreateComponent<TextRendererComponent>();
            textRenderer.SortingLayerName = GlobalSettings.SortingLayers.UI;
            textRenderer.OrderInLayer = 1;
            textRenderer.Color = Color.White;
            textRenderer.Text = menuItem.Text;
            textRenderer.MaxWidth = pauseMenuSize.X;
            textRenderer.TextAlignment = TextAlignment.Center;
            textRenderer.FontSize = FontSize.FromDips(10);
            textRenderer.FontFamilyName = GlobalSettings.Font;
            _uiElements.Add(textRenderer);
            menuItem.TextRendererComponent = textRenderer;

            verticalOffset += 20; // Adjust this value based on your desired spacing
        }
    }
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class PauseMenuComponentFactory : ComponentFactory<PauseMenuComponent>
{
    private readonly ITimeSystem _timeSystem;
    private readonly IEngineManager _engineManager;
    private readonly ISceneManager _sceneManager;
    private readonly RespawnService _respawnService;

    public PauseMenuComponentFactory(ITimeSystem timeSystem, IEngineManager engineManager, ISceneManager sceneManager, RespawnService respawnService)
    {
        _timeSystem = timeSystem;
        _engineManager = engineManager;
        _sceneManager = sceneManager;
        _respawnService = respawnService;
    }

    protected override PauseMenuComponent CreateComponent(Entity entity) => new(entity, _timeSystem, _engineManager, _sceneManager, _respawnService);
}
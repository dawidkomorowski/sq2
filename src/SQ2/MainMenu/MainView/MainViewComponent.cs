using System;
using System.Collections.Generic;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Input;
using Geisha.Engine.Rendering;
using Geisha.Engine.Rendering.Components;
using SQ2.Core;
using SQ2.VFX;

namespace SQ2.MainMenu.MainView;

internal sealed class MainViewComponent : BehaviorComponent
{
    private const string ActionNavigateUp = "NavigateUp";
    private const string ActionNavigateDown = "NavigateDown";
    private const string ActionSelect = "Select";
    private InputComponent _inputComponent = null!;

    private const string MenuItemNewGameId = "NewGame";
    private const string MenuItemContinueId = "Continue";
    private const string MenuItemSelectLevelId = "SelectLevel";
    private const string MenuItemGameStatsId = "GameStats";
    private const string MenuItemSettingsId = "Settings";
    private const string MenuItemExitId = "Exit";
    private readonly List<Entity> _menuItems = new();
    private Entity _selectedMenuItem = null!;

    private readonly IEngineManager _engineManager;
    private readonly ISceneManager _sceneManager;
    private readonly GameStateService _gameStateService;

    public MainViewComponent(Entity entity, IEngineManager engineManager, ISceneManager sceneManager, GameStateService gameStateService) : base(entity)
    {
        _engineManager = engineManager;
        _sceneManager = sceneManager;
        _gameStateService = gameStateService;
    }

    public ViewTransitionComponent? ViewTransitionComponent { get; set; }

    public override void OnStart()
    {
        _inputComponent = Entity.CreateComponent<InputComponent>();
        _inputComponent.InputMapping = InputMapping.CreateBuilder()
            .MapAction(ActionNavigateUp, Key.Up)
            .MapAction(ActionNavigateUp, GamepadIndex.One, GamepadButton.DPadUp)
            .MapAction(ActionNavigateUp, GamepadIndex.One, GamepadAxis.LeftStickY, 0.5)
            .MapAction(ActionNavigateDown, Key.Down)
            .MapAction(ActionNavigateDown, GamepadIndex.One, GamepadButton.DPadDown)
            .MapAction(ActionNavigateDown, GamepadIndex.One, GamepadAxis.LeftStickY, -0.5)
            .MapAction(ActionSelect, Key.Enter)
            .MapAction(ActionSelect, GamepadIndex.One, GamepadButton.FaceBottom)
            .Build();

        _inputComponent.BindAction(ActionNavigateUp, OnAction_NavigateUp);
        _inputComponent.BindAction(ActionNavigateDown, OnAction_NavigateDown);
        _inputComponent.BindAction(ActionSelect, OnAction_Select);

        _inputComponent.Enabled = false; // Transition component activates view.

        var background = Entity.CreateChildEntity();
        background.CreateComponent<Transform2DComponent>();
        var backgroundRenderer = background.CreateComponent<RectangleRendererComponent>();
        backgroundRenderer.SortingLayerName = GlobalSettings.SortingLayers.Menu;
        backgroundRenderer.Color = Color.FromArgb(192, 0, 0, 0);
        backgroundRenderer.Dimensions = new Vector2(160, 140);
        backgroundRenderer.FillInterior = true;

        double menuStartY = 45;
        const double menuItemSpacing = 20;
        var menuItemsCount = 0;

        if (_gameStateService.IsContinueAvailable)
        {
            menuStartY = 55;
            _menuItems.Add(CreateMenuItem(MenuItemContinueId, "Continue", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount++)));
        }

        _menuItems.Add(CreateMenuItem(MenuItemNewGameId, "New Game", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount++)));
        _menuItems.Add(CreateMenuItem(MenuItemSelectLevelId, "Select Level", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount++)));
        _menuItems.Add(CreateMenuItem(MenuItemGameStatsId, "Game Stats", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount++)));
        _menuItems.Add(CreateMenuItem(MenuItemSettingsId, "Settings", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount++)));
        _menuItems.Add(CreateMenuItem(MenuItemExitId, "Exit", new Vector2(0, menuStartY - menuItemSpacing * menuItemsCount)));

        _selectedMenuItem = _menuItems[0];
    }

    public override void OnUpdate(in TimeStep timeStep)
    {
        foreach (var menuItem in _menuItems)
        {
            menuItem.GetComponent<TextRendererComponent>().Color = menuItem == _selectedMenuItem ? Color.White : Color.FromArgb(255, 128, 128, 128);
        }
    }

    public void OnView_Activated()
    {
        _inputComponent.Enabled = true;
    }

    private void OnAction_NavigateUp()
    {
        var currentIndex = _menuItems.IndexOf(_selectedMenuItem);
        var previousIndex = (currentIndex - 1 + _menuItems.Count) % _menuItems.Count;
        _selectedMenuItem = _menuItems[previousIndex];
    }

    private void OnAction_NavigateDown()
    {
        var currentIndex = _menuItems.IndexOf(_selectedMenuItem);
        var nextIndex = (currentIndex + 1) % _menuItems.Count;
        _selectedMenuItem = _menuItems[nextIndex];
    }

    private void OnAction_Select()
    {
        switch (_selectedMenuItem.Name)
        {
            case MenuItemNewGameId:
            {
                _inputComponent.Enabled = false;
                var entity = Entity.CreateChildEntity();
                var fadeOutComponent = entity.CreateComponent<FadeInOutComponent>();
                fadeOutComponent.Duration = TimeSpan.FromMilliseconds(300);
                fadeOutComponent.OnComplete = () =>
                {
                    _gameStateService.StartNewGame();
                    _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.LoadingScreen);
                };
                break;
            }
            case MenuItemContinueId:
            {
                _inputComponent.Enabled = false;
                var entity = Entity.CreateChildEntity();
                var fadeOutComponent = entity.CreateComponent<FadeInOutComponent>();
                fadeOutComponent.Duration = TimeSpan.FromMilliseconds(300);
                fadeOutComponent.OnComplete = () =>
                {
                    _gameStateService.ContinueGame();
                    _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.LoadingScreen);
                };
                break;
            }
            case MenuItemSelectLevelId:
            {
                _inputComponent.Enabled = false;
                ViewTransitionComponent?.ChangeView(ViewTransitionComponent.View.SelectLevelView);

                break;
            }
            case MenuItemGameStatsId:
            {
                _inputComponent.Enabled = false;
                ViewTransitionComponent?.ChangeView(ViewTransitionComponent.View.StatsView);

                break;
            }
            case MenuItemSettingsId:
            {
                _inputComponent.Enabled = false;
                ViewTransitionComponent?.ChangeView(ViewTransitionComponent.View.SettingsView);

                break;
            }
            case MenuItemExitId:
            {
                _engineManager.ScheduleEngineShutdown();
                break;
            }
        }
    }

    private Entity CreateMenuItem(string id, string text, Vector2 position)
    {
        var menuItemEntity = Entity.CreateChildEntity();
        menuItemEntity.Name = id;
        var transform = menuItemEntity.CreateComponent<Transform2DComponent>();
        transform.Translation = position;
        var textRenderer = menuItemEntity.CreateComponent<TextRendererComponent>();
        textRenderer.Text = text;
        textRenderer.Color = Color.White;
        textRenderer.FontSize = FontSize.FromDips(12);
        textRenderer.MaxWidth = 300;
        textRenderer.TextAlignment = TextAlignment.Center;
        textRenderer.Pivot = new Vector2(150, 0);
        textRenderer.SortingLayerName = GlobalSettings.SortingLayers.MenuForeground;
        textRenderer.FontFamilyName = GlobalSettings.Font;
        return menuItemEntity;
    }
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class MainViewComponentFactory : ComponentFactory<MainViewComponent>
{
    private readonly IEngineManager _engineManager;
    private readonly ISceneManager _sceneManager;
    private readonly GameStateService _gameStateService;

    public MainViewComponentFactory(IEngineManager engineManager, ISceneManager sceneManager, GameStateService gameStateService)
    {
        _engineManager = engineManager;
        _sceneManager = sceneManager;
        _gameStateService = gameStateService;
    }

    protected override MainViewComponent CreateComponent(Entity entity) => new(entity, _engineManager, _sceneManager, _gameStateService);
}
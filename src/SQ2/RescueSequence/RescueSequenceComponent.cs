using System;
using System.Linq;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Assets;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Rendering;
using Geisha.Engine.Rendering.Components;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.PauseMenu;
using SQ2.GamePlay.Player;
using SQ2.VFX;

namespace SQ2.RescueSequence;

internal sealed class RescueSequenceComponent : BehaviorComponent
{
    private Stage _stage = Stage.Start;
    private TimeSpan _waitTimer = TimeSpan.Zero;

    private readonly IAssetStore _assetStore;
    private readonly ISceneManager _sceneManager;

    private CinematicCameraComponent _cinematicCamera = null!;
    private CameraMovementComponent _cameraMovementComponent = null!;
    private PauseMenuComponent _pauseMenu = null!;
    private PlayerComponent _playerComponent = null!;
    private Transform2DComponent _playerTransform = null!;
    private KeyGateComponent _keyGate = null!;
    private CharacterComponent _characterComponent = null!;

    private Entity? _key;

    public RescueSequenceComponent(Entity entity, IAssetStore assetStore, ISceneManager sceneManager) : base(entity)
    {
        _assetStore = assetStore;
        _sceneManager = sceneManager;
    }

    public override void OnStart()
    {
        _cinematicCamera = Query.GetCinematicCameraComponent(Scene);
        _cameraMovementComponent = Query.GetCameraMovementComponent(Scene);
        _pauseMenu = Query.GetPauseMenuComponent(Scene);
        _playerComponent = Query.GetPlayerComponent(Scene);
        _playerTransform = Query.GetPlayerTransformComponent(Scene);
        _keyGate = Scene.RootEntities.Single(e => e.HasComponent<KeyGateComponent>()).GetComponent<KeyGateComponent>();
        _characterComponent = Scene.RootEntities.Single(e => e.HasComponent<CharacterComponent>()).GetComponent<CharacterComponent>();
    }

    public override void OnFixedUpdate()
    {
        switch (_stage)
        {
            case Stage.Start:
            {
                _cinematicCamera.ShowImmediate();
                _pauseMenu.Disable();
                _playerComponent.DisableInput();

                _key = _playerComponent.Entity.CreateChildEntity();
                var keyTransform = _key.CreateComponent<Transform2DComponent>();
                keyTransform.Translation = new Vector2(-12, -5);
                keyTransform.Scale = new Vector2(-1, 1);
                keyTransform.IsInterpolated = true;
                var keyRenderer = _key.CreateComponent<SpriteRendererComponent>();
                keyRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
                keyRenderer.OrderInLayer = 1;
                keyRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("d9168910-07b8-4522-87f3-149d04cd509c"));

                _cameraMovementComponent.PointOfInterest = _characterComponent.Entity.GetComponent<Transform2DComponent>();

                _playerComponent.ForceMoveLeft = true;
                _stage = Stage.ApproachGate;
                break;
            }
            case Stage.ApproachGate:
            {
                var keyGateTransform = _keyGate.Entity.GetComponent<Transform2DComponent>();
                if (_playerTransform.Translation.Distance(keyGateTransform.Translation) < 40)
                {
                    _playerComponent.ForceMoveLeft = false;
                    _waitTimer = TimeSpan.Zero;
                    _stage = Stage.OpenGate;
                }

                break;
            }
            case Stage.OpenGate:
            {
                _waitTimer += TimeStep.FixedDeltaTime;
                if (_waitTimer > TimeSpan.FromMilliseconds(500))
                {
                    if (_key is not null)
                    {
                        _key.RemoveAfterFixedTimeStep();
                        _key = null;
                    }

                    _keyGate.Open();
                    _stage = Stage.WaitForGateOpen;
                }

                break;
            }
            case Stage.WaitForGateOpen:
            {
                _cameraMovementComponent.ShakeCamera(0.5);
                if (_keyGate.IsOpen)
                {
                    _waitTimer = TimeSpan.Zero;
                    _stage = Stage.WaitAfterGateIsOpen;
                }

                break;
            }
            case Stage.WaitAfterGateIsOpen:
            {
                _waitTimer += TimeStep.FixedDeltaTime;
                if (_waitTimer > TimeSpan.FromMilliseconds(750))
                {
                    _stage = Stage.ApproachFriend;
                }

                break;
            }
            case Stage.ApproachFriend:
            {
                _playerComponent.ForceMoveLeft = true;

                var characterTransform = _characterComponent.Entity.GetComponent<Transform2DComponent>();
                if (_playerTransform.Translation.Distance(characterTransform.Translation) < 60)
                {
                    _playerComponent.ForceMoveLeft = false;
                    _waitTimer = TimeSpan.Zero;
                    _stage = Stage.WaitAtFriend;
                }

                break;
            }
            case Stage.WaitAtFriend:
            {
                _waitTimer += TimeStep.FixedDeltaTime;
                if (_waitTimer > TimeSpan.FromMilliseconds(500))
                {
                    _waitTimer = TimeSpan.Zero;
                    _stage = Stage.JumpCycle;
                }

                break;
            }
            case Stage.JumpCycle:
            {
                _waitTimer += TimeStep.FixedDeltaTime;
                _characterComponent.CycleJumping = true;

                if (_waitTimer > TimeSpan.FromMilliseconds(2000))
                {
                    var camera = _cinematicCamera.Entity;
                    var fadeOutEntity = camera.CreateChildEntity();
                    var fadeInOutComponent = fadeOutEntity.CreateComponent<FadeInOutComponent>();
                    fadeInOutComponent.Mode = FadeInOutComponent.FadeMode.Out;
                    fadeInOutComponent.Duration = TimeSpan.FromSeconds(2);
                    fadeInOutComponent.OnComplete = () => { _sceneManager.LoadEmptyScene(GlobalSettings.SceneNames.LevelSummary); };

                    _stage = Stage.WaitForFadeOut;
                }

                break;
            }
            case Stage.WaitForFadeOut:
            {
                break;
            }
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private enum Stage
    {
        Start,
        ApproachGate,
        OpenGate,
        WaitForGateOpen,
        WaitAfterGateIsOpen,
        ApproachFriend,
        WaitAtFriend,
        JumpCycle,
        WaitForFadeOut
    }
}

internal sealed class RescueSequenceComponentFactory : ComponentFactory<RescueSequenceComponent>
{
    private readonly IAssetStore _assetStore;
    private readonly ISceneManager _sceneManager;

    public RescueSequenceComponentFactory(IAssetStore assetStore, ISceneManager sceneManager)
    {
        _assetStore = assetStore;
        _sceneManager = sceneManager;
    }

    protected override RescueSequenceComponent CreateComponent(Entity entity) => new(entity, _assetStore, _sceneManager);
}
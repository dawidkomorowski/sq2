using System;
using System.Linq;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.SceneModel;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.PauseMenu;
using SQ2.GamePlay.Player;

namespace SQ2.RescueSequence;

internal sealed class RescueSequenceComponent : BehaviorComponent
{
    private Stage _stage = Stage.Start;
    private TimeSpan _waitTimer = TimeSpan.Zero;

    private CinematicCameraComponent _cinematicCamera = null!;
    private CameraMovementComponent _cameraMovementComponent = null!;
    private PauseMenuComponent _pauseMenu = null!;
    private PlayerComponent _playerComponent = null!;
    private Transform2DComponent _playerTransform = null!;
    private KeyGateComponent _keyGate = null!;

    public RescueSequenceComponent(Entity entity) : base(entity)
    {
    }

    public override void OnStart()
    {
        _cinematicCamera = Query.GetCinematicCameraComponent(Scene);
        _cameraMovementComponent = Query.GetCameraMovementComponent(Scene);
        _pauseMenu = Query.GetPauseMenuComponent(Scene);
        _playerComponent = Query.GetPlayerComponent(Scene);
        _playerTransform = Query.GetPlayerTransformComponent(Scene);
        _keyGate = Scene.RootEntities.Single(e => e.HasComponent<KeyGateComponent>()).GetComponent<KeyGateComponent>();
    }

    public override void OnFixedUpdate()
    {
        switch (_stage)
        {
            case Stage.Start:
            {
                _cinematicCamera.Show();
                _pauseMenu.Disable();
                _playerComponent.DisableInput();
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
        ApproachFriend
    }
}

internal sealed class RescueSequenceComponentFactory : ComponentFactory<RescueSequenceComponent>
{
    protected override RescueSequenceComponent CreateComponent(Entity entity) => new(entity);
}
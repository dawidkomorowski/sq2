using System;
using System.Collections.Generic;
using System.Linq;
using Geisha.Engine.Animation.Components;
using Geisha.Engine.Core;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Diagnostics;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Input;
using Geisha.Engine.Physics;
using Geisha.Engine.Physics.Components;
using Geisha.Engine.Rendering.Components;
using SQ2.Core;
using SQ2.Development;
using SQ2.GamePlay.Boss.Blue;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.Enemies;
using SQ2.GamePlay.LevelGeometry;
using SQ2.GamePlay.PauseMenu;
using SQ2.UI;
using SQ2.VFX;

namespace SQ2.GamePlay.Player;

internal sealed class PlayerComponent : BehaviorComponent, IRespawnable
{
    // Game Services
    private readonly GameStateService _gameStateService;

    // Input Actions
    private const string MoveLeftAction = "MoveLeft";
    private const string MoveRightAction = "MoveRight";
    private const string MoveUpAction = "MoveUp";
    private const string MoveDownAction = "MoveDown";
    private const string JumpAction = "Jump";
    private const string EnterDoorAction = "EnterDoor";

    // Debugging
    private readonly bool _enableDebugDraw = DevConfig.DebugDraw.Ladders;
    private readonly IDebugRenderer _debugRenderer;

    // Movement and Physics
    private KinematicRigidBody2DComponent _kinematicBodyComponent = null!;
    private RectangleColliderComponent _rectangleColliderComponent = null!;
    private Transform2DComponent _transform2DComponent = null!;
    private InputComponent _inputComponent = null!;
    private readonly List<Contact2D> _contacts = new();
    private int _jumpPressFrames;
    private bool _lastJumpState;
    internal bool ForceMoveRight { get; set; }
    internal bool ForceMoveLeft { get; set; }

    // Camera
    private CameraMovementComponent _cameraMovementComponent = null!;

    // Animation
    private SpriteAnimationComponent _spriteAnimationComponent = null!;
    private Transform2DComponent _spriteTransformComponent = null!;
    private Transform2D _spriteDefaultTransform;
    private double _ladderClimbingAnimationTimer;

    // Ladders
    private readonly Vector2 _ladderClimbRange = new(9, 9);
    private AxisAlignedRectangle[] _ladderHitBoxes = Array.Empty<AxisAlignedRectangle>();
    private int _reclimbAfterJumpCooldown;

    // Respawn and Checkpoints
    private readonly RespawnService _respawnService;
    private PlayerSpawnPointComponent _playerSpawnPointComponent = null!;
    internal CheckPointComponent? ActiveCheckPoint { get; set; }

    // Doors
    internal DoorComponent? DoorInRange { get; set; }
    private bool _enterDoorRequested;

    // Coins
    private NumberRendererComponent _coinNumberRendererComponent = null!;
    public int CoinsCollected { get; set; }
    public int CoinsCollectedSavedByCheckPoint { get; set; }

    // Death
    private bool _isAlive = true;
    private readonly ITimeSystem _timeSystem;
    private readonly EntityFactory _entityFactory;
    private SpriteRendererComponent _spriteRendererComponent = null!;
    private PauseMenuComponent _pauseMenuComponent = null!;

    public PlayerComponent(Entity entity, IDebugRenderer debugRenderer, RespawnService respawnService, GameStateService gameStateService,
        ITimeSystem timeSystem, EntityFactory entityFactory) : base(entity)
    {
        _debugRenderer = debugRenderer;
        _respawnService = respawnService;
        _gameStateService = gameStateService;
        _timeSystem = timeSystem;
        _entityFactory = entityFactory;
    }

    public override void OnStart()
    {
        _kinematicBodyComponent = Entity.GetComponent<KinematicRigidBody2DComponent>();
        _rectangleColliderComponent = Entity.GetComponent<RectangleColliderComponent>();
        _transform2DComponent = Entity.GetComponent<Transform2DComponent>();
        _inputComponent = Entity.GetComponent<InputComponent>();
        _spriteAnimationComponent = Entity.Children[0].GetComponent<SpriteAnimationComponent>();
        _spriteTransformComponent = Entity.Children[0].GetComponent<Transform2DComponent>();
        _spriteRendererComponent = Entity.Children[0].GetComponent<SpriteRendererComponent>();
        _spriteDefaultTransform = _spriteTransformComponent.Transform;

        _inputComponent.InputMapping = InputMapping.CreateBuilder()
            .MapAction(MoveLeftAction, Key.Left)
            .MapAction(MoveLeftAction, GamepadIndex.One, GamepadButton.DPadLeft)
            .MapAction(MoveLeftAction, GamepadIndex.One, GamepadAxis.LeftStickX, -0.5)
            .MapAction(MoveRightAction, Key.Right)
            .MapAction(MoveRightAction, GamepadIndex.One, GamepadButton.DPadRight)
            .MapAction(MoveRightAction, GamepadIndex.One, GamepadAxis.LeftStickX, 0.5)
            .MapAction(MoveUpAction, Key.Up)
            .MapAction(MoveUpAction, GamepadIndex.One, GamepadButton.DPadUp)
            .MapAction(MoveUpAction, GamepadIndex.One, GamepadAxis.LeftStickY, 0.5)
            .MapAction(MoveDownAction, Key.Down)
            .MapAction(MoveDownAction, GamepadIndex.One, GamepadButton.DPadDown)
            .MapAction(MoveDownAction, GamepadIndex.One, GamepadAxis.LeftStickY, -0.5)
            .MapAction(JumpAction, Key.Space)
            .MapAction(JumpAction, GamepadIndex.One, GamepadButton.FaceBottom)
            .MapAction(EnterDoorAction, Key.Enter)
            .MapAction(EnterDoorAction, GamepadIndex.One, GamepadButton.FaceLeft)
            .Build();

        _inputComponent.BindAction(EnterDoorAction, RequestEnterDoor);

        _playerSpawnPointComponent = Scene.RootEntities.Single(e => e.HasComponent<PlayerSpawnPointComponent>()).GetComponent<PlayerSpawnPointComponent>();

        _ladderHitBoxes = Scene.RootEntities
            .Where(e => e.HasComponent<LadderComponent>())
            .Select(e => e.GetComponent<LadderComponent>().HitBox)
            .ToArray();

        _cameraMovementComponent = Query.GetCameraMovementComponent(Scene);

        _coinNumberRendererComponent = Scene.AllEntities
            .Single(e => e.Name == GlobalSettings.HudElements.CoinCounter).Children
            .Single(e => e.HasComponent<NumberRendererComponent>())
            .GetComponent<NumberRendererComponent>();

        _pauseMenuComponent = Query.GetPauseMenuComponent(Scene);
    }

    public override void OnFixedUpdate()
    {
        if (!_isAlive)
        {
            _kinematicBodyComponent.LinearVelocity = Vector2.Zero;
            return;
        }

        var contacts = _rectangleColliderComponent.GetContactsAsSpan(_contacts);

        if (CheckForCollisionsWithOtherEntities(contacts))
        {
            return;
        }

        var isOnGround = IsOnGround(contacts);
        var isOnLadder = IsOnLadder(_transform2DComponent.Translation);

        if (_reclimbAfterJumpCooldown > 0)
        {
            _reclimbAfterJumpCooldown--;
        }

        if (isOnLadder && !isOnGround)
        {
            var linearVelocity = _kinematicBodyComponent.LinearVelocity;

            linearVelocity = ClimbLadderLogic(linearVelocity);

            _kinematicBodyComponent.LinearVelocity = linearVelocity;
        }
        else
        {
            Movement.ApplyGravity(_kinematicBodyComponent);

            var linearVelocity = _kinematicBodyComponent.LinearVelocity;

            linearVelocity = HorizontalMovementLogic(linearVelocity);
            linearVelocity = JumpLogic(linearVelocity, isOnGround);

            if (isOnLadder && _inputComponent.GetActionState(MoveUpAction))
            {
                linearVelocity = ClimbLadderLogic(linearVelocity);
            }

            _kinematicBodyComponent.LinearVelocity = linearVelocity;
        }

        EnterDoorLogic();

        UpdateHorizontalSpriteFacing();
        UpdateAnimationState(_kinematicBodyComponent.LinearVelocity, isOnGround, isOnLadder);
    }

    public override void OnUpdate(in TimeStep timeStep)
    {
        _coinNumberRendererComponent.Value = CoinsCollected;

        if (_enableDebugDraw)
        {
            foreach (var ladderHitBox in _ladderHitBoxes)
            {
                _debugRenderer.DrawRectangle(ladderHitBox, Color.Red, Matrix3x3.Identity);
            }

            _debugRenderer.DrawRectangle(new AxisAlignedRectangle(_transform2DComponent.Translation, _ladderClimbRange), Color.Red, Matrix3x3.Identity);
        }
    }

    private bool CheckForCollisionsWithOtherEntities(ReadOnlySpan<Contact2D> contacts)
    {
        foreach (var contact2D in contacts)
        {
            if (contact2D.OtherCollider.Entity.Root.HasComponent<SpikesComponent>())
            {
                KillPlayer();
                return true;
            }

            if (contact2D.OtherCollider.Entity.Root.HasComponent<WaterDeepComponent>())
            {
                KillPlayer();
                return true;
            }
        }

        return false;
    }

    private static bool IsOnGround(ReadOnlySpan<Contact2D> contacts)
    {
        foreach (var contact2D in contacts)
        {
            if (contact2D.CollisionNormal.Y > 0)
            {
                // Ignore jump pads when checking for ground because they automatically launch the player.
                if (contact2D.OtherCollider.Entity.Root.HasComponent<JumpPadComponent>())
                {
                    continue;
                }

                // Ignore blue enemies when checking for ground because they automatically bounce the player.
                if (contact2D.OtherCollider.Entity.Root.HasComponent<WalkingEnemyComponent>())
                {
                    continue;
                }

                // Ignore blue boss when checking for ground because it automatically bounce the player.
                if (contact2D.OtherCollider.Entity.Root.HasComponent<BlueBossComponent>())
                {
                    continue;
                }

                return true;
            }
        }

        return false;
    }

    private Vector2 HorizontalMovementLogic(Vector2 linearVelocity)
    {
        const double maxSpeed = 100;
        const double acceleration = 250;
        const double deceleration = 450;

        var dt = TimeStep.FixedDeltaTimeSeconds;

        var moveLeftState = GetActionState_MoveLeft();
        var moveRightState = GetActionState_MoveRight();

        if (moveLeftState && !moveRightState)
        {
            var effectiveAcceleration = linearVelocity.X > 0 ? deceleration : acceleration;
            var verticalVelocity = linearVelocity.X - effectiveAcceleration * dt;
            linearVelocity = linearVelocity.WithX(verticalVelocity);
        }

        if (moveRightState && !moveLeftState)
        {
            var effectiveAcceleration = linearVelocity.X < 0 ? deceleration : acceleration;
            var verticalVelocity = linearVelocity.X + effectiveAcceleration * dt;
            linearVelocity = linearVelocity.WithX(verticalVelocity);
        }

        if (moveLeftState == moveRightState)
        {
            if (Math.Abs(linearVelocity.X) < deceleration * dt)
            {
                linearVelocity = linearVelocity.WithX(0);
            }
            else
            {
                var verticalVelocity = linearVelocity.X - Math.Sign(linearVelocity.X) * deceleration * dt;
                linearVelocity = linearVelocity.WithX(verticalVelocity);
            }
        }

        if (Math.Abs(linearVelocity.X) > maxSpeed)
        {
            linearVelocity = linearVelocity.WithX(Math.Sign(linearVelocity.X) * maxSpeed);
        }

        return linearVelocity;
    }

    private Vector2 JumpLogic(Vector2 linearVelocity, bool isOnGround)
    {
        const int maxJumpPressFrames = 30;
        const double baseJumpSpeed = 150;
        const double longJumpAcceleration = 500;

        var jumpState = _inputComponent.GetActionState(JumpAction);

        if (jumpState && _jumpPressFrames is > 0 and < maxJumpPressFrames)
        {
            _jumpPressFrames++;
            var jumpAcceleration = longJumpAcceleration - longJumpAcceleration * _jumpPressFrames / maxJumpPressFrames;
            linearVelocity = linearVelocity.WithY(linearVelocity.Y + jumpAcceleration * TimeStep.FixedDeltaTimeSeconds);
        }

        if (isOnGround && _jumpPressFrames == 0 && jumpState && !_lastJumpState)
        {
            _jumpPressFrames++;
            linearVelocity = linearVelocity.WithY(baseJumpSpeed);
        }

        if (!jumpState)
        {
            _jumpPressFrames = 0;
        }

        _lastJumpState = jumpState;

        return linearVelocity;
    }

    private bool IsOnLadder(in Vector2 translation)
    {
        var playerHitBox = new AxisAlignedRectangle(translation, _ladderClimbRange);
        foreach (var ladderHitBox in _ladderHitBoxes)
        {
            if (ladderHitBox.Overlaps(playerHitBox)) return true;
        }

        return false;
    }

    private Vector2 ClimbLadderLogic(Vector2 linearVelocity)
    {
        if (_reclimbAfterJumpCooldown > 0)
        {
            return linearVelocity;
        }

        const double climbSpeed = 40;

        linearVelocity = new Vector2(0, 0);

        if (GetActionState_MoveLeft())
        {
            linearVelocity += new Vector2(-1, 0);
        }

        if (GetActionState_MoveRight())
        {
            linearVelocity += new Vector2(1, 0);
        }

        if (_inputComponent.GetActionState(MoveUpAction))
        {
            linearVelocity += new Vector2(0, 1);
        }

        if (_inputComponent.GetActionState(MoveDownAction))
        {
            linearVelocity += new Vector2(0, -1);
        }

        linearVelocity = linearVelocity.OfLength(climbSpeed);

        // Prevent climbing out of ladder upwards.
        var newTranslation = _transform2DComponent.Translation + linearVelocity * TimeStep.FixedDeltaTimeSeconds;
        if (!IsOnLadder(newTranslation) && linearVelocity.Y > 0)
        {
            linearVelocity = linearVelocity.WithY(0);
        }

        // Jumping off the ladder.
        var jumpState = _inputComponent.GetActionState(JumpAction);

        if (jumpState && !_lastJumpState)
        {
            var jumpDirection = -Math.Sign(_transform2DComponent.Scale.X);
            linearVelocity = new Vector2(150 * jumpDirection, 50);
            _reclimbAfterJumpCooldown = 10; // Prevent re-climbing immediately after jump.
        }

        _lastJumpState = jumpState;

        return linearVelocity;
    }

    private void RequestEnterDoor()
    {
        _enterDoorRequested = true;
    }

    private void EnterDoorLogic()
    {
        if (_enterDoorRequested && DoorInRange is not null)
        {
            DoorInRange.EnterDoor();
        }

        _enterDoorRequested = false;
    }

    private void UpdateAnimationState(Vector2 linearVelocity, bool isOnGround, bool isOnLadder)
    {
        _spriteTransformComponent.Transform = _spriteDefaultTransform;

        if (isOnGround)
        {
            // On ground
            if (linearVelocity.X != 0)
            {
                // Moving
                if (!_spriteAnimationComponent.IsPlaying)
                {
                    // ReSharper disable once CompareOfFloatsByEqualityOperator
                    if (_spriteAnimationComponent.Position == 0.5)
                    {
                        // Landing
                        _spriteAnimationComponent.Position = 0;
                    }
                    else
                    {
                        _spriteAnimationComponent.Position = 0.5;
                    }

                    _spriteAnimationComponent.Resume();
                }
            }
            else
            {
                // Idle
                _spriteAnimationComponent.Pause();
                _spriteAnimationComponent.Position = 0;
            }
        }
        else
        {
            if (isOnLadder)
            {
                // Climbing ladder
                _spriteAnimationComponent.Pause();
                _spriteAnimationComponent.Position = 0;

                if (linearVelocity != Vector2.Zero)
                {
                    _ladderClimbingAnimationTimer += TimeStep.FixedDeltaTimeSeconds;
                    var leaningAngle = Math.Sin(_ladderClimbingAnimationTimer * 15) * 4;
                    _spriteTransformComponent.Rotation = Angle.DegreesToRadians(leaningAngle);
                }
            }
            else
            {
                // In air
                _spriteAnimationComponent.Pause();
                _spriteAnimationComponent.Position = 0.5;
            }
        }
    }

    /// <summary>
    ///     Updates the horizontal facing of the player's sprite based on user input, not based on velocity like for other
    ///     entities.
    /// </summary>
    private void UpdateHorizontalSpriteFacing()
    {
        var moveLeftState = GetActionState_MoveLeft();
        var moveRightState = GetActionState_MoveRight();

        if (moveLeftState && !moveRightState && _transform2DComponent.Transform.Scale.X < 0)
        {
            _transform2DComponent.SetTransformImmediate(_transform2DComponent.Transform with { Scale = new Vector2(1, 1) });
        }

        if (moveRightState && !moveLeftState && _transform2DComponent.Transform.Scale.X > 0)
        {
            _transform2DComponent.SetTransformImmediate(_transform2DComponent.Transform with { Scale = new Vector2(-1, 1) });
        }
    }

    public void KillPlayer()
    {
        if (!_isAlive)
        {
            return;
        }

        _isAlive = false;
        _gameStateService.RegisterPlayerDeath();
        _pauseMenuComponent.Disable();
        _timeSystem.TimeScale = 0;
        _spriteRendererComponent.Visible = false;

        var smokePuffEntity = _entityFactory.CreateSmokePuffAnimation(Scene, _transform2DComponent.Translation);
        smokePuffEntity.GetComponent<SpriteAnimationComponent>().IgnoreTimeScale = true;
        smokePuffEntity.GetComponent<SpriteRendererComponent>().OrderInLayer = 200;

        var ghostEntity = _entityFactory.CreateGhostAnimation(Scene, _transform2DComponent.Translation);
        ghostEntity.GetComponent<SpriteAnimationComponent>().IgnoreTimeScale = true;
        ghostEntity.GetComponent<SpriteRendererComponent>().OrderInLayer = 199;
        ghostEntity.CreateComponent<MoveUpComponent>();

        var cameraEffectEntity = _cameraMovementComponent.Entity.CreateChildEntity();
        var lensShutterComponent = cameraEffectEntity.CreateComponent<LensShutterComponent>();
        lensShutterComponent.Close();
        lensShutterComponent.OnComplete = () =>
        {
            ghostEntity.RemoveAfterFullFrame();
            _respawnService.RequestRespawn();
            _timeSystem.TimeScale = 1;
            lensShutterComponent.Open();
            lensShutterComponent.OnComplete = cameraEffectEntity.RemoveAfterFullFrame;
            _pauseMenuComponent.Enable();
        };
    }

    public void Respawn()
    {
        _isAlive = true;
        _spriteRendererComponent.Visible = true;
        _kinematicBodyComponent.LinearVelocity = Vector2.Zero;

        var spawnPosition = ActiveCheckPoint is null
            ? _playerSpawnPointComponent.Entity.GetComponent<Transform2DComponent>().Translation
            : ActiveCheckPoint.Entity.GetComponent<Transform2DComponent>().Translation;
        TeleportTo(spawnPosition);

        DoorInRange = null;
        CoinsCollected = CoinsCollectedSavedByCheckPoint;
    }

    public void TeleportTo(Vector2 position, bool updateCamera = true)
    {
        _transform2DComponent.SetTransformImmediate(_transform2DComponent.Transform with
        {
            Translation = position
        });

        if (updateCamera)
        {
            _cameraMovementComponent.TeleportTo(position);
        }
    }

    public void EnableInput()
    {
        _inputComponent.Enabled = true;
        // Set last jump state to true to avoid triggering jump when resuming the game from pause when using gamepad.
        // Gamepad maps A to accept and to jump so both actions get triggered when the button is pressed.
        _lastJumpState = true;
    }

    public void DisableInput()
    {
        _inputComponent.Enabled = false;
    }

    private bool GetActionState_MoveLeft() => _inputComponent.GetActionState(MoveLeftAction) || ForceMoveLeft;
    private bool GetActionState_MoveRight() => _inputComponent.GetActionState(MoveRightAction) || ForceMoveRight;
}

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class PlayerComponentFactory : ComponentFactory<PlayerComponent>
{
    private readonly IDebugRenderer _debugRenderer;
    private readonly RespawnService _respawnService;
    private readonly GameStateService _gameStateService;
    private readonly ITimeSystem _timeSystem;
    private readonly EntityFactory _entityFactory;

    public PlayerComponentFactory(IDebugRenderer debugRenderer, RespawnService respawnService, GameStateService gameStateService, ITimeSystem timeSystem,
        EntityFactory entityFactory)
    {
        _debugRenderer = debugRenderer;
        _respawnService = respawnService;
        _gameStateService = gameStateService;
        _timeSystem = timeSystem;
        _entityFactory = entityFactory;
    }

    protected override PlayerComponent CreateComponent(Entity entity)
        => new(entity, _debugRenderer, _respawnService, _gameStateService, _timeSystem, _entityFactory);
}
using System;
using Geisha.Engine.Animation;
using Geisha.Engine.Animation.Components;
using Geisha.Engine.Core.Assets;
using Geisha.Engine.Core.Components;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Input;
using Geisha.Engine.Physics;
using Geisha.Engine.Physics.Components;
using Geisha.Engine.Rendering;
using Geisha.Engine.Rendering.Components;
using SQ2.Development;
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
using SQ2.GamePlay.Player;
using SQ2.MainMenu;
using SQ2.RescueSequence;
using SQ2.UI;
using SQ2.VFX;

namespace SQ2.Core;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class EntityFactory
{
    private readonly IAssetStore _assetStore;

    public EntityFactory(IAssetStore assetStore)
    {
        _assetStore = assetStore;
    }

    public Entity CreateDevControls(Scene scene)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<DevControlsComponent>();
        return entity;
    }

    public Entity CreatePlayerSpawnPoint(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<PlayerSpawnPointComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        return entity;
    }

    public Entity CreateCheckPoint(Scene scene, int tx, int ty, AssetId assetId)
    {
        var entity = scene.CreateEntity();
        var checkPointComponent = entity.CreateComponent<CheckPointComponent>();
        checkPointComponent.ActiveSprite = _assetStore.GetAsset<Sprite>(assetId);
        checkPointComponent.InactiveSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("677b676e-d1c8-44c0-8c26-6ef0e5fcacbb"));
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = checkPointComponent.InactiveSprite;
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreatePlayer(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<PlayerComponent>();
        entity.CreateComponent<InputComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(14, 22);
        rectangleColliderComponent.CollisionLayer = CollisionBitmask.FromBit(GlobalSettings.CollisionLayers.Player);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0, 1);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("d7a11945-11f6-41a3-90fb-46dae40c6c56")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");

        return entity;
    }

    public Entity CreateCharacter(Scene scene, Vector2 position, CharacterSkin skin)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<CharacterComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.Scale = new Vector2(-1, 1);
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(14, 22);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0, 1);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();

        var assetId = skin switch
        {
            CharacterSkin.Blue => AssetId.Parse("29198879-8fa2-49b5-bba8-e33da22b9741"),
            CharacterSkin.Pink => AssetId.Parse("15c53ee2-5784-4ec1-bdba-8a0267bd7d18"),
            CharacterSkin.Yellow => AssetId.Parse("4646d160-4042-4c75-b09b-97f8a86b2196"),
            CharacterSkin.Beige => AssetId.Parse("a5a2e083-394a-4a6e-8098-cb0f827f2b40"),
            _ => throw new ArgumentOutOfRangeException(nameof(skin), skin, null)
        };
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(assetId));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");
        spriteAnimationComponent.Pause();

        return entity;
    }

    public Entity CreateStaticGeometry(Scene scene, int tx, int ty, AssetId assetId, Orientation orientation)
    {
        var entity = scene.CreateEntity();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        entity.CreateComponent<TileColliderComponent>();

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        spriteTransform2DComponent.Rotation = orientation.GetRotation();
        spriteTransform2DComponent.Scale = orientation.GetScale() * 1.01;

        spriteRendererComponent.IsStatic = true;

        return entity;
    }

    public Entity CreateStaticDecor(Scene scene, int tx, int ty, AssetId assetId, Orientation orientation, string sortingLayerName, int layerIndex)
    {
        var entity = scene.CreateEntity();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.SortingLayerName = sortingLayerName;
        spriteRendererComponent.OrderInLayer = layerIndex * 10; // Multiply by 10 to leave space for other entities in the same layer

        transform2DComponent.Rotation = orientation.GetRotation();
        transform2DComponent.Scale = orientation.GetScale() * 1.01;

        spriteRendererComponent.IsStatic = true;

        return entity;
    }

    public Entity CreateAnimatedDecor(Scene scene, int tx, int ty, AssetId assetId, Orientation orientation, string sortingLayerName, int layerIndex)
    {
        var entity = scene.CreateEntity();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.SortingLayerName = sortingLayerName;
        spriteRendererComponent.OrderInLayer = layerIndex * 10; // Multiply by 10 to leave space for other entities in the same layer
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Animation", _assetStore.GetAsset<SpriteAnimation>(assetId));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlayAnimation("Animation");

        transform2DComponent.Rotation = orientation.GetRotation();
        transform2DComponent.Scale = orientation.GetScale() * 1.01;

        spriteRendererComponent.IsStatic = true;

        return entity;
    }

    public Entity CreateWaterDeep(Scene scene, int tx, int ty, AssetId assetId)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<WaterDeepComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        entity.CreateComponent<TileColliderComponent>();

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Scale = new Vector2(1.01, 1.01);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = 1;

        spriteRendererComponent.IsStatic = true;

        return entity;
    }

    public Entity CreateSpikes(Scene scene, int tx, int ty, AssetId assetId, Orientation orientation)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<SpikesComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        var collisionEntity = entity.CreateChildEntity();
        var collisionTransform2DComponent = collisionEntity.CreateComponent<Transform2DComponent>();
        collisionTransform2DComponent.Translation = new Vector2(0, -GlobalSettings.TileSize.Height / 4d);
        var rectangleColliderComponent = collisionEntity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(GlobalSettings.TileSize.Width - 2, GlobalSettings.TileSize.Height / 2d - 2);

        transform2DComponent.Rotation = orientation.GetRotation();

        if (orientation.Flip is not Flip.None)
        {
            throw new InvalidOperationException("Flipping is not supported for spikes.");
        }

        return entity;
    }

    public Entity CreateDropPlatform(Scene scene, int tx, int ty, AssetId assetId, bool allowLift)
    {
        var entity = scene.CreateEntity();
        var dropPlatformComponent = entity.CreateComponent<DropPlatformComponent>();
        dropPlatformComponent.AllowLift = allowLift;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty) + new Vector2(0, GlobalSettings.TileSize.Height / 4);
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(GlobalSettings.TileSize.Width, GlobalSettings.TileSize.Height / 2);
        entity.CreateComponent<KinematicRigidBody2DComponent>();

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0, -GlobalSettings.TileSize.Height / 4 + 0.5);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = -1;

        return entity;
    }

    public Entity CreateMovingPlatform(Scene scene, Vector2 position, Vector2 startPosition, Vector2 endPosition, int platformWidth)
    {
        var entity = scene.CreateEntity();
        var movingPlatformComponent = entity.CreateComponent<MovingPlatformComponent>();
        movingPlatformComponent.StartPosition = startPosition;
        movingPlatformComponent.EndPosition = endPosition;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(GlobalSettings.TileSize.Width * platformWidth, GlobalSettings.TileSize.Height / 2);
        entity.CreateComponent<KinematicRigidBody2DComponent>();

        for (var i = 0; i < platformWidth; i++)
        {
            var spriteEntity = entity.CreateChildEntity();
            var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
            spriteTransform2DComponent.Translation = new Vector2
            (
                i * GlobalSettings.TileSize.Width - (platformWidth - 1) * 0.5 * GlobalSettings.TileSize.Width,
                -GlobalSettings.TileSize.Height / 4 + 0.5
            );
            var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
            spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("e3801ac8-1361-425b-9ca4-48f4fd4b3a4f"));
            spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
            spriteRendererComponent.OrderInLayer = -1;
        }

        return entity;
    }

    public Entity CreateVanishPlatform(Scene scene, int tx, int ty, AssetId assetId)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<VanishPlatformComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        entity.CreateComponent<TileColliderComponent>();
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = -1;

        return entity;
    }

    public Entity CreateJumpPad(Scene scene, int tx, int ty)
    {
        var entity = scene.CreateEntity();
        var jumpPadComponent = entity.CreateComponent<JumpPadComponent>();
        jumpPadComponent.HighSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("afa34cd1-0643-4551-9a0d-76558521b9e7"));
        jumpPadComponent.LowSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("120bb5b7-2f24-4f72-902c-b516ac2334d7"));
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty) + new Vector2(0, -2);
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(GlobalSettings.TileSize.Width, 14);

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0, 2);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreateLadder(Scene scene, int tx, int ty, AssetId assetId, Orientation orientation)
    {
        var entity = scene.CreateEntity();
        var ladderComponent = entity.CreateComponent<LadderComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        ladderComponent.HitBox = new AxisAlignedRectangle(transform2DComponent.Translation, new Vector2(9, 9));

        if (orientation.Direction is not Direction.Up)
        {
            throw new InvalidOperationException("Rotation is not supported for ladders.");
        }

        transform2DComponent.Scale = orientation.GetScale() * 1.01;

        return entity;
    }

    public Entity CreateDestructibleWall(Scene scene, Vector2 position, int buttonId)
    {
        var entity = scene.CreateEntity();
        var destructibleWallComponent = entity.CreateComponent<DestructibleWallComponent>();
        destructibleWallComponent.ButtonId = buttonId;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ba1d62b-7ffa-4732-a2c8-180f044281e4"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        entity.CreateComponent<TileColliderComponent>();
        return entity;
    }

    public Entity CreateButton(Scene scene, Vector2 position, int objectId)
    {
        var entity = scene.CreateEntity();
        var buttonComponent = entity.CreateComponent<ButtonComponent>();
        buttonComponent.ObjectId = objectId;
        buttonComponent.PressedSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("22061613-dde7-4909-88f9-a0897673b9cd"));
        buttonComponent.ReleasedSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("7fa96723-2c98-4597-991d-1bbaf2fa43e5"));
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(15, 5);

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0, 6);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreateWallParticleBig(Scene scene, Vector2 position)
    {
        return CreateWallParticle(scene, position, AssetId.Parse("eb3b76a8-8e41-4229-9c4d-1e99849ca44e"));
    }

    public Entity CreateWallParticleSmall(Scene scene, Vector2 position)
    {
        return CreateWallParticle(scene, position, AssetId.Parse("62fb2ae4-b5df-42b3-928c-149bfc85cfc5"));
    }

    private Entity CreateWallParticle(Scene scene, Vector2 position, AssetId assetId)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<WallParticleComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = 1;
        return entity;
    }

    public Entity CreateKey(Scene scene, Vector2 position, Vector2 velocity)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<KeyComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(15, 13);
        rectangleColliderComponent.CollisionMask = CollisionBitmask.All.WithoutBit(GlobalSettings.CollisionLayers.Player);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.LinearVelocity = velocity;
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("d9168910-07b8-4522-87f3-149d04cd509c"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreateKeyGate(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<KeyGateComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(18, 54);
        entity.CreateComponent<KinematicRigidBody2DComponent>();

        var keyHoleSegment = entity.CreateChildEntity();
        var keyHoleSegmentTransform = keyHoleSegment.CreateComponent<Transform2DComponent>();
        keyHoleSegmentTransform.Translation = new Vector2(0, -18);
        keyHoleSegmentTransform.Scale = new Vector2(1, 1.02);
        var keyHoleSegmentRenderer = keyHoleSegment.CreateComponent<SpriteRendererComponent>();
        keyHoleSegmentRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("b1535e09-96d5-4f20-9934-0204cb7a9abc"));
        keyHoleSegmentRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        var middleSegment = entity.CreateChildEntity();
        middleSegment.CreateComponent<Transform2DComponent>();
        var middleSegmentRenderer = middleSegment.CreateComponent<SpriteRendererComponent>();
        middleSegmentRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("43f8c762-6983-4613-85e8-e30c240e7e9a"));
        middleSegmentRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        var topSegment = entity.CreateChildEntity();
        var topSegmentTransform = topSegment.CreateComponent<Transform2DComponent>();
        topSegmentTransform.Translation = new Vector2(0, 18);
        topSegmentTransform.Scale = new Vector2(1, 1.02);
        var topSegmentRenderer = topSegment.CreateComponent<SpriteRendererComponent>();
        topSegmentRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("43f8c762-6983-4613-85e8-e30c240e7e9a"));
        topSegmentRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreateDoor(Scene scene, Vector2 position, AssetId assetId, int objectId, int exitObjectId, bool updateCameraPosition)
    {
        var entity = scene.CreateEntity();
        var doorComponent = entity.CreateComponent<DoorComponent>();
        doorComponent.ObjectId = objectId;
        doorComponent.ExitObjectId = exitObjectId;
        doorComponent.UpdateCameraPosition = updateCameraPosition;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        var childEntity = entity.CreateChildEntity();
        var childTransform2DComponent = childEntity.CreateComponent<Transform2DComponent>();
        childTransform2DComponent.Translation = new Vector2(0, GlobalSettings.TileSize.Height);
        childTransform2DComponent.Scale = new Vector2(1, 1.02);
        var childSpriteRendererComponent = childEntity.CreateComponent<SpriteRendererComponent>();
        childSpriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("d71a0d14-7955-4e95-8a68-efe124ee8cbc"));
        childSpriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreateCoin(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<CoinComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Spin", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("0ea11568-b514-468d-8ada-2b7bd9bad1fb")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 2;
        spriteAnimationComponent.PlayAnimation("Spin");
        return entity;
    }

    public Entity CreateDiamond(Scene scene, Vector2 position, string id)
    {
        var entity = scene.CreateEntity();
        var diamondComponent = entity.CreateComponent<DiamondComponent>();
        diamondComponent.Id = id;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("fd94100c-a1fd-4c5b-bc5c-a7337ca94f02"));
        return entity;
    }

    public Entity CreateBlueEnemy(Scene scene, Vector2 position, MovementDirection initialMovementDirection, bool requireActivation, int activationGroup)
    {
        var entity = scene.CreateEntity();
        var walkingEnemyComponent = entity.CreateComponent<WalkingEnemyComponent>();
        walkingEnemyComponent.InitialMovementDirection = initialMovementDirection;
        walkingEnemyComponent.RequireActivation = requireActivation;
        walkingEnemyComponent.ActivationGroup = activationGroup;
        walkingEnemyComponent.Type = WalkingEnemyComponent.WalkingEnemyType.Blue;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(15, 13);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();

        // Walking enemy component will enable collision response once spawned.
        // It is a workaround to avoid bug/limitation in physics engine that makes colliding entities to get impulse after respawn.
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = WalkingEnemyComponent.SpriteOffset;
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("be3e253b-a4b2-4662-8624-bf1a5b73ea74")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");

        return entity;
    }

    public Entity CreateGreenEnemy(Scene scene, Vector2 position, MovementDirection initialMovementDirection, bool requireActivation, int activationGroup,
        double minX, double maxX)
    {
        var entity = scene.CreateEntity();
        var walkingEnemyComponent = entity.CreateComponent<WalkingEnemyComponent>();
        walkingEnemyComponent.InitialMovementDirection = initialMovementDirection;
        walkingEnemyComponent.RequireActivation = requireActivation;
        walkingEnemyComponent.ActivationGroup = activationGroup;
        walkingEnemyComponent.Type = WalkingEnemyComponent.WalkingEnemyType.Green;
        walkingEnemyComponent.MinX = minX;
        walkingEnemyComponent.MaxX = maxX;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(15, 13);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();

        // Walking enemy component will enable collision response once spawned.
        // It is a workaround to avoid bug/limitation in physics engine that makes colliding entities to get impulse after respawn.
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = WalkingEnemyComponent.SpriteOffset;
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("0c56aef6-8858-4710-a4bb-687143593673")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");

        return entity;
    }

    public Entity CreateWalkingEnemyDeathAnimation(Scene scene, Vector2 position, Vector2 scale, WalkingEnemyComponent.WalkingEnemyType type)
    {
        var assetId = type switch
        {
            WalkingEnemyComponent.WalkingEnemyType.Blue => AssetId.Parse("31fbfb4d-988a-4382-85f9-f41c63bd4f27"),
            WalkingEnemyComponent.WalkingEnemyType.Green => AssetId.Parse("7fe4fd22-c9b2-4fe8-86c2-6949df3eb5f8"),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        var entity = scene.CreateEntity();
        entity.CreateComponent<SquashDeathAnimationComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.Scale = scale;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(assetId);
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreateRedEnemy(Scene scene, Vector2 position, MovementDirection initialMovementDirection, bool requireActivation, int activationGroup)
    {
        var entity = scene.CreateEntity();
        var spikeEnemyComponent = entity.CreateComponent<WalkingSpikeEnemyComponent>();
        spikeEnemyComponent.InitialMovementDirection = initialMovementDirection;
        spikeEnemyComponent.RequireActivation = requireActivation;
        spikeEnemyComponent.ActivationGroup = activationGroup;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(14, 15);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0.5, 4);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("724f4eb7-fbbd-4ebf-894f-8b354e16b69e")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");

        return entity;
    }

    public Entity CreateYellowWalkingEnemy(Scene scene, Vector2 position, MovementDirection initialMovementDirection, bool requireActivation,
        int activationGroup, double minX, double maxX)
    {
        var entity = scene.CreateEntity();
        var spikeEnemyComponent = entity.CreateComponent<WalkingSpikeEnemyComponent>();
        spikeEnemyComponent.InitialMovementDirection = initialMovementDirection;
        spikeEnemyComponent.RequireActivation = requireActivation;
        spikeEnemyComponent.ActivationGroup = activationGroup;
        spikeEnemyComponent.MinX = minX;
        spikeEnemyComponent.MaxX = maxX;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(14, 15);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = new Vector2(0.5, 4);
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Walk", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("f2cbe445-e292-4169-ab8d-2aa9384d42e0")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation("Walk");

        return entity;
    }

    public Entity CreateYellowEnemy(Scene scene, int tx, int ty)
    {
        var entity = scene.CreateEntity();
        var yellowEnemyComponent = entity.CreateComponent<YellowEnemyComponent>();
        yellowEnemyComponent.NeutralSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("410b9b9c-0d87-4118-b711-75a51ada575e"));
        yellowEnemyComponent.AngrySprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("18a00a7d-c552-47a2-9b96-02e44b723a87"));
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(18, 18);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreateFishEnemy(Scene scene, Vector2 position, int jumpOffset)
    {
        var entity = scene.CreateEntity();
        var fishEnemyComponent = entity.CreateComponent<FishEnemyComponent>();
        fishEnemyComponent.JumpOffset = jumpOffset;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(11, 15);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Idle", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("aab93162-61f9-4dac-80cc-780775b08dd6")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 2;
        spriteAnimationComponent.PlayAnimation("Idle");

        return entity;
    }

    public Entity CreateBatEnemy(Scene scene, Vector2 position, Vector2 startPosition, Vector2 endPosition)
    {
        var entity = scene.CreateEntity();
        var batEnemyComponent = entity.CreateComponent<BatEnemyComponent>();
        batEnemyComponent.StartPosition = startPosition;
        batEnemyComponent.EndPosition = endPosition;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(13, 13);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Fly", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("3a27bb5c-62a2-4f96-be5b-fbb176593312")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 2;
        spriteAnimationComponent.PlayAnimation("Fly");

        return entity;
    }

    public Entity CreateBat2Enemy(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<Bat2EnemyComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(13, 13);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Fly", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("b699683a-bf38-4c3a-822c-0c3275476417")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 2;
        spriteAnimationComponent.PlayAnimation("Fly");

        return entity;
    }

    public Entity CreateSmokePuffAnimation(Scene scene, Vector2 position) =>
        CreateOneTimeAnimation(scene, position, true, AssetId.Parse("dc2cfaed-d0a0-4c4f-a768-eca074289370"));

    public Entity CreateGhostAnimation(Scene scene, Vector2 position) =>
        CreateOneTimeAnimation(scene, position, false, AssetId.Parse("845b05f9-59b1-420c-9ccf-050c7fb03a67"));

    private Entity CreateOneTimeAnimation(Scene scene, Vector2 position, bool autoRemove, AssetId animationId)
    {
        var entity = scene.CreateEntity();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Animation", _assetStore.GetAsset<SpriteAnimation>(animationId));
        spriteAnimationComponent.PlayInLoop = !autoRemove;

        if (autoRemove)
        {
            spriteAnimationComponent.AnimationCompleted += (s, e) => entity.RemoveAfterFullFrame();
        }

        spriteAnimationComponent.PlayAnimation("Animation");
        return entity;
    }

    public Entity CreateBatBossTrigger(Scene scene, Vector2 center, SizeD size, double timerStartValue)
    {
        var entity = scene.CreateEntity();
        var batBossTriggerComponent = entity.CreateComponent<BatBossTriggerComponent>();
        batBossTriggerComponent.TriggerArea = AABB2D.FromCenterAndSize(center, size);
        batBossTriggerComponent.TimerStartValue = timerStartValue;
        return entity;
    }

    public Entity CreateBatBossSpawner
    (
        Scene scene, Vector2 spawnPosition,
        Vector2 targetPoint, double spawnAfterSeconds, double velocity,
        DropType drop, double dropAfterSeconds
    )
    {
        var entity = scene.CreateEntity();
        var batBossSpawnerComponent = entity.CreateComponent<BatBossSpawnerComponent>();
        batBossSpawnerComponent.SpawnPosition = spawnPosition;
        batBossSpawnerComponent.TargetPoint = targetPoint;
        batBossSpawnerComponent.SpawnAfterSeconds = spawnAfterSeconds;
        batBossSpawnerComponent.Velocity = velocity;
        batBossSpawnerComponent.Drop = drop;
        batBossSpawnerComponent.DropAfterSeconds = dropAfterSeconds;

        return entity;
    }

    public Entity CreateBatBoss
    (
        Scene scene, Vector2 spawnPosition, Vector2 targetPoint, double velocity,
        DropType drop, double dropAfterSeconds
    )
    {
        var entity = scene.CreateEntity();
        var batBossComponent = entity.CreateComponent<BatBossComponent>();
        batBossComponent.TargetPoint = targetPoint;
        batBossComponent.Velocity = velocity;
        batBossComponent.Drop = drop;
        batBossComponent.DropAfterSeconds = dropAfterSeconds;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = spawnPosition;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(13, 13);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        var spriteAnimationComponent = entity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation("Fly", _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("3a27bb5c-62a2-4f96-be5b-fbb176593312")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 2;
        spriteAnimationComponent.PlayAnimation("Fly");

        var dropPreview = entity.CreateChildEntity();
        var dropPreviewTransform2DComponent = dropPreview.CreateComponent<Transform2DComponent>();
        dropPreviewTransform2DComponent.Translation = new Vector2(0, -9);
        dropPreviewTransform2DComponent.IsInterpolated = true;
        var dropPreviewSpriteRendererComponent = dropPreview.CreateComponent<SpriteRendererComponent>();
        dropPreviewSpriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        dropPreviewSpriteRendererComponent.OrderInLayer = 1;

        if (drop is DropType.BlueEnemy)
        {
            dropPreviewSpriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("31fbfb4d-988a-4382-85f9-f41c63bd4f27"));
        }

        if (drop is DropType.Key)
        {
            dropPreviewSpriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("d9168910-07b8-4522-87f3-149d04cd509c"));
        }

        return entity;
    }

    public Entity CreateBlueBoss(Scene scene, int tx, int ty)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<BlueBossComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = Geometry.GetWorldCoordinates(tx, ty);
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = BlueBossComponent.ColliderDimensions1;
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = BlueBossComponent.SpriteOffset1;
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = 1;
        var spriteAnimationComponent = spriteEntity.CreateComponent<SpriteAnimationComponent>();
        spriteAnimationComponent.AddAnimation(BlueBossComponent.Animations.Walk,
            _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("93ef2825-ca47-4ff3-81e6-ff23be30dbdd")));
        spriteAnimationComponent.AddAnimation(BlueBossComponent.Animations.Shoot,
            _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("c6ace0bd-53db-4614-9743-5a4f117df266")));
        spriteAnimationComponent.PlayInLoop = true;
        spriteAnimationComponent.PlaybackSpeed = 3;
        spriteAnimationComponent.PlayAnimation(BlueBossComponent.Animations.Walk);

        AddSpike("LeftSpike1", new Vector2(-16, 2), Math.PI / 2);
        AddSpike("LeftSpike2", new Vector2(-16, -6), Math.PI / 2);

        AddSpike("RightSpike1", new Vector2(16, 2), -Math.PI / 2);
        AddSpike("RightSpike2", new Vector2(16, -6), -Math.PI / 2);

        AddSpike("TopLeftSpike", new Vector2(-4, 13), 0);
        AddSpike("TopRightSpike", new Vector2(4, 13), 0);

        AddSpike("DiagonalSpike1", new Vector2(-13.5, 10.5), Math.PI / 4);
        AddSpike("DiagonalSpike2", new Vector2(13.5, 10.5), -Math.PI / 4);

        return entity;

        void AddSpike(string name, Vector2 position, double rotation)
        {
            var spikeEntity = spriteEntity.CreateChildEntity();
            spikeEntity.Name = name;
            var spikeTransform2DComponent = spikeEntity.CreateComponent<Transform2DComponent>();
            spikeTransform2DComponent.Translation = position;
            spikeTransform2DComponent.Rotation = rotation;
            spikeTransform2DComponent.Scale = new Vector2(0.5, 0.5);
            var spikeSpriteRendererComponent = spikeEntity.CreateComponent<SpriteRendererComponent>();
            spikeSpriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("56abfaa2-eb0a-45e1-8831-179ea209155c"));
            spikeSpriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        }
    }

    public Entity CreateBlueBossDeathAnimation(Scene scene, Vector2 position, Vector2 scale)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<SquashDeathAnimationComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.Scale = scale;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("eb27541a-95e1-4a46-b49d-24c7c967d329"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreateBlueBossProjectile(Scene scene, Vector2 position, double rotation, Vector2 direction)
    {
        var entity = scene.CreateEntity();
        var blueBossProjectileComponent = entity.CreateComponent<BlueBossProjectileComponent>();
        blueBossProjectileComponent.Direction = direction;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.Rotation = rotation;
        transform2DComponent.Scale = new Vector2(0.5, 0.5);
        transform2DComponent.IsInterpolated = true;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.OrderInLayer = 1;
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("56abfaa2-eb0a-45e1-8831-179ea209155c"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public Entity CreatePumpkinBoss(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        var pumpkinBossComponent = entity.CreateComponent<PumpkinBossComponent>();
        pumpkinBossComponent.Back = _assetStore.GetAsset<Sprite>(AssetId.Parse("47818f05-996b-4551-ac5a-18b34c0e91c7"));
        pumpkinBossComponent.Front = _assetStore.GetAsset<Sprite>(AssetId.Parse("4e858563-a994-486f-a8ef-15f7b3bea9ae"));
        pumpkinBossComponent.Damage = _assetStore.GetAsset<Sprite>(AssetId.Parse("e0fd93b8-3856-444c-b16b-55df3dbd57ef"));
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        var rectangleColliderComponent = entity.CreateComponent<RectangleColliderComponent>();
        rectangleColliderComponent.Dimensions = new Vector2(14, 14);
        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = true;

        var spriteEntity = entity.CreateChildEntity();
        var spriteTransform2DComponent = spriteEntity.CreateComponent<Transform2DComponent>();
        spriteTransform2DComponent.Translation = PumpkinBossComponent.SpriteOffset;
        var spriteRendererComponent = spriteEntity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreatePumpkinBossDeathAnimation(Scene scene, Vector2 position)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<SquashDeathAnimationComponent>();
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("47818f05-996b-4551-ac5a-18b34c0e91c7"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        return entity;
    }

    public readonly struct WormBossProps
    {
        public WormAI WormAI { get; init; }
        public double PlayerChaseSpeed { get; init; }
        public AABB2D PlayerChaseTrigger { get; init; }
        public AABB2D PlayerChaseEndTrigger { get; init; }
        public Vector2 PlayerChaseRaisePoint { get; init; }
        public Vector2 PlayerChaseHidePoint { get; init; }
        public AABB2D FightTrigger { get; init; }
        public WormPathPoint[] FightAttackSequence1 { get; init; }
    }

    public Entity CreateWormBoss(Scene scene, Vector2 position, WormBossProps props)
    {
        var entity = scene.CreateEntity();

        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;

        var wormBossComponent = entity.CreateComponent<WormBossComponent>();

        wormBossComponent.WormBossAI = props.WormAI switch
        {
            WormAI.Nop => new NopWormBossAI(),
            WormAI.Demo => new DemoWormBossAI(),
            WormAI.PlayerChase => new PlayerChaseWormBossAI(
                props.PlayerChaseSpeed,
                props.PlayerChaseTrigger,
                props.PlayerChaseEndTrigger,
                props.PlayerChaseRaisePoint,
                props.PlayerChaseHidePoint
            ),
            WormAI.Fight => new FightWormBossAI(
                props.FightTrigger,
                props.FightAttackSequence1
            ),
            _ => throw new InvalidOperationException($"Unsupported worm AI: {props.WormAI}.")
        };

        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("cbede5f2-ef56-421e-b655-86cff6f9db13"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = 100;

        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;

        var circleColliderComponent = entity.CreateComponent<CircleColliderComponent>();
        circleColliderComponent.Radius = 10;
        circleColliderComponent.CollisionLayer = CollisionBitmask.FromBit(GlobalSettings.CollisionLayers.WormBossHead);
        circleColliderComponent.CollisionMask = CollisionBitmask.All.WithoutBit(GlobalSettings.CollisionLayers.WormBossTail);

        for (var i = 0; i < 10; i++)
        {
            var orderInLayer = spriteRendererComponent.OrderInLayer - 1 - i;
            var rotated = i % 2 == 0;
            var tailSegment = CreateWormBossTailSegment(scene, position, orderInLayer, rotated);

            wormBossComponent.Tail.Add(tailSegment);
        }

        return entity;
    }

    private Entity CreateWormBossTailSegment(Scene scene, Vector2 position, int orderInLayer, bool rotated)
    {
        var entity = scene.CreateEntity();

        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        transform2DComponent.IsInterpolated = true;
        transform2DComponent.Rotation = rotated ? Angle.DegreesToRadians(45) : 0;

        var spriteRendererComponent = entity.CreateComponent<SpriteRendererComponent>();
        spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("e4ebbf01-aaad-46b3-a597-f98887ad5093"));
        spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spriteRendererComponent.OrderInLayer = orderInLayer;

        var kinematicRigidBody2DComponent = entity.CreateComponent<KinematicRigidBody2DComponent>();
        kinematicRigidBody2DComponent.EnableCollisionResponse = false;

        var circleColliderComponent = entity.CreateComponent<CircleColliderComponent>();
        circleColliderComponent.Radius = 10;
        circleColliderComponent.CollisionLayer = CollisionBitmask.FromBit(GlobalSettings.CollisionLayers.WormBossTail);
        circleColliderComponent.CollisionMask = CollisionBitmask.All.WithoutBit(GlobalSettings.CollisionLayers.WormBossTail);

        return entity;
    }

    public Entity CreateRaisingWater(Scene scene, double centerX, double minY, double maxY, double width, double height, double velocity, double delay)
    {
        var halfWidth = width / 2;
        var halfHeight = height / 2;

        var entity = scene.CreateEntity();
        var raisingWaterComponent = entity.CreateComponent<RaisingWaterComponent>();
        raisingWaterComponent.Velocity = velocity;
        raisingWaterComponent.Delay = delay;
        raisingWaterComponent.Dimensions = new Vector2(width, height);
        raisingWaterComponent.MaxY = maxY - halfHeight;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = new Vector2(centerX, minY - halfHeight);
        transform2DComponent.IsInterpolated = true;

        for (var x = -halfWidth; x < halfWidth; x += GlobalSettings.TileSize.Width)
        {
            AddWaterSurface(x + GlobalSettings.TileSize.Width / 2, halfHeight - GlobalSettings.TileSize.Height / 2);
        }

        for (var x = -halfWidth; x < width / 2; x += GlobalSettings.TileSize.Width)
        {
            for (var y = halfHeight - GlobalSettings.TileSize.Height; y > -halfHeight; y -= GlobalSettings.TileSize.Height)
            {
                AddWaterBody(x + GlobalSettings.TileSize.Width / 2, y - GlobalSettings.TileSize.Height / 2);
            }
        }

        return entity;

        void AddWaterSurface(double x, double y)
        {
            var waterSurfaceEntity = entity.CreateChildEntity();
            var waterSurfaceTransform = waterSurfaceEntity.CreateComponent<Transform2DComponent>();
            waterSurfaceTransform.Translation = new Vector2(x, y);
            waterSurfaceTransform.Scale = new Vector2(1.01, 1.01);
            var spriteRendererComponent = waterSurfaceEntity.CreateComponent<SpriteRendererComponent>();
            spriteRendererComponent.OrderInLayer = 1000;
            spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
            var waterSurfaceAnimation = waterSurfaceEntity.CreateComponent<SpriteAnimationComponent>();
            waterSurfaceAnimation.AddAnimation("WaterSurface",
                _assetStore.GetAsset<SpriteAnimation>(AssetId.Parse("22769c0b-b6e0-4595-a2ae-46724a430fab")));
            waterSurfaceAnimation.PlayInLoop = true;
            waterSurfaceAnimation.PlayAnimation("WaterSurface");
        }

        void AddWaterBody(double x, double y)
        {
            var waterBodyEntity = entity.CreateChildEntity();
            var waterBodyTransform = waterBodyEntity.CreateComponent<Transform2DComponent>();
            waterBodyTransform.Translation = new Vector2(x, y);
            waterBodyTransform.Scale = new Vector2(1.01, 1.01);
            var spriteRendererComponent = waterBodyEntity.CreateComponent<SpriteRendererComponent>();
            spriteRendererComponent.OrderInLayer = 1000;
            spriteRendererComponent.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("325dd237-4a19-49d7-ac94-87c13287c4d7"));
            spriteRendererComponent.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        }
    }

    public Entity CreateLevelCompleteTrigger(Scene scene, Vector2 center, SizeD size, LevelCompleteDirection direction)
    {
        var entity = scene.CreateEntity();
        var levelCompleteTriggerComponent = entity.CreateComponent<LevelCompleteTriggerComponent>();
        levelCompleteTriggerComponent.TriggerArea = AABB2D.FromCenterAndSize(center, size);
        levelCompleteTriggerComponent.LevelCompleteDirection = direction;
        return entity;
    }

    public Entity CreateBackground(Scene scene, Background background)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<Transform2DComponent>();
        var backgroundComponent = entity.CreateComponent<BackgroundComponent>();

        switch (background)
        {
            case Background.Default:
            {
                backgroundComponent.UpperLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("f809d672-5096-4833-8b6a-4bee43a075ee"));
                backgroundComponent.UpperRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("99c8f050-2dd0-4b09-b44e-1688b3753237"));
                backgroundComponent.MiddleLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("c5584c00-090b-4156-a240-2a299ea08583"));
                backgroundComponent.MiddleRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("701b213a-1358-4414-ae20-ff9965ea32f0"));
                backgroundComponent.LowerLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("33605045-173a-46ec-becf-2627704e2b19"));
                backgroundComponent.LowerRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("beae4927-27f3-474e-854c-da15f35f34b2"));
                break;
            }
            case Background.Winter:
                backgroundComponent.UpperLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("1d0a7e73-1e90-422a-9703-0e8700a2de5f"));
                backgroundComponent.UpperRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("ad3edb34-152f-4145-ba70-669f805b4dcf"));
                backgroundComponent.MiddleLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("8fb394fb-e496-43f4-a8de-2d40f0c493ab"));
                backgroundComponent.MiddleRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("15a813ab-d61d-477a-b967-3fe1b8ca31bc"));
                backgroundComponent.LowerLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("5fde8aa8-0c97-4f23-8c2b-353e58a32bb0"));
                backgroundComponent.LowerRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("823769f9-e3b3-45e2-a2fd-f2a9d4a24111"));

                CreateSnowAtmospherics(scene);
                break;
            case Background.Desert:
                backgroundComponent.UpperLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("e7578873-4ce9-4587-a30e-11b8b32debec"));
                backgroundComponent.UpperRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("e22e9b3d-5edf-432c-8265-cceccf9da82f"));
                backgroundComponent.MiddleLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("7d2fd7b8-f340-4e33-90ab-8cbdb972fd22"));
                backgroundComponent.MiddleRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("813da2ea-44ff-4bc1-b385-f69d9655f22a"));
                backgroundComponent.LowerLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("ebe80a7b-6623-41d7-84b7-3293f2f9c37b"));
                backgroundComponent.LowerRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("a02506b8-48b3-44c7-976b-62b9118f4192"));
                break;
            case Background.Forest:
                backgroundComponent.UpperLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("1874af1e-f2b6-47de-8b45-655ca0fb1c99"));
                backgroundComponent.UpperRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("c8affdad-d36b-4657-b95d-9a7e16b17488"));
                backgroundComponent.MiddleLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("dcaf0105-3b16-4563-8344-eaa2803c3726"));
                backgroundComponent.MiddleRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("479b01d4-d48b-4bea-a81e-5cd2bed34dc1"));
                backgroundComponent.LowerLeftSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("881d5acc-b063-473d-9b90-24047f3f6dd0"));
                backgroundComponent.LowerRightSprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("7bd94eb9-4c1e-42f4-ae42-5bcd172e3688"));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(background), background, null);
        }

        return entity;
    }

    private Entity CreateSnowAtmospherics(Scene scene)
    {
        var assetId = AssetId.Parse("40f16725-e3de-4df4-bf14-010c0981ce44");
        var snowAnimation = _assetStore.GetAsset<SpriteAnimation>(assetId);

        var entity = scene.CreateEntity();
        entity.CreateComponent<Transform2DComponent>();
        var snowAtmosphericsComponent = entity.CreateComponent<SnowAtmosphericsComponent>();
        snowAtmosphericsComponent.Animation = snowAnimation;

        return entity;
    }

    public Entity CreateCamera(Scene scene)
    {
        var entity = scene.CreateEntity();
        entity.CreateComponent<Transform2DComponent>();
        var cameraComponent = entity.CreateComponent<CameraComponent>();
        cameraComponent.ViewRectangle = GlobalSettings.ViewSize;
        cameraComponent.AspectRatioBehavior = AspectRatioBehavior.Underscan;
        entity.CreateComponent<CameraMovementComponent>();
        entity.CreateComponent<CinematicCameraComponent>();
        return entity;
    }

    public Entity CreateCameraPoint(Scene scene, Vector2 position, bool isStart)
    {
        var entity = scene.CreateEntity();
        var menuCameraPointComponent = entity.CreateComponent<MenuCameraPointComponent>();
        menuCameraPointComponent.IsStart = isStart;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;
        return entity;
    }

    public Entity CreateUI_CoinCounter(Entity parent, double x, double y)
    {
        var entity = parent.CreateChildEntity();
        entity.Name = GlobalSettings.HudElements.CoinCounter;

        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = new Vector2(x, y);

        var numberEntity = entity.CreateChildEntity();
        var numberTransform = numberEntity.CreateComponent<Transform2DComponent>();
        numberTransform.Translation = new Vector2(-10, 0);
        var numberRendererComponent = numberEntity.CreateComponent<NumberRendererComponent>();
        numberRendererComponent.UseDefaultSprites(_assetStore);

        var timesIconEntity = entity.CreateChildEntity();
        var timesIconTransform = timesIconEntity.CreateComponent<Transform2DComponent>();
        timesIconTransform.Translation = new Vector2(20, 0);
        var timesIconSpriteRenderer = timesIconEntity.CreateComponent<SpriteRendererComponent>();
        timesIconSpriteRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("fa82409e-2840-4492-bc9b-4b48e6030430"));
        timesIconSpriteRenderer.SortingLayerName = GlobalSettings.SortingLayers.Hud;
        timesIconSpriteRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        var coinIconEntity = entity.CreateChildEntity();
        var coinIconTransform = coinIconEntity.CreateComponent<Transform2DComponent>();
        coinIconTransform.Translation = new Vector2(40, 0);
        var coinIconSpriteRenderer = coinIconEntity.CreateComponent<SpriteRendererComponent>();
        coinIconSpriteRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("eb06525a-acc2-4593-abc9-506763f077cc"));
        coinIconSpriteRenderer.SortingLayerName = GlobalSettings.SortingLayers.Hud;
        coinIconSpriteRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;

        return entity;
    }

    public Entity CreateInteractiveHint
    (
        Scene scene, Vector2 position, Vector2 size, string text, AABB2D triggerArea,
        Vector2 inputPromptPosition, InputPrompt inputPrompt
    )
    {
        var entity = scene.CreateEntity();
        var interactiveHintComponent = entity.CreateComponent<InteractiveHintComponent>();
        interactiveHintComponent.TriggerArea = triggerArea;
        var transform2DComponent = entity.CreateComponent<Transform2DComponent>();
        transform2DComponent.Translation = position;

        var textEntity = entity.CreateChildEntity();
        textEntity.CreateComponent<Transform2DComponent>();
        var textRendererComponent = textEntity.CreateComponent<TextRendererComponent>();
        textRendererComponent.Text = text;
        textRendererComponent.TextAlignment = TextAlignment.Center;
        textRendererComponent.ParagraphAlignment = ParagraphAlignment.Center;
        textRendererComponent.MaxWidth = size.X;
        textRendererComponent.MaxHeight = size.Y;
        textRendererComponent.Pivot = new Vector2(0, 0);
        textRendererComponent.FontSize = FontSize.FromDips(10);
        textRendererComponent.Color = Color.White;
        textRendererComponent.FontFamilyName = GlobalSettings.Font;
        textRendererComponent.OrderInLayer = -1;

        interactiveHintComponent.TextRenderer = textRendererComponent;

        var bounds = textRendererComponent.BoundingRectangle;

        var inputPromptEntity = scene.CreateEntity();
        interactiveHintComponent.InputPromptEntity = inputPromptEntity;

        switch (inputPrompt)
        {
            case InputPrompt.Movement:
                CreateMovementInputPrompt(inputPromptEntity, inputPromptPosition);
                break;
            case InputPrompt.Jump:
                CreateJumpInputPrompt(inputPromptEntity, inputPromptPosition);
                break;
            case InputPrompt.EnterDoor:
                CreateEnterDoorInputPrompt(inputPromptEntity, inputPromptPosition);
                break;
            case InputPrompt.ClimbLadder:
                CreateClimbLadderInputPrompt(inputPromptEntity, inputPromptPosition);
                break;
            case InputPrompt.None:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(inputPrompt), inputPrompt, null);
        }

        foreach (var e in inputPromptEntity.GetChildrenRecursivelyIncludingRoot())
        {
            if (e.HasComponent<SpriteRendererComponent>())
            {
                var spriteRenderer = e.GetComponent<SpriteRendererComponent>();
                bounds = new AxisAlignedRectangle(new[] { bounds, spriteRenderer.BoundingRectangle });
            }
        }

        var margin = new Vector2(10, 10);
        bounds = new AxisAlignedRectangle(bounds.Center, bounds.Dimensions + margin);

        var backgroundEntity = scene.CreateEntity();
        var backgroundTransform = backgroundEntity.CreateComponent<Transform2DComponent>();
        backgroundTransform.Translation = bounds.Center;
        var rectangleRendererComponent = backgroundEntity.CreateComponent<RectangleRendererComponent>();
        rectangleRendererComponent.Color = Color.FromArgb(128, 128, 128, 128);
        rectangleRendererComponent.FillInterior = true;
        rectangleRendererComponent.Dimensions = bounds.Dimensions;
        rectangleRendererComponent.OrderInLayer = -2;

        interactiveHintComponent.BackgroundRenderer = rectangleRendererComponent;

        return entity;
    }

    private Entity CreateMovementInputPrompt(Entity parent, Vector2 position)
    {
        var entity = parent.CreateChildEntity();

        var transform = entity.CreateComponent<Transform2DComponent>();
        transform.Translation = position;

        var lstickEntity = entity.CreateChildEntity();
        var lstickTransform = lstickEntity.CreateComponent<Transform2DComponent>();
        lstickTransform.Translation = new Vector2(-35, 0);
        var lstickRenderer = lstickEntity.CreateComponent<SpriteRendererComponent>();
        lstickRenderer.OrderInLayer = -1;
        lstickRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        lstickRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("6cfc25af-4070-46c1-81bc-f22d147c1f4f"));

        var separator1Entity = entity.CreateChildEntity();
        var separator1Transform = separator1Entity.CreateComponent<Transform2DComponent>();
        separator1Transform.Translation = new Vector2(-20, 0);
        separator1Transform.Rotation = Angle.DegreesToRadians(90);
        var separator1Renderer = separator1Entity.CreateComponent<SpriteRendererComponent>();
        separator1Renderer.OrderInLayer = -1;
        separator1Renderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separator1Renderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var dpadEntity = entity.CreateChildEntity();
        var dpadTransform = dpadEntity.CreateComponent<Transform2DComponent>();
        dpadTransform.Translation = new Vector2(-5, 0);
        var dpadRenderer = dpadEntity.CreateComponent<SpriteRendererComponent>();
        dpadRenderer.OrderInLayer = -1;
        dpadRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        dpadRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("e14b94b1-bec7-48fd-b82e-a875588757dd"));

        var separator2Entity = entity.CreateChildEntity();
        var separator2Transform = separator2Entity.CreateComponent<Transform2DComponent>();
        separator2Transform.Translation = new Vector2(10, 0);
        separator2Transform.Rotation = Angle.DegreesToRadians(90);
        var separator2Renderer = separator2Entity.CreateComponent<SpriteRendererComponent>();
        separator2Renderer.OrderInLayer = -1;
        separator2Renderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separator2Renderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var leftEntity = entity.CreateChildEntity();
        var leftTransform = leftEntity.CreateComponent<Transform2DComponent>();
        leftTransform.Translation = new Vector2(25, 0);
        var leftRenderer = leftEntity.CreateComponent<SpriteRendererComponent>();
        leftRenderer.OrderInLayer = -1;
        leftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        leftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("69fafb5c-73a1-48db-9b5b-3f1d341d9292"));

        var rightEntity = entity.CreateChildEntity();
        var rightTransform = rightEntity.CreateComponent<Transform2DComponent>();
        rightTransform.Translation = new Vector2(40, 0);
        var rightRenderer = rightEntity.CreateComponent<SpriteRendererComponent>();
        rightRenderer.OrderInLayer = -1;
        rightRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        rightRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("b6e1f89c-8b3a-497f-95ef-2d19095c03c5"));

        return entity;
    }

    private Entity CreateJumpInputPrompt(Entity parent, Vector2 position)
    {
        var entity = parent.CreateChildEntity();

        var transform = entity.CreateComponent<Transform2DComponent>();
        transform.Translation = position;

        var faceBottomEntity = entity.CreateChildEntity();
        var faceBottomTransform = faceBottomEntity.CreateComponent<Transform2DComponent>();
        faceBottomTransform.Translation = new Vector2(-30, 0);
        var faceBottomRenderer = faceBottomEntity.CreateComponent<SpriteRendererComponent>();
        faceBottomRenderer.OrderInLayer = -1;
        faceBottomRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        faceBottomRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("92129b41-b67a-469a-ade0-89716a6c0ff8"));

        var separatorEntity = entity.CreateChildEntity();
        var separatorTransform = separatorEntity.CreateComponent<Transform2DComponent>();
        separatorTransform.Translation = new Vector2(-15, 0);
        separatorTransform.Rotation = Angle.DegreesToRadians(90);
        var separatorRenderer = separatorEntity.CreateComponent<SpriteRendererComponent>();
        separatorRenderer.OrderInLayer = -1;
        separatorRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separatorRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var spaceLeftEntity = entity.CreateChildEntity();
        var spaceLeftTransform = spaceLeftEntity.CreateComponent<Transform2DComponent>();
        spaceLeftTransform.Translation = new Vector2(0, 0);
        var spaceLeftRenderer = spaceLeftEntity.CreateComponent<SpriteRendererComponent>();
        spaceLeftRenderer.OrderInLayer = -1;
        spaceLeftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spaceLeftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("33710b98-835e-4c57-8d63-327864044d58"));

        var spaceMiddleEntity = entity.CreateChildEntity();
        var spaceMiddleTransform = spaceMiddleEntity.CreateComponent<Transform2DComponent>();
        spaceMiddleTransform.Translation = new Vector2(16, 0);
        var spaceMiddleRenderer = spaceMiddleEntity.CreateComponent<SpriteRendererComponent>();
        spaceMiddleRenderer.OrderInLayer = -1;
        spaceMiddleRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spaceMiddleRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("6954a0e6-8e41-4417-a906-f0d8d5a84c72"));

        var spaceRightEntity = entity.CreateChildEntity();
        var spaceRightTransform = spaceRightEntity.CreateComponent<Transform2DComponent>();
        spaceRightTransform.Translation = new Vector2(32, 0);
        var spaceRightRenderer = spaceRightEntity.CreateComponent<SpriteRendererComponent>();
        spaceRightRenderer.OrderInLayer = -1;
        spaceRightRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        spaceRightRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9f1e86c4-93b6-41a4-becc-c58b8254a78d"));

        return entity;
    }

    private Entity CreateEnterDoorInputPrompt(Entity parent, Vector2 position)
    {
        var entity = parent.CreateChildEntity();

        var transform = entity.CreateComponent<Transform2DComponent>();
        transform.Translation = position;

        var faceLeftEntity = entity.CreateChildEntity();
        var faceLeftTransform = faceLeftEntity.CreateComponent<Transform2DComponent>();
        faceLeftTransform.Translation = new Vector2(-25, 0);
        var faceLeftRenderer = faceLeftEntity.CreateComponent<SpriteRendererComponent>();
        faceLeftRenderer.OrderInLayer = -1;
        faceLeftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        faceLeftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("f0c111f6-8491-4f6f-91d1-ae5fc4392b0e"));

        var separatorEntity = entity.CreateChildEntity();
        var separatorTransform = separatorEntity.CreateComponent<Transform2DComponent>();
        separatorTransform.Translation = new Vector2(-10, 0);
        separatorTransform.Rotation = Angle.DegreesToRadians(90);
        var separatorRenderer = separatorEntity.CreateComponent<SpriteRendererComponent>();
        separatorRenderer.OrderInLayer = -1;
        separatorRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separatorRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var enterEntity = entity.CreateChildEntity();
        var enterTransform = enterEntity.CreateComponent<Transform2DComponent>();
        enterTransform.Translation = new Vector2(13, 0);

        var enterTopLeftEntity = enterEntity.CreateChildEntity();
        var enterTopLeftTransform = enterTopLeftEntity.CreateComponent<Transform2DComponent>();
        enterTopLeftTransform.Translation = new Vector2(-8, 8);
        var enterTopLeftRenderer = enterTopLeftEntity.CreateComponent<SpriteRendererComponent>();
        enterTopLeftRenderer.OrderInLayer = -1;
        enterTopLeftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        enterTopLeftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("6a7de3ff-e604-45fc-857a-3b6b17b16e4f"));

        var enterTopRightEntity = enterEntity.CreateChildEntity();
        var enterTopRightTransform = enterTopRightEntity.CreateComponent<Transform2DComponent>();
        enterTopRightTransform.Translation = new Vector2(8, 8);
        var enterTopRightRenderer = enterTopRightEntity.CreateComponent<SpriteRendererComponent>();
        enterTopRightRenderer.OrderInLayer = -1;
        enterTopRightRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        enterTopRightRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("713c8617-832f-4ed4-ad56-12c3d0662cbf"));

        var enterBottomLeftEntity = enterEntity.CreateChildEntity();
        var enterBottomLeftTransform = enterBottomLeftEntity.CreateComponent<Transform2DComponent>();
        enterBottomLeftTransform.Translation = new Vector2(-8, -8);
        var enterBottomLeftRenderer = enterBottomLeftEntity.CreateComponent<SpriteRendererComponent>();
        enterBottomLeftRenderer.OrderInLayer = -1;
        enterBottomLeftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        enterBottomLeftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("a47d2619-9305-48f7-9365-e23c8b58384a"));

        var enterBottomRightEntity = enterEntity.CreateChildEntity();
        var enterBottomRightTransform = enterBottomRightEntity.CreateComponent<Transform2DComponent>();
        enterBottomRightTransform.Translation = new Vector2(8, -8);
        var enterBottomRightRenderer = enterBottomRightEntity.CreateComponent<SpriteRendererComponent>();
        enterBottomRightRenderer.OrderInLayer = -1;
        enterBottomRightRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        enterBottomRightRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("43f976f5-fc40-4b92-ad4f-9523d2b25745"));


        return entity;
    }

    private Entity CreateClimbLadderInputPrompt(Entity parent, Vector2 position)
    {
        var entity = parent.CreateChildEntity();

        var transform = entity.CreateComponent<Transform2DComponent>();
        transform.Translation = position;

        var lstickEntity = entity.CreateChildEntity();
        var lstickTransform = lstickEntity.CreateComponent<Transform2DComponent>();
        lstickTransform.Translation = new Vector2(-40, 0);
        var lstickRenderer = lstickEntity.CreateComponent<SpriteRendererComponent>();
        lstickRenderer.OrderInLayer = -1;
        lstickRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        lstickRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9f177f1e-36c1-4c5f-af1e-bfd974c5238d"));

        var separator1Entity = entity.CreateChildEntity();
        var separator1Transform = separator1Entity.CreateComponent<Transform2DComponent>();
        separator1Transform.Translation = new Vector2(-25, 0);
        separator1Transform.Rotation = Angle.DegreesToRadians(90);
        var separator1Renderer = separator1Entity.CreateComponent<SpriteRendererComponent>();
        separator1Renderer.OrderInLayer = -1;
        separator1Renderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separator1Renderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var dpadEntity = entity.CreateChildEntity();
        var dpadTransform = dpadEntity.CreateComponent<Transform2DComponent>();
        dpadTransform.Translation = new Vector2(-10, 0);
        var dpadRenderer = dpadEntity.CreateComponent<SpriteRendererComponent>();
        dpadRenderer.OrderInLayer = -1;
        dpadRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        dpadRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("0f6f8d9f-cf4d-45dd-beb1-9cadfdb4cdb9"));

        var separator2Entity = entity.CreateChildEntity();
        var separator2Transform = separator2Entity.CreateComponent<Transform2DComponent>();
        separator2Transform.Translation = new Vector2(5, 0);
        separator2Transform.Rotation = Angle.DegreesToRadians(90);
        var separator2Renderer = separator2Entity.CreateComponent<SpriteRendererComponent>();
        separator2Renderer.OrderInLayer = -1;
        separator2Renderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        separator2Renderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("9ea98734-2382-46e4-83db-dbfdb74a6dc7"));

        var arrowsEntity = entity.CreateChildEntity();
        var arrowsTransform = arrowsEntity.CreateComponent<Transform2DComponent>();
        arrowsTransform.Translation = new Vector2(35, -8);

        var leftEntity = arrowsEntity.CreateChildEntity();
        var leftTransform = leftEntity.CreateComponent<Transform2DComponent>();
        leftTransform.Translation = new Vector2(-15, 0);
        var leftRenderer = leftEntity.CreateComponent<SpriteRendererComponent>();
        leftRenderer.OrderInLayer = -1;
        leftRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        leftRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("69fafb5c-73a1-48db-9b5b-3f1d341d9292"));

        var downEntity = arrowsEntity.CreateChildEntity();
        var downTransform = downEntity.CreateComponent<Transform2DComponent>();
        downTransform.Translation = new Vector2(0, 0);
        var downRenderer = downEntity.CreateComponent<SpriteRendererComponent>();
        downRenderer.OrderInLayer = -1;
        downRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        downRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("413b456c-b62c-4c18-a7cf-fffcadc4795d"));

        var rightEntity = arrowsEntity.CreateChildEntity();
        var rightTransform = rightEntity.CreateComponent<Transform2DComponent>();
        rightTransform.Translation = new Vector2(15, 0);
        var rightRenderer = rightEntity.CreateComponent<SpriteRendererComponent>();
        rightRenderer.OrderInLayer = -1;
        rightRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        rightRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("b6e1f89c-8b3a-497f-95ef-2d19095c03c5"));

        var upEntity = arrowsEntity.CreateChildEntity();
        var upTransform = upEntity.CreateComponent<Transform2DComponent>();
        upTransform.Translation = new Vector2(0, 15);
        var upRenderer = upEntity.CreateComponent<SpriteRendererComponent>();
        upRenderer.OrderInLayer = -1;
        upRenderer.BitmapInterpolationMode = BitmapInterpolationMode.NearestNeighbor;
        upRenderer.Sprite = _assetStore.GetAsset<Sprite>(AssetId.Parse("57c66d84-7b2a-44cb-be34-4c8104ab738a"));

        return entity;
    }
}
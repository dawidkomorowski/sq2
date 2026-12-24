using System;
using System.Collections.Generic;
using System.Linq;
using Geisha.Engine.Core.Assets;
using Geisha.Engine.Core.Math;
using Geisha.Engine.Core.SceneModel;
using Geisha.Engine.Rendering;
using Geisha.Extensions.Tiled;
using NLog;
using SQ2.GamePlay.Boss.Bat;
using SQ2.GamePlay.Boss.Worm;
using SQ2.GamePlay.Common;
using SQ2.GamePlay.Hints;
using SQ2.GamePlay.Player;
using SQ2.RescueSequence;

namespace SQ2.Core;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class MapLoader
{
    private static readonly ILogger Logger = LogManager.GetCurrentClassLogger();
    private readonly EntityFactory _entityFactory;

    public MapLoader(EntityFactory entityFactory)
    {
        _entityFactory = entityFactory;
    }

    public void LoadMap(Scene scene, string mapFilePath)
    {
        Logger.Info("Loading map from file: {mapFilePath}", mapFilePath);

        var tileMap = TileMap.LoadFromFile(mapFilePath);

        var count = tileMap.TileLayers.Count(tl => tl.Name == "GamePlayTiles");
        if (count != 1)
        {
            throw new InvalidOperationException($"Tile map must contain exactly one 'GamePlayTiles' tile layer, but found {count}.");
        }

        var tileLayerIndex = 0;
        var gameplayTilesLayerIndex = int.MaxValue;
        foreach (var tileLayer in tileMap.TileLayers)
        {
            if (tileLayer.Name == "GamePlayTiles")
            {
                gameplayTilesLayerIndex = tileLayerIndex;
                LoadGamePlayTileLayer(scene, tileLayer);
            }
            else
            {
                var sortingLayerName = tileLayerIndex > gameplayTilesLayerIndex
                    ? GlobalSettings.SortingLayers.DecorForeground
                    : GlobalSettings.SortingLayers.DecorBackground;

                LoadDecorTileLayer(scene, tileLayer, sortingLayerName, tileLayerIndex);
            }

            tileLayerIndex++;
        }

        foreach (var objectLayer in tileMap.ObjectLayers)
        {
            LoadObjectLayer(scene, objectLayer, tileMap);
        }

        var playerSpawnPointCount = scene.AllEntities.Count(e => e.HasComponent<PlayerSpawnPointComponent>());
        switch (playerSpawnPointCount)
        {
            case 0:
                throw new InvalidOperationException("Map must contain exactly one PlayerSpawnPoint object, but none found.");
            case 1:
                break;
            default:
                throw new InvalidOperationException($"Map must contain exactly one PlayerSpawnPoint object, but found {playerSpawnPointCount}.");
        }

        var background = Background.Default;
        if (tileMap.Properties.TryGetProperty("Background", out var property))
        {
            background = Enum.Parse<Background>(property.Value);
        }

        _entityFactory.CreateBackground(scene, background);

        Logger.Info("Map loading completed.");
    }

    private void LoadDecorTileLayer(Scene scene, TileLayer tileLayer, string sortingLayerName, int layerIndex)
    {
        for (var w = 0; w < tileLayer.Width; w++)
        {
            for (var h = 0; h < tileLayer.Height; h++)
            {
                var tile = tileLayer.Tiles[w][h];
                if (tile == null)
                {
                    continue;
                }

                var tx = w;
                var ty = -h;

                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);

                switch (tile.Type)
                {
                    case "WorldTile":
                    {
                        var assetId = AssetId.Parse(tile.Properties["AssetId"].StringValue);
                        var tileType = tile.Properties["TileType"].StringValue;
                        switch (tileType)
                        {
                            case "Geometry":
                            case "WaterDeep":
                            case "Ladder":
                            case "Decor":
                                _entityFactory.CreateStaticDecor(scene, tx, ty, assetId, orientation, sortingLayerName, layerIndex);
                                break;
                            case "AnimatedDecor":
                                _entityFactory.CreateAnimatedDecor(scene, tx, ty, assetId, orientation, sortingLayerName, layerIndex);
                                break;
                            default:
                                Logger.Error("Unknown WorldTile: {TileType} at position ({w}, {h}) in tile layer {tileLayer.Name}", tileType, w, h,
                                    tileLayer.Name);
                                break;
                        }

                        break;
                    }
                    default:
                        Logger.Error("Unknown tile type: {tile.Type} at position ({w}, {h}) in tile layer {tileLayer.Name}", tile.Type, w, h, tileLayer.Name);
                        break;
                }
            }
        }
    }

    private void LoadGamePlayTileLayer(Scene scene, TileLayer tileLayer)
    {
        for (var w = 0; w < tileLayer.Width; w++)
        {
            for (var h = 0; h < tileLayer.Height; h++)
            {
                var tile = tileLayer.Tiles[w][h];
                if (tile == null)
                {
                    continue;
                }

                var tx = w;
                var ty = -h;

                switch (tile.Type)
                {
                    case "WorldTile":
                    {
                        var assetId = AssetId.Parse(tile.Properties["AssetId"].StringValue);
                        var tileType = tile.Properties["TileType"].StringValue;
                        switch (tileType)
                        {
                            case "Geometry":
                            {
                                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);
                                _entityFactory.CreateStaticGeometry(scene, tx, ty, assetId, orientation);
                                break;
                            }
                            case "WaterDeep":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateWaterDeep(scene, tx, ty, assetId);
                                break;
                            case "Spikes":
                            {
                                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);
                                _entityFactory.CreateSpikes(scene, tx, ty, assetId, orientation);
                                break;
                            }
                            case "CheckPoint":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateCheckPoint(scene, tx, ty, assetId);
                                break;
                            case "DropPlatform":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateDropPlatform(scene, tx, ty, assetId, true);
                                break;
                            case "DropPlatformNoLift":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateDropPlatform(scene, tx, ty, assetId, false);
                                break;
                            case "VanishPlatform":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateVanishPlatform(scene, tx, ty, assetId);
                                break;
                            case "JumpPad":
                                AssertNoFlippingFlags(tileLayer, tile, w, h);
                                _entityFactory.CreateJumpPad(scene, tx, ty);
                                break;
                            case "Ladder":
                            {
                                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);
                                _entityFactory.CreateLadder(scene, tx, ty, assetId, orientation);
                                break;
                            }
                            case "Decor":
                            {
                                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);
                                _entityFactory.CreateStaticDecor(scene, tx, ty, assetId, orientation, RenderingConfiguration.DefaultSortingLayerName, 0);
                                break;
                            }
                            case "AnimatedDecor":
                            {
                                var orientation = GetOrientationFromGlobalTileId(tile.GlobalTileId);
                                _entityFactory.CreateAnimatedDecor(scene, tx, ty, assetId, orientation, RenderingConfiguration.DefaultSortingLayerName, 0);
                                break;
                            }
                            default:
                                Logger.Error("Unknown WorldTile: {TileType} at position ({w}, {h}) in tile layer {tileLayer.Name}", tileType, w, h,
                                    tileLayer.Name);
                                break;
                        }

                        break;
                    }
                    case "CharacterTile":
                    {
                        AssertNoFlippingFlags(tileLayer, tile, w, h);

                        var characterType = tile.Properties["CharacterType"].StringValue;
                        switch (characterType)
                        {
                            case "Enemy_Blue_Small":
                            {
                                var position = Geometry.GetWorldCoordinates(tx, ty);
                                _entityFactory.CreateBlueEnemy(scene, position, MovementDirection.Left, requireActivation: false, activationGroup: 0);
                                break;
                            }
                            case "Enemy_Red":
                            {
                                var position = Geometry.GetWorldCoordinates(tx, ty);
                                _entityFactory.CreateRedEnemy(scene, position, MovementDirection.Left, requireActivation: false, activationGroup: 0);
                                break;
                            }
                            case "Enemy_Yellow":
                                _entityFactory.CreateYellowEnemy(scene, tx, ty);
                                break;
                            case "Boss_Blue":
                                _entityFactory.CreateBlueBoss(scene, tx, ty);
                                break;
                            default:
                                Logger.Error("Unknown CharacterTile: {CharacterType} at position ({w}, {h}) in tile layer {tileLayer.Name}", characterType, w,
                                    h, tileLayer.Name);
                                break;
                        }

                        break;
                    }
                    default:
                        Logger.Error("Unknown tile type: {tile.Type} at position ({w}, {h}) in tile layer {tileLayer.Name}", tile.Type, w, h, tileLayer.Name);
                        break;
                }
            }
        }
    }

    private void LoadObjectLayer(Scene scene, ObjectLayer objectLayer, TileMap tileMap)
    {
        var tileCenterOffset = new Vector2(GlobalSettings.TileSize.Width / 2d, GlobalSettings.TileSize.Height / 2d);

        foreach (var tiledObject in objectLayer.Objects)
        {
            var objectPosition = GetWorldCoordinates(tiledObject);

            switch (tiledObject.Type)
            {
                case "BatEnemy" when tiledObject is TiledObject.Tile:
                {
                    var startObjectId = tiledObject.Properties["StartPosition"].ObjectValue;
                    var endObjectId = tiledObject.Properties["EndPosition"].ObjectValue;
                    var startPositionObject = objectLayer.Objects.Single(o => o.Id == startObjectId);
                    var endPositionObject = objectLayer.Objects.Single(o => o.Id == endObjectId);

                    var position = objectPosition + new Vector2(9, 12);
                    var startPosition = GetWorldCoordinates(startPositionObject);
                    var endPosition = GetWorldCoordinates(endPositionObject);

                    _entityFactory.CreateBatEnemy(scene, position, startPosition, endPosition);
                    break;
                }
                case "Bat2Enemy" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + new Vector2(9, 12);
                    _entityFactory.CreateBat2Enemy(scene, position);
                    break;
                }
                case "BlueEnemy" when tiledObject is TiledObject.Tile:
                {
                    var initialMovementDirection = MovementDirection.Left;
                    if (tiledObject.Properties.TryGetProperty("InitialMovementDirection", out var property1))
                    {
                        initialMovementDirection = Enum.Parse<MovementDirection>(property1.StringValue);
                    }

                    var activationGroupId = tiledObject.Properties.GetPropertyOrNull("ActivationGroupId")?.IntValue ?? 0;

                    var position = objectPosition + new Vector2(9, 7);
                    _entityFactory.CreateBlueEnemy(scene, position, initialMovementDirection, requireActivation: true, activationGroup: activationGroupId);
                    break;
                }
                case "BossBat" when tiledObject is TiledObject.Tile:
                {
                    var targetPointObjectId = tiledObject.Properties["TargetPoint"].ObjectValue;
                    var targetPointObject = objectLayer.Objects.Single(o => o.Id == targetPointObjectId);
                    var targetPoint = GetWorldCoordinates(targetPointObject);

                    var spawnAfterSeconds = tiledObject.Properties.GetPropertyOrNull("SpawnAfterSeconds")?.FloatValue ?? 0d;
                    var velocity = tiledObject.Properties.GetPropertyOrNull("Velocity")?.FloatValue ?? 60d;
                    var dropAfterSeconds = tiledObject.Properties.GetPropertyOrNull("DropAfterSeconds")?.FloatValue ?? 0d;

                    var drop = DropType.None;
                    if (tiledObject.Properties.TryGetProperty("Drop", out var property3))
                    {
                        drop = Enum.Parse<DropType>(property3.StringValue);
                    }

                    var spawnPosition = objectPosition + new Vector2(9, 12);

                    _entityFactory.CreateBatBossSpawner(scene, spawnPosition, targetPoint, spawnAfterSeconds, velocity, drop, dropAfterSeconds);
                    break;
                }
                case "BossBatTrigger" when tiledObject is TiledObject.Rectangle:
                {
                    var center = objectPosition + new Vector2(tiledObject.Width / 2d, -tiledObject.Height / 2d);
                    var size = new SizeD(tiledObject.Width, tiledObject.Height);

                    var timerStartValue = tiledObject.Properties.GetPropertyOrNull("TimerStartValue")?.FloatValue ?? 0d;

                    _entityFactory.CreateBatBossTrigger(scene, center, size, timerStartValue);
                    break;
                }
                case "BossPumpkin" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + new Vector2(9, 7);
                    _entityFactory.CreatePumpkinBoss(scene, position);
                    break;
                }
                case "BossWorm" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + new Vector2(9, 12);

                    var wormAI = WormAI.Nop;
                    if (tiledObject.Properties.TryGetProperty("WormAI", out var wormAIProperty))
                    {
                        wormAI = Enum.Parse<WormAI>(wormAIProperty.StringValue);
                    }

                    var playerChaseSpeed = tiledObject.Properties.GetPropertyOrNull("PlayerChase_Speed")?.FloatValue ?? 30d;
                    var playerChaseTrigger = GetAABB2D(tiledObject, "PlayerChase_Trigger", objectLayer);
                    var playerChaseEndTrigger = GetAABB2D(tiledObject, "PlayerChase_EndTrigger", objectLayer);
                    var playerChaseRaisePoint = GetPoint(tiledObject, "PlayerChase_RaisePoint", objectLayer);
                    var playerChaseHidePoint = GetPoint(tiledObject, "PlayerChase_HidePoint", objectLayer);

                    var fightTrigger = GetAABB2D(tiledObject, "Fight_Trigger", objectLayer);
                    var fightAttackSequence1 = GetWormPath(tiledObject, "Fight_AttackSequence1", tileMap);

                    var props = new EntityFactory.WormBossProps
                    {
                        WormAI = wormAI,
                        PlayerChaseSpeed = playerChaseSpeed,
                        PlayerChaseTrigger = playerChaseTrigger,
                        PlayerChaseEndTrigger = playerChaseEndTrigger,
                        PlayerChaseRaisePoint = playerChaseRaisePoint,
                        PlayerChaseHidePoint = playerChaseHidePoint,
                        FightTrigger = fightTrigger,
                        FightAttackSequence1 = fightAttackSequence1
                    };

                    _entityFactory.CreateWormBoss(scene, position, props);
                    break;
                }
                case "Button" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + tileCenterOffset + new Vector2(0, -6);
                    _entityFactory.CreateButton(scene, position, tiledObject.Id);
                    break;
                }
                case "Character" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + tileCenterOffset;
                    var skin = CharacterSkin.Blue;
                    if (tiledObject.Properties.TryGetProperty("Skin", out var skinProperty))
                    {
                        skin = Enum.Parse<CharacterSkin>(skinProperty.StringValue);
                    }

                    _entityFactory.CreateCharacter(scene, position, skin);
                    break;
                }
                case "Coin" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + tileCenterOffset;
                    _entityFactory.CreateCoin(scene, position);
                    break;
                }
                case "DestructibleWall" when tiledObject is TiledObject.Tile:
                {
                    var buttonId = tiledObject.Properties["Button"].ObjectValue;

                    var position = objectPosition + tileCenterOffset;
                    _entityFactory.CreateDestructibleWall(scene, position, buttonId);
                    break;
                }
                case "Diamond" when tiledObject is TiledObject.Tile:
                {
                    var id = tiledObject.Properties.GetPropertyOrNull("ID")?.StringValue ?? string.Empty;

                    var position = objectPosition + tileCenterOffset;
                    _entityFactory.CreateDiamond(scene, position, id);
                    break;
                }
                case "Door" when tiledObject is TiledObject.Tile:
                {
                    var exitObjectId = tiledObject.Properties.GetPropertyOrNull("Exit")?.ObjectValue ?? 0;

                    var sprite = tiledObject.Properties.GetPropertyOrNull("Sprite")?.StringValue ?? "Basic";
                    var assetId = sprite switch
                    {
                        "Basic" => AssetId.Parse("77632123-994d-49eb-bfac-0899075fdebe"),
                        "WithWindow" => AssetId.Parse("6d311705-1faa-4e6c-acc6-b6df5eaee59d"),
                        _ => throw new InvalidOperationException($"Unknown door sprite: {sprite}")
                    };

                    var updateCameraPosition = tiledObject.Properties.GetPropertyOrNull("UpdateCameraPosition")?.BoolValue ?? false;
                    var position = objectPosition + tileCenterOffset;
                    _entityFactory.CreateDoor(scene, position, assetId, tiledObject.Id, exitObjectId, updateCameraPosition);
                    break;
                }
                case "FishEnemy" when tiledObject is TiledObject.Tile:
                {
                    var jumpOffset = tiledObject.Properties.GetPropertyOrNull("JumpOffset")?.IntValue ?? 0;
                    var position = objectPosition + new Vector2(9, 12);
                    _entityFactory.CreateFishEnemy(scene, position, jumpOffset);
                    break;
                }
                case "GreenWalkingEnemy" when tiledObject is TiledObject.Tile:
                {
                    var initialMovementDirection = MovementDirection.Left;
                    if (tiledObject.Properties.TryGetProperty("InitialMovementDirection", out var property1))
                    {
                        initialMovementDirection = Enum.Parse<MovementDirection>(property1.StringValue);
                    }

                    var activationGroupId = tiledObject.Properties.GetPropertyOrNull("ActivationGroupId")?.IntValue ?? 0;
                    var horizontalLimit1Id = tiledObject.Properties["HorizontalLimit1"].ObjectValue;
                    var horizontalLimit2Id = tiledObject.Properties["HorizontalLimit2"].ObjectValue;
                    var horizontalLimit1Object = objectLayer.Objects.Single(o => o.Id == horizontalLimit1Id);
                    var horizontalLimit2Object = objectLayer.Objects.Single(o => o.Id == horizontalLimit2Id);

                    var xLimit1 = GetWorldCoordinates(horizontalLimit1Object).X;
                    var xLimit2 = GetWorldCoordinates(horizontalLimit2Object).X;

                    var minX = Math.Min(xLimit1, xLimit2);
                    var maxX = Math.Max(xLimit1, xLimit2);

                    var position = objectPosition + new Vector2(9, 7);
                    _entityFactory.CreateGreenEnemy(scene, position, initialMovementDirection, requireActivation: true, activationGroupId, minX, maxX);
                    break;
                }
                case "InteractiveHint" when tiledObject is TiledObject.Text textObject:
                {
                    var position = objectPosition + tileCenterOffset;
                    var size = new Vector2(textObject.Width, textObject.Height);
                    var triggerArea = GetAABB2D(tiledObject, "TriggerArea", objectLayer);
                    var inputPromptPosition = GetPoint(tiledObject, "InputPromptPosition", objectLayer);
                    var inputPrompt = InputPrompt.None;
                    if (tiledObject.Properties.TryGetProperty("InputPrompt", out var inputPromptProperty))
                    {
                        inputPrompt = Enum.Parse<InputPrompt>(inputPromptProperty.StringValue);
                    }

                    _entityFactory.CreateInteractiveHint
                    (
                        scene,
                        position,
                        size,
                        textObject.Content,
                        triggerArea,
                        inputPromptPosition,
                        inputPrompt
                    );
                    break;
                }
                case "KeyGate" when tiledObject is TiledObject.Tile:
                {
                    var position = objectPosition + tileCenterOffset;
                    _entityFactory.CreateKeyGate(scene, position);
                    break;
                }
                case "LevelCompleteTrigger" when tiledObject is TiledObject.Rectangle:
                {
                    var center = objectPosition + new Vector2(tiledObject.Width / 2d, -tiledObject.Height / 2d);
                    var size = new SizeD(tiledObject.Width, tiledObject.Height);

                    var levelCompleteDirection = LevelCompleteDirection.Left;
                    if (tiledObject.Properties.TryGetProperty("LevelCompleteDirection", out var property1))
                    {
                        levelCompleteDirection = Enum.Parse<LevelCompleteDirection>(property1.StringValue);
                    }

                    _entityFactory.CreateLevelCompleteTrigger(scene, center, size, levelCompleteDirection);
                    break;
                }
                case "MenuCameraStart":
                {
                    _entityFactory.CreateCameraPoint(scene, objectPosition, true);
                    break;
                }
                case "MenuCameraEnd":
                {
                    _entityFactory.CreateCameraPoint(scene, objectPosition, false);
                    break;
                }
                case "Metadata":
                {
                    // Ignore metadata objects
                    break;
                }
                case "MovingPlatform" when tiledObject is TiledObject.Tile:
                {
                    var startObjectId = tiledObject.Properties["StartPosition"].ObjectValue;
                    var endObjectId = tiledObject.Properties["EndPosition"].ObjectValue;
                    var startPositionObject = objectLayer.Objects.Single(o => o.Id == startObjectId);
                    var endPositionObject = objectLayer.Objects.Single(o => o.Id == endObjectId);

                    var startPosition = GetWorldCoordinates(startPositionObject) + new Vector2(0, GlobalSettings.TileSize.Height * 0.25);
                    var endPosition = GetWorldCoordinates(endPositionObject) + new Vector2(0, GlobalSettings.TileSize.Height * 0.25);

                    var platformWidth = tiledObject.Properties.GetPropertyOrNull("Width")?.IntValue ?? 1;
                    var position = objectPosition + new Vector2(tiledObject.Width / 2d, tiledObject.Height * 0.75);

                    _entityFactory.CreateMovingPlatform(scene, position, startPosition, endPosition, platformWidth);
                    break;
                }
                case "PlayerSpawnPoint":
                {
                    _entityFactory.CreatePlayerSpawnPoint(scene, objectPosition);
                    _entityFactory.CreatePlayer(scene, objectPosition);
                    break;
                }
                case "RaisingWater" when tiledObject is TiledObject.Rectangle:
                {
                    var width = tiledObject.Width;
                    var height = tiledObject.Height;
                    var xCenter = objectPosition.X + width / 2d;
                    var maxY = objectPosition.Y;
                    var minY = objectPosition.Y - height;

                    var velocity = tiledObject.Properties.GetPropertyOrNull("Velocity")?.FloatValue ?? 20d;
                    var delay = tiledObject.Properties.GetPropertyOrNull("DelaySeconds")?.FloatValue ?? 5d;
                    _entityFactory.CreateRaisingWater(scene, xCenter, minY, maxY, width, height, velocity, delay);

                    break;
                }
                case "RedEnemy" when tiledObject is TiledObject.Tile:
                {
                    var initialMovementDirection = MovementDirection.Left;
                    if (tiledObject.Properties.TryGetProperty("InitialMovementDirection", out var property1))
                    {
                        initialMovementDirection = Enum.Parse<MovementDirection>(property1.StringValue);
                    }

                    var activationGroupId = tiledObject.Properties.GetPropertyOrNull("ActivationGroupId")?.IntValue ?? 0;
                    var position = objectPosition + new Vector2(9, 8);
                    _entityFactory.CreateRedEnemy(scene, position, initialMovementDirection, requireActivation: true, activationGroup: activationGroupId);
                    break;
                }
                case "WormPath":
                {
                    // Ignore path objects
                    break;
                }
                case "YellowWalkingEnemy" when tiledObject is TiledObject.Tile:
                {
                    var initialMovementDirection = MovementDirection.Left;
                    if (tiledObject.Properties.TryGetProperty("InitialMovementDirection", out var property1))
                    {
                        initialMovementDirection = Enum.Parse<MovementDirection>(property1.StringValue);
                    }

                    var activationGroupId = tiledObject.Properties.GetPropertyOrNull("ActivationGroupId")?.IntValue ?? 0;
                    var horizontalLimit1Id = tiledObject.Properties["HorizontalLimit1"].ObjectValue;
                    var horizontalLimit2Id = tiledObject.Properties["HorizontalLimit2"].ObjectValue;
                    var horizontalLimit1Object = objectLayer.Objects.Single(o => o.Id == horizontalLimit1Id);
                    var horizontalLimit2Object = objectLayer.Objects.Single(o => o.Id == horizontalLimit2Id);

                    var xLimit1 = GetWorldCoordinates(horizontalLimit1Object).X;
                    var xLimit2 = GetWorldCoordinates(horizontalLimit2Object).X;

                    var minX = Math.Min(xLimit1, xLimit2);
                    var maxX = Math.Max(xLimit1, xLimit2);

                    var position = objectPosition + new Vector2(9, 8);
                    _entityFactory.CreateYellowWalkingEnemy(scene, position, initialMovementDirection, requireActivation: true, activationGroupId, minX, maxX);
                    break;
                }
                default:
                    Logger.Error("Unknown object type: {tiledObject.Type} with id {tiledObject.Id}", tiledObject.Type, tiledObject.Id);
                    break;
            }
        }
    }

    private static Vector2 GetWorldCoordinates(TiledObject tiledObject)
    {
        var x = tiledObject.X - GlobalSettings.TileSize.Width / 2d;
        var y = -(tiledObject.Y - GlobalSettings.TileSize.Height / 2d);
        return new Vector2(x, y);
    }

    private static Orientation GetOrientationFromGlobalTileId(GlobalTileId globalTileId)
    {
        if (!globalTileId.HasFlippingFlags)
        {
            return new Orientation(Direction.Up, Flip.None);
        }

        if (globalTileId is { FlippedHorizontally: true, FlippedVertically: true, FlippedDiagonally: false })
        {
            return new Orientation(Direction.Down, Flip.None);
        }

        if (globalTileId is { FlippedHorizontally: true, FlippedVertically: false, FlippedDiagonally: true })
        {
            return new Orientation(Direction.Right, Flip.None);
        }

        if (globalTileId is { FlippedHorizontally: false, FlippedVertically: true, FlippedDiagonally: true })
        {
            return new Orientation(Direction.Left, Flip.None);
        }

        if (globalTileId is { FlippedHorizontally: false, FlippedVertically: true, FlippedDiagonally: false })
        {
            return new Orientation(Direction.Up, Flip.Vertical);
        }

        if (globalTileId is { FlippedHorizontally: true, FlippedVertically: false, FlippedDiagonally: false })
        {
            return new Orientation(Direction.Up, Flip.Horizontal);
        }

        if (globalTileId is { FlippedHorizontally: false, FlippedVertically: false, FlippedDiagonally: true })
        {
            return new Orientation(Direction.Left, Flip.Horizontal);
        }

        if (globalTileId is { FlippedHorizontally: true, FlippedVertically: true, FlippedDiagonally: true })
        {
            return new Orientation(Direction.Right, Flip.Horizontal);
        }

        throw new ArgumentOutOfRangeException(nameof(globalTileId), $"Unsupported tile id '{globalTileId}' for orientation.");
    }

    private static Vector2 GetPoint(TiledObject tiledObject, string propertyName, ObjectLayer objectLayer)
    {
        var point = Vector2.Zero;
        if (tiledObject.Properties.TryGetProperty(propertyName, out var pointProperty))
        {
            if (pointProperty.ObjectValue != 0)
            {
                var pointObject = objectLayer.Objects.Single(o => o.Id == pointProperty.ObjectValue);
                point = GetWorldCoordinates(pointObject);
            }
        }

        return point;
    }

    private static AABB2D GetAABB2D(TiledObject tiledObject, string propertyName, ObjectLayer objectLayer)
    {
        var aabb = default(AABB2D);
        if (tiledObject.Properties.TryGetProperty(propertyName, out var aabbProperty))
        {
            if (aabbProperty.ObjectValue != 0)
            {
                var aabbObject = objectLayer.Objects.Single(o => o.Id == aabbProperty.ObjectValue);
                if (aabbObject is TiledObject.Rectangle aabbRectangle)
                {
                    var center = GetWorldCoordinates(aabbRectangle) + new Vector2(aabbRectangle.Width / 2d, -aabbRectangle.Height / 2d);
                    var size = new SizeD(aabbRectangle.Width, aabbRectangle.Height);

                    aabb = AABB2D.FromCenterAndSize(center, size);
                }
            }
        }

        return aabb;
    }

    private static WormPathPoint[] GetWormPath(TiledObject tiledObject, string propertyName, TileMap tileMap)
    {
        var path = new List<WormPathPoint>();

        var allObjects = tileMap.ObjectLayers.SelectMany(tm => tm.Objects).ToArray();

        TiledObject? nextPoint = null;
        if (tiledObject.Properties.TryGetProperty(propertyName, out var pointProperty))
        {
            if (pointProperty.ObjectValue != 0)
            {
                nextPoint = allObjects.Single(o => o.Id == pointProperty.ObjectValue);
            }
        }

        while (nextPoint is not null)
        {
            var destroyConnectedWalls = nextPoint.Properties.GetPropertyOrNull("DestroyConnectedWalls")?.BoolValue ?? false;

            var wormPathPoint = new WormPathPoint
            {
                Position = GetWorldCoordinates(nextPoint),
                Speed = nextPoint.Properties.GetPropertyOrNull("Speed")?.FloatValue ?? 30,
                ButtonIdForDestructibleWalls = destroyConnectedWalls ? nextPoint.Id : 0
            };
            path.Add(wormPathPoint);
            var nextObjectId = nextPoint.Properties.GetPropertyOrNull("Next")?.ObjectValue ?? 0;
            nextPoint = nextObjectId == 0 ? null : allObjects.Single(o => o.Id == nextObjectId);
        }

        return path.ToArray();
    }

    private static void AssertNoFlippingFlags(TileLayer tileLayer, Tile tile, int w, int h)
    {
        if (tile.GlobalTileId.HasFlippingFlags)
        {
            Logger.Error("Tile at position ({w}, {h}) in tile layer {tileLayer.Name} has flipping flags set. Flipping is not supported for this tile.", w, h,
                tileLayer.Name);
        }
    }
}
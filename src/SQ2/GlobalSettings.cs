using Geisha.Engine.Core.Math;

namespace SQ2;

internal static class GlobalSettings
{
    public static readonly Size WindowSize = new(1280, 720);
    public static readonly Vector2 ViewSize = new(1280 / 3d, 720 / 3d);
    public static readonly SizeD TileSize = new(18, 18);

    public const string Font = "Press Start 2P";

    public static class SortingLayers
    {
        // Gameplay layers
        public const string Background = "Background";
        public const string DecorBackground = "DecorBackground";
        public const string DecorForeground = "DecorForeground";
        public const string Atmospherics = "Atmospherics";
        public const string Hud = "Hud";
        public const string UI = "UI";

        // Main menu layers
        public const string Menu = "Menu";
        public const string MenuForeground = "MenuForeground";
        public const string MenuAnimatedBackground = "MenuAnimatedBackground";

        // Common layers
        public const string CameraEffects = "CameraEffects";
    }

    public static class CollisionLayers
    {
        public static readonly int WormBossHead = 0;
        public static readonly int WormBossTail = 1;
        public static readonly int Player = 2;
    }

    public static class HudElements
    {
        public const string CoinCounter = "UI_CoinCounter";
    }

    public static class SceneNames
    {
        public const string MainMenu = "MainMenu";
        public const string GameWorld = "GameWorld";
        public const string LoadingScreen = "LoadingScreen";
        public const string LevelSummary = "LevelSummary";
        public const string RescueSequence = "RescueSequence";
    }

    public static class SpecialEntities
    {
        public const string UIRoot = "UI_Root";
    }
}
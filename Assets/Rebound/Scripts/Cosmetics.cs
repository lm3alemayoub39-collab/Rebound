using UnityEngine;

namespace Rebound
{
    /// <summary>Cosmetic unlock definitions and achievement checks.</summary>
    public static class Cosmetics
    {
        public const int SkinCount = 48;
        public const int TrailCount = 6;
        public const int ParticleCount = 6;
        public const int PaletteCount = 10;

        // Row-major order of the baked Glossy Sphere sheet.
        public static readonly string[] SkinNames =
        {
            "WHITE GLOSS", "BLACK GLOSS", "WHITE RINGED", "BLACK RINGED", "SOCCER", "BASKETBALL", "NEON CIRCUIT", "NEON PURPLE",
            "BASEBALL", "GOLF", "TENNIS", "EIGHT BALL", "VOLLEYBALL", "RED STRIKE", "CHECKER", "CHEVRON",
            "STAR", "STAR OUTLINE", "TARGET", "CROSSHAIR", "LAVA CRACK", "ICE CRACK", "MARBLE", "AMETHYST MARBLE",
            "CHROME BAND", "BRUSHED STEEL", "CRYSTAL", "PIXEL GRID", "RACING CHECKER", "GLITCH", "RAINBOW", "HEX MESH",
            "VORTEX", "ECLIPSE", "SATURN", "GALAXY", "MOON", "MAGMA", "VOLTAGE", "PLASMA",
            "HEX WIRE", "TRI WIRE", "GREEN GRID", "WAVE", "ORBIT STRIPES", "POLKA DOT", "SPLATTER", "SLASH"
        };

        public static readonly string[] TrailNames = { "STREAK", "DOTS", "SMOKE", "COMET", "ORBIT", "SPARKLE" };
        public static readonly string[] ParticleNames = { "SQUARES", "SPARKLES", "RINGS", "TRIANGLES", "PLUSES", "HEXES" };
        public static readonly string[] PaletteNames = { "WHITE", "RED", "BLUE", "GREEN", "YELLOW", "PURPLE", "CYAN", "ORANGE", "PINK", "RAINBOW" };

        // The 48 skins are baked PNG sprites sliced from Glossy Sphere Icon Atlas.png.
        public static Sprite SkinSprite(int i)
        {
            if (i < 0 || i >= SkinCount) i = 0;
            var sprite = Resources.Load<Sprite>("ReboundArt/Skins/skin_" + (i + 1).ToString("00"));
            return sprite != null ? sprite : Art.BallSolid;
        }

        static readonly Color[] Palette =
        {
            new Color(1f,1f,1f), new Color(0.92f,0.12f,0.16f), new Color(0.12f,0.30f,0.95f),
            new Color(0.10f,0.80f,0.24f), new Color(1f,0.82f,0.10f), new Color(0.58f,0.18f,0.88f),
            new Color(0.10f,0.78f,0.92f), new Color(1f,0.45f,0.08f), new Color(1f,0.28f,0.60f),
            Color.white
        };

        public static Color PaletteColor(int i)
        {
            return i >= 0 && i < Palette.Length ? Palette[i] : Color.white;
        }

        public static Sprite PaletteSprite(int i)
        {
            // The rainbow swatch uses the baked rainbow ball skin so it stays a
            // real baked sprite like every other cosmetic icon.
            return i == 9 ? SkinSprite(29) : Art.Circle;
        }

        public static Sprite TrailSprite(int i)
        {
            switch (i)
            {
                case 1: return Art.TrailDots;
                case 2: return Art.TrailSmoke;
                case 3: return Art.TrailComet;
                case 4: return Art.TrailOrbit;
                case 5: return Art.TrailSparkle;
                default: return Art.TrailStreak;
            }
        }

        public static Sprite ParticleSprite(int i)
        {
            switch (i)
            {
                case 1: return Art.PartSparkle;
                case 2: return Art.PartRings;
                case 3: return Art.PartTriangle;
                case 4: return Art.PartPlus;
                case 5: return Art.PartHex;
                default: return Art.PartSquare;
            }
        }

        public static bool SkinUnlocked(int i)
        {
            return i >= 0 && i < SkinCount;
        }

        public static bool TrailUnlocked(int i)
        {
            if (i <= 0) return true;
            return Save.LevelsCleared >= i;
        }

        public static bool ParticleUnlocked(int i)
        {
            if (i <= 0) return true;
            return Save.Energy >= i * 15;
        }

        public static bool PaletteUnlocked(int i)
        {
            if (i <= 0) return true;
            if (i == 9) return Save.LevelsCleared >= 20;
            return Save.LevelsCleared >= i;
        }

        // ---------------- achievements
        public const int AchievementCount = 10;
        public static readonly string[] AchievementNames =
        {
            "FIRST BOUNCE", "STAR COLLECTOR", "SPEED RUNNER", "BOUNCE MASTER", "PERFECT RUN",
            "ORB HOARDER", "TIME CHAMPION", "NO MISTAKES", "SPEED DEMON", "WORLD TRAVELER"
        };
        public static readonly string[] AchievementDescs =
        {
            "Complete your first level", "Collect 100 orbs", "Finish a level under 30 seconds",
            "Complete 20 levels", "Complete a level without dying", "Collect 500 orbs",
            "Finish 10 levels under 30 seconds", "Complete 5 levels without dying",
            "Reach 200 km/h (in-game speed)", "Complete levels in 5 different worlds"
        };

        public static Sprite AchievementIcon(int i)
        {
            switch (i)
            {
                case 0: return Art.Circle;
                case 1: return Art.StarIcon;
                case 2: return Art.FastForwardIcon;
                case 3: return Art.CrownIcon;
                case 4: return Art.FlagIcon;
                case 5: return Art.Diamond;
                case 6: return Art.StopwatchIcon;
                case 7: return Art.CrosshairIcon;
                case 8: return Art.RocketIcon;
                case 9: return Art.GlobeIcon;
                default: return Art.StarIcon;
            }
        }

        static int FastClears()
        {
            int n = 0;
            for (int i = 0; i < Save.LevelCount; i++) if (Save.BestTimes[i] < 30f) n++;
            return n;
        }

        static int WorldsVisited()
        {
            bool[] world = new bool[5];
            for (int i = 0; i < Save.LevelCount; i++)
                if (Save.Completed[i]) world[Mathf.Min(4, i / 4)] = true;
            int n = 0;
            for (int i = 0; i < 5; i++) if (world[i]) n++;
            return n;
        }

        public static bool AchievementUnlocked(int i)
        {
            switch (i)
            {
                case 0: return Save.Completed[0];
                case 1: return Save.Energy >= 100;
                case 2: return FastClears() >= 1;
                case 3: return Save.LevelsCleared >= 20;
                case 4: return Save.NoDeathClears >= 1;
                case 5: return Save.Energy >= 500;
                case 6: return FastClears() >= 10;
                case 7: return Save.NoDeathClears >= 5;
                case 8: return Save.MaxSpeed >= 200f;
                case 9: return WorldsVisited() >= 5;
                default: return false;
            }
        }

        public static int UnlockedCount()
        {
            int n = 0;
            for (int i = 0; i < AchievementCount; i++) if (AchievementUnlocked(i)) n++;
            return n;
        }
    }
}

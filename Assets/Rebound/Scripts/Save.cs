using System;
using UnityEngine;

namespace Rebound
{
    public static class Save
    {
        public const int LevelCount = 20;
        public const int MainLevelCount = 20;
        public const int BossEvery = 5;
        public const int CoopLevelCount = 25;
        public const int CoopWorlds = 5;
        public const int CoopPerWorld = 5;

        public static readonly int[] BestOrbs = new int[LevelCount];
        public static readonly bool[] Completed = new bool[LevelCount];

        public static readonly int[] CoopBestOrbs = new int[CoopLevelCount];
        public static readonly bool[] CoopCompleted = new bool[CoopLevelCount];
        public static readonly float[] CoopBestTimes = new float[CoopLevelCount];

        public static int BallColorIndex;
        public static int BallSkin;
        public static int BallTrail;
        public static int BallParticle;
        public static int BallPalette;
        public static float[] BestTimes = new float[LevelCount];
        public static float MaxSpeed;
        public static int LastPlayedLevel;
        public static float MasterVolume = 0.85f;
        public static float MusicVolume = 0.55f;
        public static float SfxVolume = 0.8f;
        public static bool ScreenShake = true;

        public static int TotalPerfects;
        public static int TotalDeaths;
        public static int TotalRuns;
        public static int NoDeathClears;
        public static int BestCombo;

        // Online identity / co-op progression
        public static string PlayerId = "";
        public static string OnlineName = "PLAYER";
        public static string ServerAddress = "127.0.0.1";
        public static int LastCoopLevel;
        public static int CoopLevelsCleared;
        public static readonly int[] LocalDevices = new int[4];
        public static int RankScore;
        public static int RankPosition;

        const string Prefix = "Rebound.";

        public static int Energy
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < LevelCount; i++) sum += BestOrbs[i];
                return sum;
            }
        }

        public static int TotalPossibleOrbs
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < LevelCount; i++) sum += Levels.Get(i).TotalOrbs;
                return sum;
            }
        }

        public static int LevelsCleared
        {
            get
            {
                int n = 0;
                for (int i = 0; i < LevelCount; i++) if (Completed[i]) n++;
                return n;
            }
        }

        public static bool IsUnlocked(int index)
        {
            if (index < 0 || index >= LevelCount) return false;
            if (index == 0) return true;
            return Completed[index - 1];
        }

        public static int FirstPlayableLevel()
        {
            for (int i = 0; i < LevelCount; i++)
            {
                if (!Completed[i] && IsUnlocked(i)) return i;
            }
            return 0;
        }

        public static bool IsCoopUnlocked(int index)
        {
            if (index < 0 || index >= CoopLevelCount) return false;
            if (index == 0) return true;
            return CoopCompleted[index - 1];
        }

        public static int FirstPlayableCoopLevel()
        {
            for (int i = 0; i < CoopLevelCount; i++)
                if (!CoopCompleted[i] && IsCoopUnlocked(i)) return i;
            return 0;
        }

        public static int CoopClearedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < CoopLevelCount; i++) if (CoopCompleted[i]) n++;
                return n;
            }
        }

        public static void Load()
        {
            for (int i = 0; i < LevelCount; i++)
            {
                BestOrbs[i] = PlayerPrefs.GetInt(Prefix + "orbs." + i, 0);
                Completed[i] = PlayerPrefs.GetInt(Prefix + "done." + i, 0) == 1;
            }
            BallColorIndex = PlayerPrefs.GetInt(Prefix + "ballColor", 0);
            BallSkin = PlayerPrefs.GetInt(Prefix + "ballSkin", 0);
            BallTrail = PlayerPrefs.GetInt(Prefix + "ballTrail", 0);
            BallParticle = PlayerPrefs.GetInt(Prefix + "ballParticle", 0);
            BallPalette = PlayerPrefs.GetInt(Prefix + "ballPalette", 0);
            MaxSpeed = PlayerPrefs.GetFloat(Prefix + "maxSpeed", 0f);
            for (int i = 0; i < LevelCount; i++)
                BestTimes[i] = PlayerPrefs.GetFloat(Prefix + "bestTime." + i, 9999f);
            LastPlayedLevel = PlayerPrefs.GetInt(Prefix + "lastLevel", 0);
            MasterVolume = PlayerPrefs.GetFloat(Prefix + "vol.master", 0.85f);
            MusicVolume = PlayerPrefs.GetFloat(Prefix + "vol.music", 0.55f);
            SfxVolume = PlayerPrefs.GetFloat(Prefix + "vol.sfx", 0.8f);
            ScreenShake = PlayerPrefs.GetInt(Prefix + "shake", 1) == 1;
            TotalPerfects = PlayerPrefs.GetInt(Prefix + "perfects", 0);
            TotalDeaths = PlayerPrefs.GetInt(Prefix + "deaths", 0);
            TotalRuns = PlayerPrefs.GetInt(Prefix + "runs", 0);
            NoDeathClears = PlayerPrefs.GetInt(Prefix + "nodeath", 0);
            BestCombo = PlayerPrefs.GetInt(Prefix + "bestcombo", 0);

            for (int i = 0; i < CoopLevelCount; i++)
            {
                CoopBestOrbs[i] = PlayerPrefs.GetInt(Prefix + "coop.orbs." + i, 0);
                CoopCompleted[i] = PlayerPrefs.GetInt(Prefix + "coop.done." + i, 0) == 1;
                CoopBestTimes[i] = PlayerPrefs.GetFloat(Prefix + "coop.time." + i, 9999f);
            }
            LastCoopLevel = PlayerPrefs.GetInt(Prefix + "coop.last", 0);
            CoopLevelsCleared = PlayerPrefs.GetInt(Prefix + "coop.cleared", 0);
            RankScore = PlayerPrefs.GetInt(Prefix + "rank.score", 0);
            RankPosition = PlayerPrefs.GetInt(Prefix + "rank.pos", 0);
            for (int i = 0; i < 4; i++) LocalDevices[i] = PlayerPrefs.GetInt(Prefix + "local.device." + i, i);

            PlayerId = PlayerPrefs.GetString(Prefix + "online.id", "");
            if (string.IsNullOrEmpty(PlayerId))
            {
                PlayerId = Guid.NewGuid().ToString("N").Substring(0, 16);
                PlayerPrefs.SetString(Prefix + "online.id", PlayerId);
            }
            OnlineName = PlayerPrefs.GetString(Prefix + "online.name", "PLAYER");
            ServerAddress = PlayerPrefs.GetString(Prefix + "online.server", "127.0.0.1");

            if (LastPlayedLevel < 0 || LastPlayedLevel >= LevelCount) LastPlayedLevel = 0;
            if (LastCoopLevel < 0 || LastCoopLevel >= CoopLevelCount) LastCoopLevel = 0;
        }

        public static void Store()
        {
            for (int i = 0; i < LevelCount; i++)
            {
                PlayerPrefs.SetInt(Prefix + "orbs." + i, BestOrbs[i]);
                PlayerPrefs.SetInt(Prefix + "done." + i, Completed[i] ? 1 : 0);
            }
            PlayerPrefs.SetInt(Prefix + "ballColor", BallColorIndex);
            PlayerPrefs.SetInt(Prefix + "ballSkin", BallSkin);
            PlayerPrefs.SetInt(Prefix + "ballTrail", BallTrail);
            PlayerPrefs.SetInt(Prefix + "ballParticle", BallParticle);
            PlayerPrefs.SetInt(Prefix + "ballPalette", BallPalette);
            PlayerPrefs.SetFloat(Prefix + "maxSpeed", MaxSpeed);
            for (int i = 0; i < LevelCount; i++)
                PlayerPrefs.SetFloat(Prefix + "bestTime." + i, BestTimes[i]);
            PlayerPrefs.SetInt(Prefix + "lastLevel", LastPlayedLevel);
            PlayerPrefs.SetFloat(Prefix + "vol.master", MasterVolume);
            PlayerPrefs.SetFloat(Prefix + "vol.music", MusicVolume);
            PlayerPrefs.SetFloat(Prefix + "vol.sfx", SfxVolume);
            PlayerPrefs.SetInt(Prefix + "shake", ScreenShake ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "perfects", TotalPerfects);
            PlayerPrefs.SetInt(Prefix + "deaths", TotalDeaths);
            PlayerPrefs.SetInt(Prefix + "runs", TotalRuns);
            PlayerPrefs.SetInt(Prefix + "nodeath", NoDeathClears);
            PlayerPrefs.SetInt(Prefix + "bestcombo", BestCombo);

            for (int i = 0; i < CoopLevelCount; i++)
            {
                PlayerPrefs.SetInt(Prefix + "coop.orbs." + i, CoopBestOrbs[i]);
                PlayerPrefs.SetInt(Prefix + "coop.done." + i, CoopCompleted[i] ? 1 : 0);
                PlayerPrefs.SetFloat(Prefix + "coop.time." + i, CoopBestTimes[i]);
            }
            PlayerPrefs.SetInt(Prefix + "coop.last", LastCoopLevel);
            PlayerPrefs.SetInt(Prefix + "coop.cleared", CoopLevelsCleared);
            PlayerPrefs.SetInt(Prefix + "rank.score", RankScore);
            PlayerPrefs.SetInt(Prefix + "rank.pos", RankPosition);
            for (int i = 0; i < 4; i++) PlayerPrefs.SetInt(Prefix + "local.device." + i, LocalDevices[i]);
            PlayerPrefs.SetString(Prefix + "online.id", PlayerId ?? "");
            PlayerPrefs.SetString(Prefix + "online.name", OnlineName ?? "PLAYER");
            PlayerPrefs.SetString(Prefix + "online.server", ServerAddress ?? "127.0.0.1");
            PlayerPrefs.Save();
        }

        public static void CompleteLevel(int index, int orbsCollected, int perfects, bool noDeaths, float time = 9999f)
        {
            if (index < 0 || index >= LevelCount) return;
            Completed[index] = true;
            if (orbsCollected > BestOrbs[index]) BestOrbs[index] = orbsCollected;
            if (time < BestTimes[index]) BestTimes[index] = time;
            TotalPerfects += perfects;
            if (perfects > BestCombo) BestCombo = perfects;
            if (noDeaths) NoDeathClears++;
            LastPlayedLevel = index;
            Store();
        }

        public static void CompleteCoopLevel(int index, int orbsCollected, float time)
        {
            if (index < 0 || index >= CoopLevelCount) return;
            CoopCompleted[index] = true;
            if (orbsCollected > CoopBestOrbs[index]) CoopBestOrbs[index] = orbsCollected;
            if (time < CoopBestTimes[index]) CoopBestTimes[index] = time;
            LastCoopLevel = index;
            CoopLevelsCleared = CoopClearedCount;
            Store();
        }

        public static void RegisterDeath()
        {
            TotalDeaths++;
            Store();
        }

        public static void ResetAll()
        {
            for (int i = 0; i < LevelCount; i++)
            {
                BestOrbs[i] = 0;
                Completed[i] = false;
            }
            BallColorIndex = 0;
            BallSkin = 0;
            BallTrail = 0;
            BallParticle = 0;
            BallPalette = 0;
            MaxSpeed = 0f;
            for (int i = 0; i < LevelCount; i++) BestTimes[i] = 9999f;
            LastPlayedLevel = 0;
            TotalPerfects = 0;
            TotalDeaths = 0;
            TotalRuns = 0;
            NoDeathClears = 0;
            BestCombo = 0;
            for (int i = 0; i < CoopLevelCount; i++)
            {
                CoopBestOrbs[i] = 0;
                CoopCompleted[i] = false;
                CoopBestTimes[i] = 9999f;
            }
            LastCoopLevel = 0;
            CoopLevelsCleared = 0;
            RankScore = 0;
            RankPosition = 0;
            for (int i = 0; i < 4; i++) LocalDevices[i] = i;
            Store();
        }
    }
}

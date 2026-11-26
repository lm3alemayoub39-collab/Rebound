using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rebound
{
    /// <summary>
    /// Single entry point for the game. Creates the camera, URP post-processing,
    /// procedural art/audio and the game + UI objects at runtime.
    /// Every level is its own scene; the baked <see cref="levelIndex"/> selects
    /// which run to build when the scene loads.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ReboundBootstrap : MonoBehaviour
    {
        public const string MenuSceneName = "MainMenu";

        public int levelIndex = -1; // -1 = menu mode, >=0 = specific level
        public int coopLevelIndex = -1; // >=0 = CO-OP CHAMBERS scene
        public static int LevelIndexToLoad = -1;
        public static int CoopLevelIndexToLoad = -1;
        public static CoopMode PendingCoopMode = CoopMode.Offline;
        public static int PendingLocalPlayers = 2;
        public static bool OpenLevelSelectOnLoad;

        public static string LevelSceneName(int index)
        {
            return "Level_" + (index + 1).ToString("00");
        }

        void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 120;
            Physics2D.gravity = new Vector2(0f, -20f);
            Physics2D.queriesHitTriggers = true;

            Art.Init();
            Save.Load();
            ReboundInput.LoadFromSave();
            if (NetClient.Instance == null)
            {
                var netGo = new GameObject("NetClient");
                netGo.AddComponent<NetClient>();
            }
            Audio.Init();

            // Co-op scenes carry their chamber index in the baked bootstrap.
            if (coopLevelIndex >= 0)
            {
                if (CoopLevelIndexToLoad < 0) CoopLevelIndexToLoad = coopLevelIndex;
                LevelIndexToLoad = -1;
            }
            else
            {
                CoopLevelIndexToLoad = -1;
            }

            // The scene owns the default level; an explicit request from
            // StartLevel/RestartLevel wins when it targets a level scene.
            if (levelIndex >= 0)
            {
                if (LevelIndexToLoad < 0) LevelIndexToLoad = levelIndex;
            }
            else if (coopLevelIndex < 0)
            {
                LevelIndexToLoad = -1;
            }

            // All scene objects are baked. Just find them.
            var cam = Camera.main;
            var rig = cam != null ? cam.GetComponent<ReboundCamera>() : null;
            var game = FindAnyObjectByType<ReboundGame>();
            var ui = FindAnyObjectByType<ReboundUI>();

            if (game != null && ui != null)
            {
                game.ContentRoot = transform;
                game.Initialize(ui, rig);
            }
            else Debug.LogError("RE:BOUND · Scene is missing baked game/UI objects.");
        }
    }
}

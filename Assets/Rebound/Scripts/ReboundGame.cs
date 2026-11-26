using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Rebound
{
    public enum GameState
    {
        Menu,
        Playing,
        Paused,
        Dead,
        Complete
    }

    public class ReboundGame : MonoBehaviour
    {
        public static ReboundGame Instance { get; private set; }

        [Header("Dependencies")]
        public ReboundUI UI;
        public ReboundCamera CameraRig;
        public CoopSession Coop;

        public GameState State { get; private set; }
        public int LevelIndex => _levelIndex;
        public LevelSpec CurrentSpec => _spec;
        public float RunTime => _runTime;
        public int DeathsRun => _deathsRun;
        public int OrbsCollected => _orbsCollected;
        public int TotalOrbs => _totalOrbs;
        public int Combo => _combo;
        public int PerfectsRun => _perfectsRun;
        public bool IsPlaying { get { return State == GameState.Playing; } }

        public float KillY { get; set; }

        int _levelIndex;
        LevelSpec _spec;
        float _runTime;
        int _deathsRun;
        int _orbsCollected;
        int _totalOrbs;
        int _perfectsRun;
        int _combo;
        float _lastProgress;
        bool _initialized;

        Transform _levelRoot;
        public Transform ContentRoot; // scene-baked level content parent, set by the bootstrap
        GameObject _playerGo;
        ReboundPlayer _player;
        GameObject _menuRoot;
        Coroutine _introRoutine;
        Coroutine _completeRoutine;
        Coroutine _deathRestartCo;
        List<ReboundHazard> _hazards = new List<ReboundHazard>();

        // =================================================================== boot

        void Awake()
        {
            Instance = this;
        }

        public void Initialize(ReboundUI ui, ReboundCamera cameraRig)
        {
            if (_initialized) return;
            _initialized = true;

            UI = ui;
            CameraRig = cameraRig;
            State = GameState.Menu;

            int load = ReboundBootstrap.LevelIndexToLoad;
            bool openSelect = ReboundBootstrap.OpenLevelSelectOnLoad;
            ReboundBootstrap.LevelIndexToLoad = -1;
            ReboundBootstrap.OpenLevelSelectOnLoad = false;

            UI.Build(this);

            // A co-op scene boots straight into its chamber.
            int coop = ReboundBootstrap.CoopLevelIndexToLoad;
            if (coop >= 0 && coop < Save.CoopLevelCount)
            {
                ReboundBootstrap.CoopLevelIndexToLoad = -1;
                BeginCoopRun(coop, ReboundBootstrap.PendingCoopMode, ReboundBootstrap.PendingLocalPlayers);
                return;
            }

            // A level scene boots straight into its run; the menu scene shows the menu.
            if (load >= 0 && load < Save.LevelCount)
            {
                BeginRun(load);
                return;
            }

            BuildMenuWorld();
            UI.ShowMenu();
            UI.RefreshEnergy();
            CameraRig.SetMenu();
            Audio.PlayMenuMusic();

            if (openSelect) UI.OpenLevelSelect();
        }

        void BuildMenuWorld()
        {
            if (_menuRoot == null)
            {
                var bg = Backdrop.BuildMenu(transform);
                _menuRoot = bg;
            }
        }

        // =================================================================== menu flow

        public void PlayFromMenu()
        {
            if (State != GameState.Menu) return;
            OpenLevelSelect();
        }

        public void OpenLevelSelect()
        {
            if (State == GameState.Menu)
            {
                UI.OpenLevelSelect();
                return;
            }

            // Level select lives in the menu scene; leave the run and open it there.
            StopRunRoutines();
            Time.timeScale = 1f;
            Audio.SetPaused(false);
            ReboundBootstrap.LevelIndexToLoad = -1;
            ReboundBootstrap.OpenLevelSelectOnLoad = true;
            SceneManager.LoadScene(ReboundBootstrap.MenuSceneName);
        }

        public void OpenCustomize() { UI.OpenCustomize(); }
        public void OpenAchievements() { UI.OpenAchievements(); }
        public void OpenSettings(bool fromPause) { UI.OpenSettings(fromPause); }
        public void OpenMultiplayer() { UI.OpenMultiplayer(); }
        public void OpenCoopSelect() { UI.OpenCoopSelect(); }
        public void OpenRankings() { UI.OpenRankings(); }

        public void ReturnToMenu()
        {
            StopRunRoutines();
            if (Coop != null) { Coop.EndRun(); if (NetClient.Instance != null) NetClient.Instance.LeaveRoom(); }
            Time.timeScale = 1f;
            Audio.SetPaused(false);
            ReboundBootstrap.LevelIndexToLoad = -1;
            ReboundBootstrap.OpenLevelSelectOnLoad = false;
            SceneManager.LoadScene(ReboundBootstrap.MenuSceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // =================================================================== pause

        public void TogglePause()
        {
            if (State == GameState.Paused)
            {
                State = GameState.Playing;
                Time.timeScale = 1f;
                Audio.SetPaused(false);
                UI.ShowPause(false);
                return;
            }
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            Audio.SetPaused(true);
            UI.ShowPause(true);
        }

        public void CloseOverlay() { UI.ShowMenu(); }

        // =================================================================== levels

        public void StartLevel(int index)
        {
            if (index < 0 || index >= Save.LevelCount) return;
            if (!Save.IsUnlocked(index))
            {
                UI.ShowToast("Clear the previous level first");
                return;
            }

            Save.TotalRuns++;
            Save.Store();

            Time.timeScale = 1f;
            Audio.SetPaused(false);
            ReboundBootstrap.LevelIndexToLoad = index;
            SceneManager.LoadScene(ReboundBootstrap.LevelSceneName(index));
        }

        public void RestartLevel()
        {
            if (Coop != null && Coop.IsCoop) { RestartCoop(); return; }
            if (_levelIndex < 0 || State == GameState.Menu) return;

            Time.timeScale = 1f;
            Audio.SetPaused(false);
            ReboundBootstrap.LevelIndexToLoad = _levelIndex;
            SceneManager.LoadScene(ReboundBootstrap.LevelSceneName(_levelIndex));
        }

        // =================================================================== co-op navigation

        public void StartLocalCoop(int index, int players)
        {
            if (index < 0 || index >= Save.CoopLevelCount) return;
            if (!Save.IsCoopUnlocked(index))
            {
                UI.ShowToast("Clear the previous chamber first");
                return;
            }
            ReboundBootstrap.PendingCoopMode = CoopMode.Local;
            ReboundBootstrap.PendingLocalPlayers = Mathf.Clamp(players, 1, 4);
            ReboundBootstrap.CoopLevelIndexToLoad = index;
            Time.timeScale = 1f;
            Audio.SetPaused(false);
            Save.LastCoopLevel = index;
            Save.Store();
            SceneManager.LoadScene(CoopLevels.SceneName(index));
        }

        public void StartOnlineCoop(int index)
        {
            if (index < 0 || index >= Save.CoopLevelCount) return;
            ReboundBootstrap.PendingCoopMode = NetClient.Instance != null && NetClient.Instance.IsHost ? CoopMode.Host : CoopMode.Client;
            ReboundBootstrap.PendingLocalPlayers = 1;
            ReboundBootstrap.CoopLevelIndexToLoad = index;
            Time.timeScale = 1f;
            Audio.SetPaused(false);
            SceneManager.LoadScene(CoopLevels.SceneName(index));
        }

        public void RestartCoop()
        {
            if (Coop == null || Coop.LevelIndex < 0) return;
            StartOnlineOrLocalCoop(Coop.LevelIndex, Coop.Mode, Coop.Players.Count);
        }

        void StartOnlineOrLocalCoop(int index, CoopMode mode, int localCount)
        {
            ReboundBootstrap.PendingCoopMode = mode;
            ReboundBootstrap.PendingLocalPlayers = Mathf.Clamp(localCount, 1, 4);
            ReboundBootstrap.CoopLevelIndexToLoad = index;
            Time.timeScale = 1f;
            Audio.SetPaused(false);
            SceneManager.LoadScene(CoopLevels.SceneName(index));
        }

        public void NextCoopLevel()
        {
            if (Coop == null) return;
            int next = Coop.LevelIndex + 1;
            if (next >= Save.CoopLevelCount) { ReturnToMenu(); return; }
            if (Coop.Mode == CoopMode.Host && NetClient.Instance != null)
                NetClient.Instance.StartLevel(next);
            else if (Coop.Mode == CoopMode.Local)
                StartLocalCoop(next, Coop.LocalPlayers.Count);
            else
                UI.ShowToast("Waiting for the host to advance");
        }

        public void SkipCoopLevel()
        {
            if (Coop == null || !Coop.IsSolo)
            {
                UI.ShowToast("Skipping is available in solo co-op only");
                return;
            }
            Coop.RequestSkip();
        }

        void BeginCoopRun(int index, CoopMode mode, int localCount)
        {
            StopRunRoutines();
            Time.timeScale = 1f;
            Audio.SetPaused(false);

            _levelIndex = index;
            KillY = -12f;
            _orbsCollected = 0;
            _perfectsRun = 0;
            _combo = 0;
            _deathsRun = 0;
            _runTime = 0f;
            _lastProgress = -1f;

            Save.LastCoopLevel = index;
            Save.Store();

            CleanupLevel();
            if (_menuRoot != null) _menuRoot.SetActive(false);

            State = GameState.Playing;
            BuildLevel(null, true);

            var info = CoopLevels.Get(index);
            _spec = new LevelSpec
            {
                index = index,
                name = info.name,
                subtitle = CoopLevels.WorldNames[info.world] + " · " + info.mechanic,
                hint = info.hint,
                accent = info.accent,
                killY = -12f,
                spawn = new Vector2(3f, 1.3f)
            };
            var goal = ContentRoot != null ? ContentRoot.GetComponentInChildren<ReboundGoal>(true) : GetComponentInChildren<ReboundGoal>(true);
            if (goal != null) _spec.goal = goal.transform.position;
            int orbCount = ContentRoot != null ? ContentRoot.GetComponentsInChildren<ReboundOrb>(true).Length : 0;
            for (int i = 0; i < orbCount; i++) _spec.orbs.Add(new OrbSpec());
            _totalOrbs = orbCount;

            if (Coop == null)
            {
                var go = new GameObject("CoopSession");
                Coop = go.AddComponent<CoopSession>();
            }
            Coop.BeginRun(this, index, mode, localCount);

            // Debug/+build-test helper: auto-complete the chamber so online
            // ranking submission can be exercised without manual input.
            foreach (var arg in Environment.GetCommandLineArgs())
            {
                if (arg == "-reboundAutoComplete") { StartCoroutine(AutoCompleteCoop()); break; }
            }

            UI.HideComplete();
            UI.ClearDeath();
            UI.ShowGame();
            UI.SetCoopLevel(index, info);
            UI.SetOrbs(0, _totalOrbs);
            UI.SetProgress(0f);
            UI.RefreshEnergy();
            UI.ShowCoopIntro(info, index);

            Audio.PlayGameMusic();
            Audio.SetPaused(false);
        }

        IEnumerator AutoCompleteCoop()
        {
            yield return new WaitForSecondsRealtime(3f);
            if (Coop == null || !Coop.IsCoop || State == GameState.Complete) yield break;
            for (int i = 0; i < Coop.Players.Count; i++)
            {
                var p = Coop.Players[i];
                if (p.body != null && _spec != null) p.body.transform.position = _spec.goal;
            }
            CompleteCoopLevel(false);
        }

        public void CompleteCoopLevel(bool skipped)
        {
            if (Coop == null || State == GameState.Complete) return;
            State = GameState.Complete;
            Time.timeScale = 0f;
            Audio.SetPaused(true);

            Save.CompleteCoopLevel(Coop.LevelIndex, Coop.OrbsCollected, Coop.RunTime);
            Coop.SubmitRanking();
            bool hasNext = Coop.LevelIndex + 1 < Save.CoopLevelCount;
            UI.SetProgress(1f);
            UI.ShowCoopComplete(CoopLevels.Get(Coop.LevelIndex), Coop.LevelIndex, Coop.OrbsCollected,
                _totalOrbs, Coop.RunTime, Coop.Deaths, hasNext, skipped);
        }

        void BeginRun(int index)
        {
            StopRunRoutines();
            Time.timeScale = 1f;
            Audio.SetPaused(false);

            _levelIndex = index;
            _spec = Levels.Get(index);
            KillY = _spec.killY;
            _orbsCollected = 0;
            _totalOrbs = _spec.TotalOrbs;
            _perfectsRun = 0;
            _combo = 0;
            _deathsRun = 0;
            _runTime = 0f;
            _lastProgress = -1f;

            Save.LastPlayedLevel = index;
            Save.Store();

            CleanupLevel();
            if (_menuRoot != null) _menuRoot.SetActive(false);

            State = GameState.Playing;
            BuildLevel(_spec);

            UI.HideComplete();
            UI.ClearDeath();
            UI.ShowGame();
            UI.SetLevel(index, _spec.name);
            UI.SetOrbs(0, _totalOrbs);
            UI.SetProgress(0f);
            UI.RefreshEnergy();
            UI.ShowIntro(_spec);

            Audio.PlayGameMusic();
            Audio.SetPaused(false);
        }

        public void NextLevel()
        {
            if (Coop != null && Coop.IsCoop) { NextCoopLevel(); return; }
            int next = _levelIndex + 1;
            if (next >= Save.LevelCount) { ReturnToMenu(); return; }
            StartLevel(next);
        }

        // =================================================================== runtime level build

        void CleanupLevel()
        {
            _player = null;
            _playerGo = null;
            _hazards.Clear();
        }

        void StopRunRoutines()
        {
            if (_introRoutine != null) { StopCoroutine(_introRoutine); _introRoutine = null; }
            if (_completeRoutine != null) { StopCoroutine(_completeRoutine); _completeRoutine = null; }
            if (_deathRestartCo != null) { StopCoroutine(_deathRestartCo); _deathRestartCo = null; }
        }

        void BuildLevel(LevelSpec spec, bool coop = false)
        {
            // Everything in the level is authored in its scene. Bind the baked
            // objects to this run instead of spawning new ones.
            _levelRoot = ContentRoot != null ? ContentRoot : transform;

            var platforms = _levelRoot.GetComponentsInChildren<ReboundPlatform>(true);
            for (int i = 0; i < platforms.Length; i++) platforms[i].Bind(this);

            var hazards = _levelRoot.GetComponentsInChildren<ReboundHazard>(true);
            for (int i = 0; i < hazards.Length; i++)
            {
                hazards[i].Bind(this);
                _hazards.Add(hazards[i]);
            }

            var orbs = _levelRoot.GetComponentsInChildren<ReboundOrb>(true);
            for (int i = 0; i < orbs.Length; i++) orbs[i].Bind(this);

            var goal = _levelRoot.GetComponentInChildren<ReboundGoal>(true);
            if (goal != null) goal.Bind(this);

            if (coop) return;

            _player = _levelRoot.GetComponentInChildren<ReboundPlayer>(true);
            if (_player != null)
            {
                _playerGo = _player.gameObject;
                _player.Bind(this);
                if (CameraRig != null) CameraRig.Follow(_player.transform, true);
            }
        }

        // =================================================================== game loop

        void Update()
        {
            if (State != GameState.Playing) return;

            _runTime += Time.deltaTime;

            if (Coop != null && Coop.IsCoop) return;

            if (_player == null) return;
            if (!_player.Alive) { KillPlayer("VOID"); return; }

            if (_spec != null)
            {
                float span = Mathf.Max(1f, _spec.goal.x - _spec.spawn.x);
                float progress = Mathf.Clamp01((_player.transform.position.x - _spec.spawn.x) / span);
                if (Mathf.Abs(_lastProgress - progress) > 0.002f)
                {
                    _lastProgress = progress;
                    UI.SetProgress(progress);
                }

                if (Vector2.Distance(_player.transform.position, _spec.goal) < 2.5f) CompleteLevel();
            }
        }

        // =================================================================== events from gameplay

        public void OnOrbCollected(ReboundOrb orb)
        {
            if (_orbsCollected < _totalOrbs) _orbsCollected++;
            if (Coop != null && Coop.IsCoop) Coop.NotifyOrb();
            UI.SetOrbs(_orbsCollected, _totalOrbs);
            Audio.Orb();
            Burst(orb.transform.position, Art.Magenta, 10);
        }

        public void OnBounce(Vector2 pos, PlatformKind kind)
        {
            _combo++;
            Burst(pos, Art.PlatformColor(kind), 7);
        }

        public void Burst(Vector2 pos, Color color, int count)
        {
            if (_levelRoot == null) return;
            var prefab = Resources.Load<GameObject>("FX/Shard");
            if (prefab == null) return;
            int n = Save.BallParticle <= 1 ? count : Save.BallParticle <= 3 ? count * 2 : count;
            for (int i = 0; i < n; i++)
            {
                var go = Instantiate(prefab, _levelRoot);
                float a = i * Mathf.PI * 2f / Mathf.Max(1, n);
                float spread = Save.BallParticle >= 4 ? 1.8f : 1.2f;
                go.transform.position = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * spread;
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sprite = Cosmetics.ParticleSprite(Save.BallParticle);
                    var pmat = Resources.Load<Material>("ReboundFX/Particle_" + Save.BallParticle);
                    if (pmat != null) sr.sharedMaterial = pmat;
                    sr.color = color.A(0.9f);
                }
            }
        }

        public void OnAirBoost(Vector2 pos, Vector2 dir)
        {
            _combo++;
            Audio.Whoosh();
            if (CameraRig != null) CameraRig.Shake(0.18f, 0.12f);
        }

        public void OnPerfect(Vector2 pos, PlatformKind kind)
        {
            _perfectsRun++;
            _combo = 0;
            UI.ShowPerfect(_perfectsRun);
            Audio.Perfect();
            if (CameraRig != null) CameraRig.Shake(0.45f, 0.22f);
        }

        public void KillPlayer(string reason)
        {
            if (Coop != null && Coop.IsCoop) return;
            if (State != GameState.Playing) return;
            State = GameState.Dead;
            _deathsRun++;
            Time.timeScale = 0f;
            Audio.SetPaused(true);
            Audio.Death();
            Save.RegisterDeath();
            UI.ShowDeath(reason);
            if (_player != null) _player.Freeze(true);

            // Death bounces back automatically: hold the death screen for a beat,
            // then reload the run so the player is sent right back into the action.
            if (_deathRestartCo != null) StopCoroutine(_deathRestartCo);
            _deathRestartCo = StartCoroutine(DeathRestartRoutine());
        }

        IEnumerator DeathRestartRoutine()
        {
            // Let the death feedback land before the run reloads.
            float t = 0f;
            while (t < 0.85f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (State == GameState.Dead) RestartLevel();
        }

        public void CompleteLevel()
        {
            if (State != GameState.Playing) return;
            State = GameState.Complete;
            Time.timeScale = 0f;
            Audio.SetPaused(true);

            Save.CompleteLevel(_levelIndex, _orbsCollected, _perfectsRun, _deathsRun == 0, _runTime);
            bool hasNext = (_levelIndex + 1) < Save.LevelCount;
            UI.SetProgress(1f);
            UI.ShowComplete(Levels.Get(_levelIndex).name, _orbsCollected, _totalOrbs, _perfectsRun, _runTime, _deathsRun, hasNext, _spec != null && _spec.boss);
        }

        public void PulseHazards(Vector2 pos, float range, float speed)
        {
            if (_hazards == null) return;
            for (int i = 0; i < _hazards.Count; i++)
            {
                var h = _hazards[i];
                if (h == null) continue;
                if (h.kind == HazardKind.Pulse) h.Disable(0f);
            }
        }

        public void Shards(Vector2 pos, Color color, int count)
        {
            if (_levelRoot == null) return;
            var prefab = Resources.Load<GameObject>("FX/Shard");
            if (prefab == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = Instantiate(prefab, _levelRoot);
                go.transform.position = new Vector3(pos.x + UnityEngine.Random.Range(-2.5f, 2.5f), pos.y + UnityEngine.Random.Range(-1.2f, 1.2f), 0f);
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = color.A(0.85f);
            }
        }
    }

}

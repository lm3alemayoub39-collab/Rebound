using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    public enum CoopMode { Offline, Local, Host, Client }

    public class CoopPlayer
    {
        public string id;
        public string name;
        public int slot;
        public int skin;
        public int trail;
        public Color color;
        public ReboundPlayer body;
        public Camera viewCamera;
        public bool local;
        public bool alive = true;
        public bool sceneReady;
        public bool reachedGoal;
        public float lastBounce = -100f;
        public float portalCooldown;
        public Vector2 spawn;
        public Vector3 targetPos;
        public Vector2 targetVel;
    }

    /// <summary>
    /// Owns a co-op run: player identities, shared energy/checkpoints, revive,
    /// puzzle authority and the network snapshot bridge. The host is the
    /// authority for mechanisms, goals and shared state; each client owns the
    /// simulation of its own ball and streams that state to the host.
    /// </summary>
    public class CoopSession : MonoBehaviour
    {
        public static CoopSession Instance { get; private set; }

        public CoopMode Mode = CoopMode.Offline;
        public bool IsCoop { get; private set; }
        public bool Begun { get; private set; }
        public int LevelIndex { get; private set; }
        public float Energy = 100f;
        public float RunTime { get; private set; }
        public int OrbsCollected { get; private set; }
        public int Deaths { get; private set; }
        public bool Completed { get; private set; }
        public Vector2 CheckpointPos;
        public int CheckpointIndex = -1;
        public readonly List<CoopPlayer> Players = new List<CoopPlayer>();
        public readonly List<CoopPlayer> LocalPlayers = new List<CoopPlayer>();
        public CoopPlayer PrimaryLocal;
        public bool IsSolo { get { return Players.Count <= 1; } }

        ReboundGame _game;
        ReboundGoal _goal;
        CoopSpawnPoint[] _spawns;
        readonly List<CoopMechanism> _mechanisms = new List<CoopMechanism>();
        readonly List<CoopPushBlock> _blocks = new List<CoopPushBlock>();
        readonly Dictionary<int, CoopMechanism> _byId = new Dictionary<int, CoopMechanism>();
        float _snapshotTimer;
        float _beginTimer;
        bool _allDead;
        float _allDeadTimer;
        float _predictionUntil;
        bool _skipRequested;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public ReboundGame Game { get { return _game; } }
        public bool HasAuthority { get { return Mode == CoopMode.Host || Mode == CoopMode.Local || Mode == CoopMode.Offline; } }

        // ------------------------------------------------------------------ setup

        public void BeginRun(ReboundGame game, int levelIndex, CoopMode mode, int localCount)
        {
            _game = game;
            LevelIndex = Mathf.Clamp(levelIndex, 0, Save.CoopLevelCount - 1);
            Mode = mode;
            IsCoop = true;
            Begun = mode == CoopMode.Local || mode == CoopMode.Offline;
            Completed = false;
            Energy = 100f;
            RunTime = 0f;
            OrbsCollected = 0;
            Deaths = 0;
            CheckpointIndex = -1;
            _allDead = false;
            _allDeadTimer = 0f;
            _beginTimer = 0f;
            _skipRequested = false;

            Players.Clear();
            LocalPlayers.Clear();
            _mechanisms.Clear();
            _blocks.Clear();
            _byId.Clear();

            var room = NetClient.Instance != null ? NetClient.Instance.Room : null;
            int count = 0;
            if (mode == CoopMode.Local || mode == CoopMode.Offline)
            {
                count = Mathf.Clamp(localCount, 1, 4);
                for (int i = 0; i < count; i++)
                {
                    var p = new CoopPlayer
                    {
                        id = "local" + i,
                        name = i == 0 ? Save.OnlineName : "P" + (i + 1),
                        slot = i,
                        skin = i == 0 ? Save.BallSkin : (Save.BallSkin + i * 7) % 48,
                        trail = i == 0 ? Save.BallTrail : i % 6,
                        color = NetClient.TeamColor(i),
                        local = true,
                        alive = true
                    };
                    Players.Add(p);
                    LocalPlayers.Add(p);
                }
                PrimaryLocal = Players[0];
            }
            else if (room != null && room.players != null && room.players.Length > 0)
            {
                for (int i = 0; i < room.players.Length && i < 4; i++)
                {
                    var info = room.players[i];
                    var p = new CoopPlayer
                    {
                        id = info.id,
                        name = string.IsNullOrEmpty(info.name) ? "PLAYER" : info.name,
                        slot = i,
                        skin = info.skin,
                        trail = info.trail,
                        color = NetClient.TeamColor(i),
                        local = info.id == NetClient.Instance.PlayerId,
                        alive = true
                    };
                    Players.Add(p);
                    if (p.local) { LocalPlayers.Add(p); PrimaryLocal = p; }
                }
                if (PrimaryLocal == null && Players.Count > 0)
                {
                    PrimaryLocal = Players[0];
                    PrimaryLocal.local = true;
                    LocalPlayers.Add(PrimaryLocal);
                }
            }
            else
            {
                var p = new CoopPlayer
                {
                    id = NetClient.Instance != null ? NetClient.Instance.PlayerId : "solo",
                    name = Save.OnlineName,
                    slot = 0,
                    skin = Save.BallSkin,
                    trail = Save.BallTrail,
                    color = NetClient.TeamColor(0),
                    local = true,
                    alive = true
                };
                Players.Add(p);
                LocalPlayers.Add(p);
                PrimaryLocal = p;
            }

            if (NetClient.Instance != null)
            {
                NetClient.Instance.Relayed -= HandleRelay;
                NetClient.Instance.Relayed += HandleRelay;
            }

            _spawns = game.ContentRoot != null
                ? game.ContentRoot.GetComponentsInChildren<CoopSpawnPoint>(true)
                : FindObjectsByType<CoopSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Array.Sort(_spawns, (a, b) => a.slot.CompareTo(b.slot));

            _goal = game.ContentRoot != null
                ? game.ContentRoot.GetComponentInChildren<ReboundGoal>(true)
                : FindFirstObjectByType<ReboundGoal>();

            var mechanisms = game.ContentRoot != null
                ? game.ContentRoot.GetComponentsInChildren<CoopMechanism>(true)
                : FindObjectsByType<CoopMechanism>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < mechanisms.Length; i++)
            {
                var m = mechanisms[i];
                m.ResetMechanism();
                m.Bind(this);
                _mechanisms.Add(m);
                if (m.id >= 0) _byId[m.id] = m;
            }
            _blocks.AddRange(game.ContentRoot != null
                ? game.ContentRoot.GetComponentsInChildren<CoopPushBlock>(true)
                : FindObjectsByType<CoopPushBlock>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            var idLog = new System.Text.StringBuilder();
            for (int i = 0; i < Players.Count; i++)
            {
                if (i > 0) idLog.Append(", ");
                idLog.Append(Players[i].name).Append("[").Append(Players[i].id).Append("] local=").Append(Players[i].local);
            }
            Debug.Log("[ReboundCoop] level=" + LevelIndex + " mode=" + Mode + " players=" + Players.Count + " :: " + idLog);

            CheckpointPos = SpawnFor(0);
            SpawnBodies();

            if (mode == CoopMode.Client && NetClient.Instance != null)
            {
                var ready = new NetMessage { t = NetTypes.SceneReady };
                NetClient.Instance.SendRelay(ready);
            }
            if (mode == CoopMode.Host)
            {
                foreach (var p in Players) p.sceneReady = p.local;
                _beginTimer = 4.5f;
            }

            if (_game != null && _game.UI != null)
            {
                _game.UI.SetCoopPlayers(Players);
                _game.UI.SetCoopEnergy(Energy);
                _game.UI.SetCoopRoom(room != null ? room.code : "LOCAL");
            }
        }

        Vector2 SpawnFor(int slot)
        {
            if (_spawns != null && _spawns.Length > 0)
            {
                int i = Mathf.Clamp(slot, 0, _spawns.Length - 1);
                return _spawns[i].transform.position;
            }
            float offset = slot == 0 ? 0f : (slot % 2 == 0 ? 1f : -1f) * (1.4f + slot * 0.7f);
            return new Vector2(3f + offset, 1.3f);
        }

        void SpawnBodies()
        {
            var template = _game != null && _game.ContentRoot != null
                ? _game.ContentRoot.GetComponentInChildren<ReboundPlayer>(true)
                : FindFirstObjectByType<ReboundPlayer>();
            if (template == null)
            {
                Debug.LogError("RE:BOUND · Co-op scene has no baked player template.");
                return;
            }

            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                p.spawn = SpawnFor(i);
                ReboundPlayer body;
                if (i == 0)
                {
                    body = template;
                }
                else
                {
                    var go = Instantiate(template.gameObject, template.transform.parent);
                    go.name = "Player_" + (i + 1);
                    body = go.GetComponent<ReboundPlayer>();
                }
                // The template may already carry a nameplate once earlier slots
                // were bound; clones must not inherit a second label.
                var inherited = body.GetComponentsInChildren<CoopNameplate>(true);
                for (int n = 0; n < inherited.Length; n++) Destroy(inherited[n].gameObject);
                body.BindAs(_game, this, p);
                body.transform.position = new Vector3(p.spawn.x, p.spawn.y, 0f);
                p.body = body;
                p.targetPos = body.transform.position;
                var plate = Resources.Load<GameObject>("CoopNameplate");
                if (plate != null)
                {
                    var tag = Instantiate(plate, body.transform);
                    var np = tag.GetComponent<CoopNameplate>();
                    if (np != null) np.Bind(p.name, p.color, body);
                }
            }

            // Local split-screen uses all local players; online uses one viewport.
            if (_game != null && _game.CameraRig != null)
            {
                if (Mode == CoopMode.Local && LocalPlayers.Count > 1)
                    SplitScreenCamera.Setup(_game.CameraRig, LocalPlayers);
                else
                    SplitScreenCamera.Single(_game.CameraRig, PrimaryLocal != null ? PrimaryLocal.body : null);
            }
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (!IsCoop || _game == null || !_game.IsPlaying) return;

            if (Mode == CoopMode.Client && NetClient.Instance != null && NetClient.Instance.IsHost && Mode != CoopMode.Host)
            {
                // Host migration: the server promoted us while we were playing.
                Mode = CoopMode.Host;
                foreach (var p in Players) p.sceneReady = true;
                for (int i = 0; i < _blocks.Count; i++) _blocks[i].SetAuthority(true);
                Begun = true;
            }

            SyncRoomMembers();

            if (!Begun)
            {
                if (Mode == CoopMode.Host)
                {
                    _beginTimer -= Time.unscaledDeltaTime;
                    bool all = true;
                    for (int i = 0; i < Players.Count; i++) if (!Players[i].sceneReady) all = false;
                    if (all || _beginTimer <= 0f) Begin();
                }
                return;
            }

            if (PrimaryLocal != null && PrimaryLocal.local && PrimaryLocal.body != null)
                PrimaryLocal.body.SetPredicted();

            if (_skipRequested)
            {
                _skipRequested = false;
                SkipNow();
                return;
            }

            if (HasAuthority)
            {
                RunTime += Time.deltaTime;
                for (int i = 0; i < _mechanisms.Count; i++) _mechanisms[i].HostTick(this);
                UpdateBlocksHost();
                UpdateReviveHost();
                UpdateCheckpointHost();
                UpdateGoalHost();
                Energy = Mathf.Min(100f, Energy + 3.5f * Time.deltaTime);
                if (_allDead)
                {
                    _allDeadTimer -= Time.deltaTime;
                    if (_allDeadTimer <= 0f) RespawnAll();
                }
                if (Mode == CoopMode.Host) SendSnapshot();
            }
            else
            {
                UpdateRemoteBodies();
            }

            if (_game.UI != null)
            {
                _game.UI.SetCoopEnergy(Energy);
                _game.UI.SetCoopPlayers(Players);
                _game.UI.SetCoopProgress(Progress());
            }
        }

        void SyncRoomMembers()
        {
            if (Mode != CoopMode.Host && Mode != CoopMode.Client) return;
            var room = NetClient.Instance != null ? NetClient.Instance.Room : null;
            if (room == null || room.players == null) return;
            for (int i = Players.Count - 1; i >= 0; i--)
            {
                bool found = false;
                for (int j = 0; j < room.players.Length; j++) if (room.players[j].id == Players[i].id) { found = true; break; }
                if (!found)
                {
                    if (Players[i].body != null) Destroy(Players[i].body.gameObject);
                    Players.RemoveAt(i);
                }
            }
        }

        float Progress()
        {
            if (_goal == null) return 0f;
            if (PrimaryLocal == null || PrimaryLocal.body == null) return 0f;
            float start = 2f;
            float span = Mathf.Max(1f, _goal.transform.position.x - start);
            return Mathf.Clamp01((PrimaryLocal.body.transform.position.x - start) / span);
        }

        void Begin()
        {
            Begun = true;
            if (Mode == CoopMode.Host) Relay(new NetMessage { t = NetTypes.Begin });
        }

        public void RequestSkip()
        {
            if (IsSolo) _skipRequested = true;
        }

        void SkipNow()
        {
            if (Completed) return;
            Completed = true;
            if (_game != null) _game.CompleteCoopLevel(true);
        }

        // ------------------------------------------------------------------ network

        void Relay(NetMessage msg)
        {
            if (NetClient.Instance != null && (Mode == CoopMode.Host || Mode == CoopMode.Client))
                NetClient.Instance.SendRelay(msg);
        }

        public void HandleRelay(NetMessage msg)
        {
            if (!IsCoop) return;
            switch (msg.t)
            {
                case NetTypes.SceneReady:
                    if (Mode == CoopMode.Host)
                    {
                        string id = string.IsNullOrEmpty(msg.from) ? msg.playerId : msg.from;
                        for (int i = 0; i < Players.Count; i++)
                            if (Players[i].id == id) Players[i].sceneReady = true;
                    }
                    break;

                case NetTypes.Begin:
                    Begun = true;
                    break;

                case NetTypes.Snapshot:
                    ApplySnapshot(msg);
                    break;

                case NetTypes.State:
                    if (Mode == CoopMode.Host) ApplyClientState(msg);
                    break;

                case NetTypes.Bounce:
                    if (Mode == CoopMode.Host)
                    {
                        var p = FindPlayer(msg.from);
                        if (p != null) NotifyBounce(p, new Vector2(msg.x, msg.y));
                    }
                    break;

                case NetTypes.Died:
                    if (Mode == CoopMode.Host)
                    {
                        var p = FindPlayer(msg.from);
                        if (p != null) KillPlayer(p);
                    }
                    break;

                case NetTypes.Portal:
                    if (Mode == CoopMode.Host)
                    {
                        var p = FindPlayer(msg.from);
                        if (p != null) Teleport(p, msg.portal);
                    }
                    break;

                case NetTypes.Spend:
                    if (Mode == CoopMode.Host) Energy = Mathf.Max(0f, Energy - Mathf.Max(0f, msg.value));
                    break;
            }
        }

        CoopPlayer FindPlayer(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Players.Count; i++) if (Players[i].id == id) return Players[i];
            return null;
        }

        void ApplyClientState(NetMessage msg)
        {
            var p = FindPlayer(msg.from);
            if (p == null) return;
            p.targetPos = new Vector3(msg.x, msg.y, 0f);
            p.targetVel = new Vector2(msg.vx, msg.vy);
            if (p.body != null && !p.local)
            {
                p.body.SetNetworkTarget(p.targetPos, p.targetVel);
                if (!msg.alive && p.alive) KillPlayer(p);
            }
        }

        void SendSnapshot()
        {
            _snapshotTimer -= Time.unscaledDeltaTime;
            if (_snapshotTimer > 0f) return;
            _snapshotTimer = 0.05f;

            var states = new NetPlayerState[Players.Count];
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                Vector3 pos = p.body != null ? p.body.transform.position : p.targetPos;
                Vector2 vel = p.body != null ? p.body.Velocity : p.targetVel;
                states[i] = new NetPlayerState
                {
                    id = p.id,
                    x = pos.x, y = pos.y,
                    vx = vel.x, vy = vel.y,
                    alive = p.alive
                };
            }

            var blocks = new NetBlockState[_blocks.Count];
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                blocks[i] = new NetBlockState
                {
                    id = b.id,
                    x = b.transform.position.x,
                    y = b.transform.position.y,
                    rot = b.transform.eulerAngles.z,
                    vx = b.Velocity.x,
                    vy = b.Velocity.y
                };
            }

            var mechs = new NetMechanismState[_mechanisms.Count];
            for (int i = 0; i < _mechanisms.Count; i++)
                mechs[i] = new NetMechanismState { id = _mechanisms[i].id, active = _mechanisms[i].active, value = _mechanisms[i].value };

            Relay(new NetMessage
            {
                t = NetTypes.Snapshot,
                states = states,
                blocks = blocks,
                mechanisms = mechs,
                energy = Energy,
                checkpoint = CheckpointIndex,
                complete = Completed,
                time = RunTime,
                orbs = OrbsCollected,
                deaths = Deaths,
                playersCount = Players.Count
            });
        }

        void ApplySnapshot(NetMessage msg)
        {
            if (msg.mechanisms != null)
            {
                for (int i = 0; i < msg.mechanisms.Length; i++)
                {
                    var m = msg.mechanisms[i];
                    CoopMechanism target;
                    if (_byId.TryGetValue(m.id, out target)) target.ApplyState(m.active, m.value);
                }
            }
            if (msg.blocks != null)
            {
                for (int i = 0; i < msg.blocks.Length; i++)
                {
                    var b = msg.blocks[i];
                    for (int j = 0; j < _blocks.Count; j++)
                        if (_blocks[j].id == b.id) _blocks[j].ApplyState(b);
                }
            }
            if (msg.states != null)
            {
                for (int i = 0; i < msg.states.Length; i++)
                {
                    var s = msg.states[i];
                    var p = FindPlayer(s.id);
                    if (p == null) continue;
                    if (!p.local)
                    {
                        p.targetPos = new Vector3(s.x, s.y, 0f);
                        p.targetVel = new Vector2(s.vx, s.vy);
                    }
                    if (!s.alive && p.alive) KillPlayer(p);
                }
            }
            if (Time.unscaledTime > _predictionUntil) Energy = Mathf.Clamp(msg.energy, 0f, 100f);
            if (msg.checkpoint >= 0 && msg.checkpoint != CheckpointIndex)
            {
                CheckpointIndex = msg.checkpoint;
                if (_spawns != null && _spawns.Length > 0)
                    for (int i = 0; i < _spawns.Length; i++)
                        if (_spawns[i].slot == msg.checkpoint) CheckpointPos = _spawns[i].transform.position;
            }
            RunTime = msg.time;
            OrbsCollected = msg.orbs;
            Deaths = msg.deaths;
            if (msg.complete && !Completed && _game != null) _game.CompleteCoopLevel(false);
        }

        void UpdateRemoteBodies()
        {
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (p.local || p.body == null) continue;
                var b = p.body;
                b.transform.position = Vector3.Lerp(b.transform.position, p.targetPos, 1f - Mathf.Exp(-22f * Time.deltaTime));
                b.SetNetworkTarget(p.targetPos, p.targetVel);
            }
        }

        // ------------------------------------------------------------------ shared systems

        public bool TrySpendEnergy(float cost)
        {
            if (Energy + 0.001f < cost) return false;
            Energy = Mathf.Max(0f, Energy - cost);
            _predictionUntil = Time.unscaledTime + 0.35f;
            if (Mode == CoopMode.Client) Relay(new NetMessage { t = NetTypes.Spend, value = cost });
            return true;
        }

        public void AddEnergy(float amount)
        {
            Energy = Mathf.Min(100f, Energy + amount);
        }

        public void NotifyOrb()
        {
            OrbsCollected++;
            AddEnergy(12f);
        }

        public void NotifyBounce(CoopPlayer p, Vector2 pos)
        {
            if (p == null) return;
            p.lastBounce = Time.time;
            if (Mode == CoopMode.Client) Relay(new NetMessage { t = NetTypes.Bounce, x = pos.x, y = pos.y });
        }

        public void NotifyBounce(ReboundPlayer body, Vector2 pos)
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].body == body) { NotifyBounce(Players[i], pos); return; }
        }

        public void PlayerBoosted(ReboundPlayer body)
        {
            if (Mode == CoopMode.Client && HasAuthority == false)
            {
                // The owner already spent locally; host is notified in TrySpendEnergy.
            }
        }

        public void KillPlayer(CoopPlayer p)
        {
            if (p == null || !p.alive || Completed) return;
            p.alive = false;
            Deaths++;
            if (p.body != null) p.body.SetGhost(true);
            if (Mode == CoopMode.Client) Relay(new NetMessage { t = NetTypes.Died });
            CheckAllDead();
        }

        public void KillPlayer(ReboundPlayer body)
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].body == body) { KillPlayer(Players[i]); return; }
        }

        void CheckAllDead()
        {
            bool any = false;
            for (int i = 0; i < Players.Count; i++) if (Players[i].alive) any = true;
            if (!any && !_allDead && HasAuthority)
            {
                _allDead = true;
                _allDeadTimer = 1.4f;
            }
        }

        void RespawnAll()
        {
            _allDead = false;
            Energy = Mathf.Max(60f, Energy);
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                p.alive = true;
                Vector2 at = CheckpointIndex >= 0 ? CheckpointPos : p.spawn;
                if (p.body != null)
                {
                    p.body.ReviveAt(at + new Vector2((i - Players.Count * 0.5f) * 0.9f, 0f));
                    p.body.SetGhost(false);
                }
            }
        }

        void UpdateReviveHost()
        {
            for (int i = 0; i < Players.Count; i++)
            {
                var dead = Players[i];
                if (dead.alive || dead.body == null) continue;
                for (int j = 0; j < Players.Count; j++)
                {
                    var helper = Players[j];
                    if (!helper.alive || helper.body == null || helper == dead) continue;
                    if (Vector2.Distance(helper.body.transform.position, dead.body.transform.position) < 1.5f)
                    {
                        dead.alive = true;
                        dead.body.SetGhost(false);
                        dead.body.ReviveAt(dead.body.transform.position);
                        if (_game != null && _game.UI != null) _game.UI.ShowToast(helper.name + " revived " + dead.name);
                        break;
                    }
                }
            }
        }

        void UpdateCheckpointHost()
        {
            var points = _game != null && _game.ContentRoot != null
                ? _game.ContentRoot.GetComponentsInChildren<CoopCheckpoint>(true)
                : new CoopCheckpoint[0];
            for (int i = 0; i < points.Length; i++)
            {
                var cp = points[i];
                bool all = true;
                for (int j = 0; j < Players.Count; j++)
                {
                    var p = Players[j];
                    if (!p.alive)
                    {
                        all = false;
                        break;
                    }
                    if (p.body == null || !cp.Contains(p.body.transform.position)) { all = false; break; }
                }
                cp.ApplyState(all, 0f);
                if (all && cp.slot != CheckpointIndex)
                {
                    CheckpointIndex = cp.slot;
                    CheckpointPos = cp.transform.position;
                    if (_game != null && _game.UI != null) _game.UI.ShowToast("SHARED CHECKPOINT ACTIVATED");
                }
            }
        }

        void UpdateGoalHost()
        {
            if (Completed || _goal == null) return;
            int inside = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (!p.alive || p.body == null) continue;
                if (Vector2.Distance(p.body.transform.position, _goal.transform.position) < 2.6f) inside++;
            }
            if (inside > 0 && inside == CountAlive() && CountAlive() > 0)
            {
                Completed = true;
                if (_game != null) _game.CompleteCoopLevel(false);
            }
        }

        int CountAlive()
        {
            int n = 0;
            for (int i = 0; i < Players.Count; i++) if (Players[i].alive) n++;
            return n;
        }

        void UpdateBlocksHost()
        {
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                if (b.transform.position.y < (_game != null ? _game.KillY : -12f) - 2f) b.ResetBlock();
            }
        }

        // ------------------------------------------------------------------ mechanisms / portals

        public void PowerTarget(int targetId, int sourceId, bool on)
        {
            CoopMechanism m;
            if (!_byId.TryGetValue(targetId, out m)) return;
            var t = m as CoopTarget;
            if (t != null) t.SetSource(sourceId, on);
            else m.ApplyState(on, on ? 1f : 0f);
        }

        public bool AllPlayersInArea(Vector2 center, Vector2 half, bool requireAlive = true)
        {
            int n = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (requireAlive && !p.alive) continue;
                if (p.body == null) continue;
                Vector3 pos = p.body.transform.position;
                if (Mathf.Abs(pos.x - center.x) <= half.x && Mathf.Abs(pos.y - center.y) <= half.y) n++;
            }
            return n >= (requireAlive ? CountAlive() : Players.Count) && n > 0;
        }

        public int PlayersInArea(Vector2 center, Vector2 half, int colorSlot = -1)
        {
            int n = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (!p.alive || p.body == null) continue;
                if (colorSlot >= 0 && p.slot != colorSlot) continue;
                Vector3 pos = p.body.transform.position;
                if (Mathf.Abs(pos.x - center.x) <= half.x && Mathf.Abs(pos.y - center.y) <= half.y) n++;
            }
            return n;
        }

        public float TotalWeightInArea(Vector2 center, Vector2 half)
        {
            float w = 0f;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (!p.alive || p.body == null) continue;
                Vector3 pos = p.body.transform.position;
                if (Mathf.Abs(pos.x - center.x) <= half.x && Mathf.Abs(pos.y - center.y) <= half.y) w += 1f;
            }
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                Vector3 pos = b.transform.position;
                if (Mathf.Abs(pos.x - center.x) <= half.x + 0.4f && Mathf.Abs(pos.y - center.y) <= half.y + 0.4f) w += b.weight;
            }
            return w;
        }

        public List<CoopPlayer> Team { get { return Players; } }

        public void Teleport(CoopPlayer p, int portalId)
        {
            if (p == null || !p.alive || p.body == null || p.portalCooldown > 0f) return;
            CoopPortal origin = null;
            var all = _game != null && _game.ContentRoot != null
                ? _game.ContentRoot.GetComponentsInChildren<CoopPortal>(true)
                : new CoopPortal[0];
            for (int i = 0; i < all.Length; i++) if (all[i].id == portalId) origin = all[i];
            if (origin == null || origin.targetId < 0) return;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].id != origin.targetId) continue;
                p.body.TeleportTo(all[i].transform.position + Vector3.up * 1.2f);
                p.portalCooldown = 0.9f;
                if (p.local && _game != null && _game.UI != null) _game.UI.Flash(origin.portalColor, 0.22f, 0.25f);
                return;
            }
        }

        public void Teleport(ReboundPlayer body, int portalId)
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].body == body) { Teleport(Players[i], portalId); return; }
        }

        public float VelocityCongruence()
        {
            float sign = 0f;
            float min = 999f;
            int n = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (!p.alive || p.body == null) continue;
                float vx = p.body.Velocity.x;
                if (Mathf.Abs(vx) < 0.8f) return 0f;
                float s = Mathf.Sign(vx);
                if (sign == 0f) sign = s;
                if (s != sign) return 0f;
                min = Mathf.Min(min, Mathf.Abs(vx));
                n++;
            }
            return n > 0 ? min : 0f;
        }

        public bool AllPlayersGrounded(float maxDistance = 2f)
        {
            int n = 0;
            for (int i = 0; i < Players.Count; i++)
            {
                var p = Players[i];
                if (!p.alive || p.body == null) continue;
                if (p.body.NearPlatformBelow(maxDistance)) n++;
            }
            return n >= CountAlive() && n > 0;
        }

        void LateUpdate()
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].portalCooldown > 0f) Players[i].portalCooldown -= Time.deltaTime;
        }

        // ------------------------------------------------------------------ teardown

        public void EndRun()
        {
            if (NetClient.Instance != null) NetClient.Instance.Relayed -= HandleRelay;
            IsCoop = false;
            Begun = false;
            Players.Clear();
            LocalPlayers.Clear();
            PrimaryLocal = null;
            _mechanisms.Clear();
            _blocks.Clear();
            _byId.Clear();
            SplitScreenCamera.Reset();
        }

        public void SubmitRanking()
        {
            if (Mode == CoopMode.Client || Mode == CoopMode.Host)
            {
                if (NetClient.Instance != null)
                    NetClient.Instance.SubmitResult(LevelIndex, RunTime, OrbsCollected, Deaths, Players.Count);
            }
        }
    }
}

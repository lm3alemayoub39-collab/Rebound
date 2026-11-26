using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// Unity Netcode for GameObjects adapter. The host owns the room, the
    /// leaderboard and all authoritative gameplay state; clients talk to it
    /// through named custom messages. No external server process is required.
    /// </summary>
    public class NetClient : MonoBehaviour
    {
        const string Channel = "rebound";
        const string RankFile = "rebound_netcode_ranking.json";

        [Serializable]
        class RankStat
        {
            public string id;
            public string name;
            public int score;
            public int clears;
            public int runs;
            public int orbs;
            public int deaths;
            public float best;
            public List<int> levels = new List<int>();
        }

        [Serializable]
        class RankFileData { public List<RankStat> entries = new List<RankStat>(); }

        public static NetClient Instance { get; private set; }

        public string PlayerId { get; private set; }
        public string AccountId { get; private set; }
        public string PlayerName { get; set; }
        public string ServerAddress = "127.0.0.1";
        public int ServerPort = 7777;
        public string ServerName = "RE:BOUND HOST";
        public string LastError { get; private set; }
        public NetRoomInfo Room { get; private set; }

        public bool Connecting { get; private set; }
        public bool Connected { get { return _manager != null && (_manager.IsHost || _manager.IsClient || _manager.IsServer); } }
        public bool InRoom { get { return Room != null; } }
        public bool IsHost { get { return _manager != null && (_manager.IsHost || _manager.IsServer); } }

        public event Action RoomChanged;
        public event Action<string> Failed;
        public event Action<string> StatusChanged;
        public event Action<NetMessage> Relayed;
        public event Action<NetScore[]> LeaderboardReceived;
        public event Action<int> StartedLevel;

        NetworkManager _manager;
        UnityTransport _transport;
        bool _handlersRegistered;
        readonly Dictionary<ulong, NetPlayerInfo> _netMembers = new Dictionary<ulong, NetPlayerInfo>();
        readonly Dictionary<ulong, string> _netToId = new Dictionary<ulong, string>();
        readonly List<RankStat> _ranking = new List<RankStat>();

        string _roomCode = "";
        int _maxPlayers = 4;
        int _roomLevel;
        bool _roomStarted;
        string _pendingCode = "";
        Action<bool, string> _connectDone;

        // ------------------------------------------------------------------ boot

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            AccountId = Save.PlayerId;
            PlayerId = AccountId;
            PlayerName = Save.OnlineName;
            ServerAddress = Save.ServerAddress;
            SetupManager();
            LoadRanking();
        }

        void Start()
        {
            RegisterHandlers();
            var args = Environment.GetCommandLineArgs();
            string host = null;
            string join = null;
            string code = "";
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-reboundHost") host = args[i];
                else if (args[i] == "-reboundJoin" && i + 1 < args.Length) join = args[++i];
                else if (args[i] == "-reboundCode" && i + 1 < args.Length) code = args[++i];
                else if (args[i] == "-reboundName" && i + 1 < args.Length) PlayerName = args[++i];
                else if (args[i] == "-reboundId" && i + 1 < args.Length) AccountId = args[++i];
            }
            PlayerId = AccountId;
            if (host != null)
            {
                CreateRoom(4);
                int autoLevel = 0;
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-reboundLevel")
                    {
                        int level;
                        if (int.TryParse(args[i + 1], out level)) autoLevel = level;
                        break;
                    }
                StartCoroutine(AutoStart(autoLevel, 5f));
            }
            else if (join != null)
            {
                if (string.IsNullOrEmpty(code)) Connect(join, PlayerName, null);
                else
                {
                    ServerAddress = join;
                    JoinRoom(code);
                }
            }
        }

        IEnumerator AutoStart(int level, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (IsHost) StartLevel(level);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_manager != null)
            {
                _manager.OnClientConnectedCallback -= OnClientConnected;
                _manager.OnClientDisconnectCallback -= OnClientDisconnected;
                _manager.OnServerStarted -= OnServerStarted;
                if (_manager.CustomMessagingManager != null)
                    _manager.CustomMessagingManager.UnregisterNamedMessageHandler(Channel);
            }
        }

        void SetupManager()
        {
            _manager = NetworkManager.Singleton;
            if (_manager == null)
            {
                var go = new GameObject("NetcodeManager");
                _manager = go.AddComponent<NetworkManager>();
                _transport = go.AddComponent<UnityTransport>();
                _manager.NetworkConfig = new NetworkConfig
                {
                    NetworkTransport = _transport,
                    EnableSceneManagement = false,
                    ConnectionApproval = false,
                    TickRate = 30
                };
                DontDestroyOnLoad(go);
            }
            else
            {
                _transport = _manager.NetworkConfig.NetworkTransport as UnityTransport;
                if (_transport == null)
                {
                    _transport = _manager.gameObject.AddComponent<UnityTransport>();
                    _manager.NetworkConfig.NetworkTransport = _transport;
                }
                _manager.NetworkConfig.EnableSceneManagement = false;
                _manager.NetworkConfig.ConnectionApproval = false;
            }

            _manager.OnClientConnectedCallback += OnClientConnected;
            _manager.OnClientDisconnectCallback += OnClientDisconnected;
            _manager.OnServerStarted += OnServerStarted;
            RegisterHandlers();
        }

        void RegisterHandlers()
        {
            if (_handlersRegistered || _manager == null || _manager.CustomMessagingManager == null) return;
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(Channel, OnNamedMessage);
            _handlersRegistered = true;
        }

        void ApplyTransport()
        {
            string host = ServerAddress;
            int port = ServerPort;
            int colon = host.LastIndexOf(':');
            if (colon > 0 && colon < host.Length - 1)
            {
                int parsed;
                if (int.TryParse(host.Substring(colon + 1), out parsed)) { port = parsed; host = host.Substring(0, colon); }
            }
            ServerAddress = host;
            ServerPort = port;
            Save.ServerAddress = host + ":" + port;
            Save.Store();
            _transport.SetConnectionData(true, host, (ushort)port, "0.0.0.0");
        }

        // ------------------------------------------------------------------ public API

        public void Connect(string address, string playerName, Action<bool, string> done)
        {
            PlayerName = SanitizeName(playerName);
            Save.OnlineName = PlayerName;
            ServerAddress = string.IsNullOrEmpty(address) ? "127.0.0.1" : address;
            Save.ServerAddress = ServerAddress;
            Save.Store();
            _connectDone = done;
            _pendingCode = "";
            StartClientMode();
        }

        public void CreateRoom(int maxPlayers = 4)
        {
            _maxPlayers = Mathf.Clamp(maxPlayers, 2, 4);
            if (_manager.IsServer) { SetupHostRoom(); return; }
            RegisterHandlers();
            ApplyTransport();
            Connecting = true;
            StatusChanged?.Invoke("STARTING HOST …");
            if (!_manager.StartHost())
            {
                Connecting = false;
                Failed?.Invoke("Could not start host");
            }
            else StartCoroutine(HostRetry());
        }

        IEnumerator HostRetry()
        {
            yield return null;
            RegisterHandlers();
            if (IsHost && Room == null) SetupHostRoom();
        }

        public void JoinRandom()
        {
            _pendingCode = "";
            StartClientMode();
        }

        public void JoinRoom(string code)
        {
            _pendingCode = SanitizeName(code).ToUpperInvariant();
            StartClientMode();
        }

        void StartClientMode()
        {
            if (_manager.IsClient || _manager.IsHost) return;
            RegisterHandlers();
            ApplyTransport();
            Connecting = true;
            LastError = null;
            StatusChanged?.Invoke("CONNECTING TO " + ServerAddress + ":" + ServerPort + " …");
            if (!_manager.StartClient())
            {
                Connecting = false;
                Failed?.Invoke("Could not connect to " + ServerAddress);
            }
        }

        public void Disconnect()
        {
            if (_manager != null && _manager.IsListening) _manager.Shutdown();
            Room = null;
            Connecting = false;
            _netMembers.Clear();
            _netToId.Clear();
            RoomChanged?.Invoke();
        }

        public void LeaveRoom()
        {
            if (!IsHost && Connected) SendToHost(new NetMessage { t = NetTypes.Leave });
            Room = null;
            RoomChanged?.Invoke();
            Disconnect();
        }

        public void SetReady(bool ready)
        {
            if (IsHost)
            {
                var me = FindMember(PlayerId);
                if (me != null) me.ready = ready;
                BroadcastRoom();
            }
            else SendToHost(new NetMessage { t = NetTypes.Ready, ready = ready });
        }

        public void StartLevel(int level)
        {
            level = Mathf.Clamp(level, 0, Save.CoopLevelCount - 1);
            if (!IsHost) { Failed?.Invoke("Only the host can start a chamber"); return; }
            _roomLevel = level;
            _roomStarted = true;
            BroadcastRoom();
            SendToAll(new NetMessage { t = NetTypes.Started, level = level });
            StartedLevel?.Invoke(level);
        }

        public void RequestLeaderboard()
        {
            if (IsHost) LeaderboardReceived?.Invoke(BuildBoard());
            else SendToHost(new NetMessage { t = NetTypes.GetLeaderboard });
        }

        public void SubmitResult(int level, float time, int orbs, int deaths, int players)
        {
            var msg = new NetMessage
            {
                t = NetTypes.Submit,
                playerId = PlayerId,
                accountId = AccountId,
                level = level,
                time = time,
                orbs = orbs,
                deaths = deaths,
                playersCount = players
            };
            if (IsHost) HandleSubmit(PlayerId, PlayerName, msg);
            else SendToHost(msg);
        }

        public void SendRelay(NetMessage payload)
        {
            var msg = new NetMessage { t = NetTypes.Relay, from = PlayerId, payload = JsonUtility.ToJson(payload) };
            if (IsHost) SendToAll(msg);
            else SendToHost(msg);
        }

        public void Send(NetMessage msg)
        {
            if (IsHost) HandleMessage(_manager.LocalClientId, msg);
            else SendToHost(msg);
        }

        // ------------------------------------------------------------------ transport

        void SendToHost(NetMessage msg)
        {
            if (_manager == null || !_manager.IsClient || _manager.IsServer) return;
            SendTo(NetworkManager.ServerClientId, msg);
        }

        void SendToAll(NetMessage msg)
        {
            if (_manager == null || !_manager.IsServer) return;
            var ids = new List<ulong>();
            foreach (var id in _manager.ConnectedClientsIds)
                if (id != NetworkManager.ServerClientId) ids.Add(id);
            foreach (var id in ids) SendTo(id, msg);
        }

        void SendTo(ulong target, NetMessage msg)
        {
            if (_manager == null || !_manager.IsListening) return;
            string json = JsonUtility.ToJson(msg);
            using (var writer = new FastBufferWriter(Mathf.Max(1024, json.Length * 4), Allocator.Temp))
            {
                writer.WriteValueSafe(json);
                _manager.CustomMessagingManager.SendNamedMessage(Channel, target, writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        void OnNamedMessage(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out string json);
            var msg = JsonUtility.FromJson<NetMessage>(json);
            if (msg != null) HandleMessage(sender, msg);
        }

        // ------------------------------------------------------------------ message dispatch

        void HandleMessage(ulong sender, NetMessage msg)
        {
            if (IsHost) HandleHostMessage(sender, msg);
            else HandleClientMessage(msg);
        }

        void HandleClientMessage(NetMessage msg)
        {
            switch (msg.t)
            {
                case NetTypes.Welcome:
                    LastError = msg.ok ? null : msg.error;
                    if (msg.ok)
                    {
                        Room = msg.room;
                        ServerName = string.IsNullOrEmpty(msg.serverName) ? "RE:BOUND HOST" : msg.serverName;
                        StatusChanged?.Invoke("ONLINE · ROOM " + (Room != null ? Room.code : "—"));
                        Debug.Log("[ReboundNet] JOINED room " + (Room != null ? Room.code : "—") + " as " + PlayerName);
                        Connecting = false;
                        RoomChanged?.Invoke();
                        if (Room != null && Room.started) StartedLevel?.Invoke(Room.level);
                        if (_connectDone != null) { _connectDone(true, null); _connectDone = null; }
                    }
                    else
                    {
                        Connecting = false;
                        Failed?.Invoke(msg.error);
                        if (_connectDone != null) { _connectDone(false, msg.error); _connectDone = null; }
                    }
                    break;
                case NetTypes.Room:
                    Room = msg.room;
                    RoomChanged?.Invoke();
                    break;
                case NetTypes.Started:
                    StartedLevel?.Invoke(msg.level);
                    break;
                case NetTypes.Relay:
                    if (!string.IsNullOrEmpty(msg.payload))
                    {
                        var inner = JsonUtility.FromJson<NetMessage>(msg.payload);
                        if (inner != null) { inner.from = msg.from; Relayed?.Invoke(inner); }
                    }
                    break;
                case NetTypes.Leaderboard:
                    LeaderboardReceived?.Invoke(msg.board ?? new NetScore[0]);
                    break;
                case NetTypes.Submitted:
                    LastError = null;
                    Save.RankScore = msg.score;
                    Save.RankPosition = msg.rank;
                    Save.Store();
                    break;
                case NetTypes.Error:
                    Failed?.Invoke(msg.error);
                    break;
            }
        }

        void HandleHostMessage(ulong sender, NetMessage msg)
        {
            switch (msg.t)
            {
                case NetTypes.Hello:
                    {
                        if (_netMembers.Count >= _maxPlayers && !_netMembers.ContainsKey(sender))
                        {
                            SendTo(sender, new NetMessage { t = NetTypes.Welcome, ok = false, error = "Room is full" });
                            break;
                        }
                        if (!string.IsNullOrEmpty(_pendingCode) && msg.roomCode != _roomCode)
                        {
                            SendTo(sender, new NetMessage { t = NetTypes.Welcome, ok = false, error = "Wrong room code" });
                            break;
                        }
                        var info = new NetPlayerInfo
                        {
                            id = msg.playerId,
                            name = SanitizeName(msg.name),
                            color = msg.color,
                            skin = msg.skin,
                            trail = msg.trail,
                            ready = false,
                            host = false,
                            connected = true
                        };
                        _netMembers[sender] = info;
                        _netToId[sender] = info.id;
                        SendTo(sender, new NetMessage { t = NetTypes.Welcome, ok = true, room = BuildRoom(), serverName = ServerName });
                        BroadcastRoom();
                        break;
                    }
                case NetTypes.Ready:
                    {
                        var info = FindByNet(sender);
                        if (info != null) info.ready = msg.ready;
                        BroadcastRoom();
                        break;
                    }
                case NetTypes.Relay:
                    if (!string.IsNullOrEmpty(msg.payload))
                    {
                        var inner = JsonUtility.FromJson<NetMessage>(msg.payload);
                        if (inner != null)
                        {
                            inner.from = msg.from;
                            Relayed?.Invoke(inner);
                        }
                    }
                    break;
                case NetTypes.Submit:
                    HandleSubmit(msg.playerId, FindByNet(sender) != null ? FindByNet(sender).name : msg.name, msg);
                    break;
                case NetTypes.GetLeaderboard:
                    SendTo(sender, new NetMessage { t = NetTypes.Leaderboard, board = BuildBoard() });
                    break;
                case NetTypes.Leave:
                    if (sender != _manager.LocalClientId) _manager.DisconnectClient(sender, "Left room");
                    break;
            }
        }

        // ------------------------------------------------------------------ host room state

        void SetupHostRoom()
        {
            AssignSessionId(_manager.LocalClientId);
            _roomCode = GenerateCode();
            _roomStarted = false;
            _roomLevel = 0;
            _netMembers.Clear();
            _netToId.Clear();
            ulong local = _manager.LocalClientId;
            _netMembers[local] = new NetPlayerInfo
            {
                id = PlayerId, name = PlayerName, color = Save.BallColorIndex,
                skin = Save.BallSkin, trail = Save.BallTrail, host = true, connected = true
            };
            _netToId[local] = PlayerId;
            Connecting = false;
            StatusChanged?.Invoke("HOSTING · ROOM " + _roomCode);
            Debug.Log("[ReboundNet] HOST room " + _roomCode + " listening on " + ServerAddress + ":" + ServerPort);
            Room = BuildRoom();
            RoomChanged?.Invoke();
        }

        void AssignSessionId(ulong netId)
        {
            PlayerId = AccountId + "_" + netId;
        }

        void OnServerStarted()
        {
            RegisterHandlers();
            AssignSessionId(_manager.LocalClientId);
            if (IsHost && Room == null) SetupHostRoom();
        }

        void OnClientConnected(ulong id)
        {
            RegisterHandlers();
            if (IsHost && id != _manager.LocalClientId && !_netMembers.ContainsKey(id))
            {
                _netMembers[id] = new NetPlayerInfo
                {
                    id = "client" + id, name = "PLAYER", connected = true
                };
                _netToId[id] = "client" + id;
                Debug.Log("[ReboundNet] CLIENT connected netId=" + id);
                BroadcastRoom();
            }
            else if (!IsHost && id == _manager.LocalClientId)
            {
                AssignSessionId(id);
                SendToHost(new NetMessage
                {
                    t = NetTypes.Hello,
                    playerId = PlayerId,
                    accountId = AccountId,
                    name = PlayerName,
                    color = Save.BallColorIndex,
                    skin = Save.BallSkin,
                    trail = Save.BallTrail,
                    roomCode = _pendingCode
                });
            }
        }

        void OnClientDisconnected(ulong id)
        {
            if (IsHost)
            {
                _netMembers.Remove(id);
                _netToId.Remove(id);
                BroadcastRoom();
            }
            else if (id == NetworkManager.ServerClientId)
            {
                Room = null;
                Connecting = false;
                StatusChanged?.Invoke("OFFLINE · host disconnected");
                RoomChanged?.Invoke();
            }
        }

        NetPlayerInfo FindByNet(ulong id)
        {
            NetPlayerInfo info;
            return _netMembers.TryGetValue(id, out info) ? info : null;
        }

        NetPlayerInfo FindMember(string playerId)
        {
            foreach (var kv in _netMembers) if (kv.Value.id == playerId) return kv.Value;
            return null;
        }

        NetRoomInfo BuildRoom()
        {
            var list = new List<NetPlayerInfo>();
            foreach (var kv in _netMembers)
            {
                if (kv.Value.host) list.Insert(0, kv.Value);
                else list.Add(kv.Value);
            }
            return new NetRoomInfo
            {
                code = _roomCode,
                hostId = PlayerId,
                started = _roomStarted,
                level = _roomLevel,
                maxPlayers = _maxPlayers,
                players = list.ToArray()
            };
        }

        void BroadcastRoom()
        {
            if (!IsHost) return;
            Room = BuildRoom();
            SendToAll(new NetMessage { t = NetTypes.Room, room = Room });
            RoomChanged?.Invoke();
        }

        static string GenerateCode()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var sb = new StringBuilder(4);
            for (int i = 0; i < 4; i++) sb.Append(chars[UnityEngine.Random.Range(0, chars.Length)]);
            return sb.ToString();
        }

        // ------------------------------------------------------------------ ranking (host authority)

        void LoadRanking()
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, RankFile);
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<RankFileData>(File.ReadAllText(path));
                    if (data != null && data.entries != null) _ranking.AddRange(data.entries);
                }
            }
            catch (Exception e) { Debug.LogWarning("RE:BOUND · ranking load: " + e.Message); }
        }

        void SaveRanking()
        {
            try
            {
                var data = new RankFileData { entries = _ranking };
                File.WriteAllText(Path.Combine(Application.persistentDataPath, RankFile), JsonUtility.ToJson(data, true));
            }
            catch (Exception e) { Debug.LogWarning("RE:BOUND · ranking save: " + e.Message); }
        }

        void HandleSubmit(string playerId, string name, NetMessage msg)
        {
            if (msg.level < 0 || msg.level >= Save.CoopLevelCount) return;
            string account = string.IsNullOrEmpty(msg.accountId) ? playerId : msg.accountId;
            RankStat stat = null;
            for (int i = 0; i < _ranking.Count; i++) if (_ranking[i].id == account) { stat = _ranking[i]; break; }
            if (stat == null)
            {
                stat = new RankStat { id = account, name = SanitizeName(name) };
                _ranking.Add(stat);
            }
            stat.name = SanitizeName(name);
            stat.runs++;
            stat.orbs += Mathf.Max(0, msg.orbs);
            stat.deaths += Mathf.Max(0, msg.deaths);
            if (!stat.levels.Contains(msg.level)) stat.levels.Add(msg.level);
            stat.clears = stat.levels.Count;
            float time = Mathf.Max(0f, msg.time);
            if (time < stat.best || stat.best <= 0f) stat.best = time;
            stat.score = stat.clears * 1200 + stat.orbs * 25
                + Mathf.Max(0, 1200 - Mathf.RoundToInt(stat.best)) * 2
                - stat.deaths * 30 + (Mathf.Clamp(msg.playersCount, 1, 4) - 1) * 250;
            SaveRanking();

            var board = BuildBoard();
            int rank = 0;
            for (int i = 0; i < board.Length; i++) if (board[i].name == stat.name && board[i].score == stat.score) { rank = board[i].rank; break; }
            Debug.Log("[ReboundNet] RESULT " + stat.name + " chamber=" + msg.level + " score=" + stat.score + " rank=" + rank);
            SendTo(FindNetFor(playerId), new NetMessage
            {
                t = NetTypes.Submitted, score = stat.score, rank = rank, clears = stat.clears
            });
            if (account == AccountId)
            {
                Save.RankScore = stat.score;
                Save.RankPosition = rank;
                Save.Store();
            }
        }

        ulong FindNetFor(string playerId)
        {
            foreach (var kv in _netToId) if (kv.Value == playerId) return kv.Key;
            return _manager != null ? _manager.LocalClientId : 0UL;
        }

        NetScore[] BuildBoard()
        {
            var sorted = new List<RankStat>(_ranking);
            sorted.Sort((a, b) => b.score != a.score ? b.score.CompareTo(a.score) : a.best.CompareTo(b.best));
            int count = Mathf.Min(20, sorted.Count);
            var board = new NetScore[count];
            for (int i = 0; i < count; i++)
                board[i] = new NetScore
                {
                    rank = i + 1,
                    name = sorted[i].name,
                    score = sorted[i].score,
                    clears = sorted[i].clears,
                    best = sorted[i].best
                };
            return board;
        }

        // ------------------------------------------------------------------ helpers

        public static string SanitizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "PLAYER";
            name = name.Trim();
            if (name.Length > 16) name = name.Substring(0, 16);
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '_' || c == '-') sb.Append(c);
            }
            var clean = sb.ToString().Trim();
            return string.IsNullOrEmpty(clean) ? "PLAYER" : clean;
        }

        public static Color TeamColor(int slot)
        {
            switch (slot & 3)
            {
                case 0: return Art.Cyan;
                case 1: return Art.Pink;
                case 2: return Art.Green;
                default: return Art.Orange;
            }
        }

        public static string TeamColorName(int slot)
        {
            switch (slot & 3)
            {
                case 0: return "CYAN";
                case 1: return "PINK";
                case 2: return "LIME";
                default: return "SOLAR";
            }
        }
    }
}

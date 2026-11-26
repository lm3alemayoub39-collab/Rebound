using System;

namespace Rebound
{
    // ---------------------------------------------------------------------------
    // Wire format shared by the Unity client and the standalone ReboundServer.
    // Only public fields and simple types are used so Unity's JsonUtility and
    // System.Text.Json can both round-trip the same payloads.
    // ---------------------------------------------------------------------------

    [Serializable]
    public class NetPlayerInfo
    {
        public string id;
        public string name;
        public int color;
        public int skin;
        public int trail;
        public bool ready;
        public bool host;
        public bool connected;
    }

    [Serializable]
    public class NetRoomInfo
    {
        public string code;
        public string hostId;
        public bool started;
        public int level;
        public int maxPlayers;
        public NetPlayerInfo[] players;
    }

    [Serializable]
    public class NetBlockState
    {
        public int id;
        public float x;
        public float y;
        public float rot;
        public float vx;
        public float vy;
    }

    [Serializable]
    public class NetPlayerState
    {
        public string id;
        public float x;
        public float y;
        public float vx;
        public float vy;
        public bool alive;
    }

    [Serializable]
    public class NetMechanismState
    {
        public int id;
        public bool active;
        public float value;
    }

    [Serializable]
    public class NetScore
    {
        public int rank;
        public string name;
        public int score;
        public int clears;
        public float best;
    }

    [Serializable]
    public class NetMessage
    {
        // Envelope
        public string t;                 // message type
        public string playerId;
        public string accountId;
        public string name;
        public string roomCode;
        public string hostId;
        public string error;
        public bool ok;

        // Room / lobby
        public int maxPlayers;
        public int level;
        public int color;
        public int skin;
        public int trail;
        public bool ready;
        public bool host;
        public bool started;
        public NetRoomInfo room;
        public NetPlayerInfo[] players;

        // Gameplay relay / snapshots
        public string payload;           // opaque nested NetMessage for relay
        public string from;              // sender of a relayed payload
        public NetPlayerState[] states;
        public NetBlockState[] blocks;
        public NetMechanismState[] mechanisms;
        public float energy;
        public float value;
        public int checkpoint;
        public float x;
        public float y;
        public float vx;
        public float vy;
        public bool alive;
        public int portal;
        public int actor;
        public bool complete;
        public float time;
        public int orbs;
        public int deaths;
        public int playersCount;

        // Ranking
        public int score;
        public int rank;
        public int clears;
        public float best;
        public NetScore[] board;
        public string serverName;
    }

    public static class NetTypes
    {
        public const string Hello = "hello";
        public const string Welcome = "welcome";
        public const string Create = "create";
        public const string JoinRandom = "joinrandom";
        public const string Join = "join";
        public const string Leave = "leave";
        public const string Room = "room";
        public const string Ready = "ready";
        public const string Start = "start";
        public const string Started = "started";
        public const string Relay = "relay";
        public const string Submit = "submit";
        public const string Submitted = "submitted";
        public const string Leaderboard = "leaderboard";
        public const string GetLeaderboard = "getleaderboard";
        public const string Ping = "ping";
        public const string Pong = "pong";
        public const string Error = "error";
        public const string Left = "left";

        // Relayed gameplay messages
        public const string SceneReady = "sceneready";
        public const string Begin = "begin";
        public const string State = "state";
        public const string Snapshot = "snapshot";
        public const string Bounce = "bounce";
        public const string Died = "died";
        public const string Revive = "revive";
        public const string Portal = "portal";
        public const string Spend = "spend";
        public const string Complete = "complete";
        public const string Chat = "chat";
    }
}

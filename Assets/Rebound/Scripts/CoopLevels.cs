using UnityEngine;

namespace Rebound
{
    public class CoopLevelInfo
    {
        public string name;
        public string hint;
        public int world;
        public int minPlayers;
        public Color accent;
        public string mechanic;

        public CoopLevelInfo(string name, string hint, int world, int minPlayers, Color accent, string mechanic)
        {
            this.name = name;
            this.hint = hint;
            this.world = world;
            this.minPlayers = minPlayers;
            this.accent = accent;
            this.mechanic = mechanic;
        }
    }

    /// <summary>Authored catalogue for the 25 CO-OP CHAMBERS levels.</summary>
    public static class CoopLevels
    {
        public static readonly string[] WorldNames =
        {
            "COOPERATION", "SYNCHRONIZATION", "CONNECTION", "PHYSICS", "FINAL TRIAL"
        };

        public static readonly string[] WorldMechanics =
        {
            "SWITCHES & BRIDGES", "TIMING & BOUNCING", "PORTALS & LINKS", "BLOCKS & BALANCE", "ALL MECHANICS"
        };

        public static readonly Color[] WorldColors =
        {
            Art.Cyan, Art.Gold, Art.Purple, Art.Orange, Art.Magenta
        };

        public static readonly CoopLevelInfo[] All =
        {
            // WORLD 1 - COOPERATION
            new CoopLevelInfo("TEAM BRIDGE", "Hold the pad to extend the bridge. Swap roles on the far side.", 0, 2, Art.Cyan, "PRESSURE SWITCH"),
            new CoopLevelInfo("DOUBLE SWITCH", "Both players must hold a switch at the same time.", 0, 2, Art.Cyan, "SIMULTANEOUS SWITCH"),
            new CoopLevelInfo("CO-OP LIFT", "One holds the lower pad, the other rides. Use the top pad to bring the lift back.", 0, 2, Art.Ice, "CONTROLLED LIFT"),
            new CoopLevelInfo("WEIGHT OF TWO", "Both balls must rest on the plate to lock the bridge open.", 0, 2, Art.Blue, "WEIGHT PLATE"),
            new CoopLevelInfo("THE SACRIFICE", "One player holds the pad while the other crosses, then trade places.", 0, 2, Art.Cyan, "SACRIFICE PLATFORM"),

            // WORLD 2 - SYNCHRONIZATION
            new CoopLevelInfo("SYNC JUMP", "Bounce on both pads within a second to power the bridge.", 1, 2, Art.Gold, "SYNC BOUNCE"),
            new CoopLevelInfo("COLOR MATCH", "Cyan activates cyan, pink activates pink. Both gates must be open.", 1, 2, Art.Pink, "COLOR LOCK"),
            new CoopLevelInfo("ECHO BOUNCE", "Bounce on the two echo pads in quick succession.", 1, 2, Art.Gold, "ECHO TIMING"),
            new CoopLevelInfo("LINKED MOTION", "Run in the same direction together to slide the linked platform into place.", 1, 2, Art.Green, "LINKED MOVEMENT"),
            new CoopLevelInfo("RHYTHM GATE", "Two short-lived plates must be pressed within one heartbeat.", 1, 2, Art.Orange, "RHYTHM PLATE"),

            // WORLD 3 - CONNECTION
            new CoopLevelInfo("TWIN PORTALS", "One ball takes the portal to the far pad and opens the route.", 2, 2, Art.Purple, "LINKED PORTALS"),
            new CoopLevelInfo("PORTAL RELAY", "Chain two portals to reach the isolated switch rooms.", 2, 2, Art.Magenta, "PORTAL CHAIN"),
            new CoopLevelInfo("LINKED PLATFORMS", "Move as one to bring both halves of the bridge online.", 2, 2, Art.Purple, "SHARED MOTION"),
            new CoopLevelInfo("REMOTE BRIDGE", "Reach the remote pad by portal and build a path for your partner.", 2, 2, Art.Blue, "REMOTE SWITCH"),
            new CoopLevelInfo("SPLIT PATHS", "Each route opens the other route's gate. Meet at the exit.", 2, 4, Art.Purple, "CROSS ROUTES"),

            // WORLD 4 - PHYSICS
            new CoopLevelInfo("THE CUBE PUZZLE", "Push the cubes from opposite sides to build a staircase to the switch.", 3, 2, Art.Orange, "PUSH BLOCKS"),
            new CoopLevelInfo("THE BALANCE", "Stand on opposite ends of the seesaw to level it and extend the bridge.", 3, 2, Art.Green, "TILT PLATFORM"),
            new CoopLevelInfo("COUNTERWEIGHT", "A block and a ball together weigh enough for the heavy plate.", 3, 2, Art.Orange, "WEIGHT + BLOCK"),
            new CoopLevelInfo("PENDULUM PASS", "Time the moving platform past the pulsing hazards.", 3, 2, Art.Red, "MOVING PLATFORM"),
            new CoopLevelInfo("BLOCK BRIDGE", "Seat both cubes on their plates to finish the span.", 3, 2, Art.Orange, "BLOCK PLATES"),

            // WORLD 5 - FINAL TRIAL
            new CoopLevelInfo("RACE TOGETHER", "Separate lanes, shared switches. Help each other reach the finish.", 4, 2, Art.Magenta, "TEAM RACE"),
            new CoopLevelInfo("SHARED ENERGY", "One meter for the team. Spend air boosts wisely and collect orbs.", 4, 2, Art.Cyan, "SHARED ENERGY"),
            new CoopLevelInfo("LAUNCH CHAIN", "One ball becomes the launch pad for the other.", 4, 2, Art.Green, "PLAYER LAUNCH"),
            new CoopLevelInfo("SACRIFICE SYNC", "Hold the bridge while your partner times the final bounce.", 4, 2, Art.Gold, "HOLD + SYNC"),
            new CoopLevelInfo("FINAL TRIAL", "Every mechanic you have learned, one last chamber.", 4, 4, Art.Magenta, "ALL MECHANICS")
        };

        public static CoopLevelInfo Get(int index)
        {
            int i = Mathf.Clamp(index, 0, All.Length - 1);
            return All[i];
        }

        public static string SceneName(int index) { return "Coop_" + (index + 1).ToString("00"); }

        public static string DisplayName(int index)
        {
            var info = Get(index);
            return (index + 1).ToString("00") + "  " + info.name;
        }

        public static int WorldOf(int index) { return Get(index).world; }
    }
}

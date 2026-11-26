using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    public enum PlatformKind { Blue, Green, Orange, Red, Purple, White }

    public enum HazardKind { Spikes, LaserH, LaserV, LaserSpin, MovingBlock, Pulse, Boss }

    [System.Serializable]
    public class PlatformSpec
    {
        public Vector2 pos;
        public float width = 4f;
        public float angle;
        public PlatformKind kind = PlatformKind.Blue;
        public int dir = 1;
        public float bounceAngle = 60f;
        public Vector2 moveOffset;
        public float moveSpeed = 1f;
        public float movePhase;
    }

    [System.Serializable]
    public class OrbSpec
    {
        public Vector2 pos;
    }

    [System.Serializable]
    public class HazardSpec
    {
        public HazardKind kind;
        public Vector2 pos;
        public float width = 4f;
        public float height = 0.8f;
        public float range = 3f;
        public float speed = 1f;
        public float angle;
        public float period = 3f;
    }

    [System.Serializable]
    public class LevelSpec
    {
        public int index;
        public string name = "Level";
        public string subtitle = "";
        public string hint = "";
        public bool boss;
        public Color accent = Art.Cyan;
        public Vector2 spawn;
        public Vector2 goal;
        public float killY = -12f;
        public float length = 50f;
        public List<PlatformSpec> platforms = new List<PlatformSpec>();
        public List<OrbSpec> orbs = new List<OrbSpec>();
        public List<HazardSpec> hazards = new List<HazardSpec>();

        public int TotalOrbs { get { return orbs.Count; } }
    }

    public static class Levels
    {
        static LevelData _data;
        static List<LevelSpec> _all;

        public static List<LevelSpec> All
        {
            get
            {
                if (_all == null)
                {
                    _data = Resources.Load<LevelData>("LevelData");
                    _all = _data != null ? new List<LevelSpec>(_data.levels) : new List<LevelSpec>();
                }
                return _all;
            }
        }

        public static LevelSpec Get(int index)
        {
            var all = All;
            if (index < 0) index = 0;
            if (index >= all.Count) index = all.Count - 1;
            return all[index];
        }

        // ------------------------------------------------------------------ helpers
        static PlatformSpec P(LevelSpec l, float x, float y, float w, PlatformKind kind, float angle = 0f)
        {
            var p = new PlatformSpec { pos = new Vector2(x, y), width = w, kind = kind, angle = angle };
            l.platforms.Add(p);
            return p;
        }

        static PlatformSpec Purple(LevelSpec l, float x, float y, float w, float angleDeg)
        {
            var p = P(l, x, y, w, PlatformKind.Purple);
            p.bounceAngle = angleDeg;
            return p;
        }

        static PlatformSpec Mover(LevelSpec l, float x, float y, float w, Vector2 offset, float speed, float phase = 0f)
        {
            var p = P(l, x, y, w, PlatformKind.Blue);
            p.moveOffset = offset;
            p.moveSpeed = speed;
            p.movePhase = phase;
            return p;
        }

        static void Orb(LevelSpec l, float x, float y)
        {
            l.orbs.Add(new OrbSpec { pos = new Vector2(x, y) });
        }

        static void Spikes(LevelSpec l, float x, float y, float width)
        {
            l.hazards.Add(new HazardSpec { kind = HazardKind.Spikes, pos = new Vector2(x, y), width = width });
        }

        static void LaserH(LevelSpec l, float x, float y, float width, float range, float speed)
        {
            l.hazards.Add(new HazardSpec
            {
                kind = HazardKind.LaserH,
                pos = new Vector2(x, y),
                width = width,
                range = range,
                speed = speed
            });
        }

        static void LaserV(LevelSpec l, float x, float y, float height, float range, float speed)
        {
            l.hazards.Add(new HazardSpec
            {
                kind = HazardKind.LaserV,
                pos = new Vector2(x, y),
                height = height,
                range = range,
                speed = speed
            });
        }

        static void LaserSpin(LevelSpec l, float x, float y, float width, float speed)
        {
            l.hazards.Add(new HazardSpec
            {
                kind = HazardKind.LaserSpin,
                pos = new Vector2(x, y),
                width = width,
                speed = speed
            });
        }

        static void Pulse(LevelSpec l, float x, float y, float period = 3.2f, float range = 7f)
        {
            l.hazards.Add(new HazardSpec
            {
                kind = HazardKind.Pulse,
                pos = new Vector2(x, y),
                period = period,
                range = range
            });
        }

        static void BossHazard(LevelSpec l, float x, float y, float width)
        {
            l.hazards.Add(new HazardSpec { kind = HazardKind.Boss, pos = new Vector2(x, y), width = width, height = 2.5f });
        }

        static void Goal(LevelSpec l, float x, float y, float platformWidth = 10f)
        {
            float top = y + 0.275f;
            P(l, x, y, platformWidth, PlatformKind.Blue);
            l.goal = new Vector2(x, top + 1.5f);
            l.length = x + platformWidth * 0.5f + 10f;
        }

        // ------------------------------------------------------------------ level generation
        static List<LevelSpec> BuildAll()
        {
            var list = new List<LevelSpec>();
            string[] names = {
                "First Bounce","Higher","Momentum","Falling Apart","Boss: Guardian",
                "Freeze","Overdrive","Velocity","Skyline","Boss: Tempest",
                "Fracture","Pulse","Abyss","Mirage","Boss: Colossus",
                "Nexus","Echo","Vertex","Aurora","Boss: Omega"
            };
            Color[] accents = {
                Art.Cyan, Art.Green, Art.Orange, Art.Red, Art.Pink,
                Art.Ice, Art.Pink, Art.Cyan, Art.Blue, Art.Magenta,
                Art.Red, Art.Cyan, Art.Magenta, Art.Gold, Art.Orange,
                Art.Purple, Art.Ice, Art.Green, Art.Pink, Art.Red
            };
            int count = 20;
            for (int i = 0; i < count; i++)
            {
                bool boss = ((i + 1) % Save.BossEvery) == 0;
                var l = GenerateLevel(i, names[i], accents[i], boss);
                list.Add(l);
            }
            for (int i = 0; i < list.Count; i++) list[i].index = i;
            return list;
        }

        static LevelSpec GenerateLevel(int index, string name, Color accent, bool boss)
        {
            var l = new LevelSpec
            {
                name = name,
                subtitle = boss ? "BOSS FIGHT" : ("Sector " + (index + 1)),
                hint = boss ? "Survive the guardian · do not fall" : "A / D steer · SPACE bounce",
                accent = accent,
                boss = boss,
                spawn = new Vector2(3f, 1.2f),
                killY = -12f
            };

            var rng = new System.Random(index * 7919 + 42);
            float x = 0f;
            float y = -1.2f;
            int difficulty = index + 1;

            // Start platform
            P(l, x, y, 16f, PlatformKind.Blue);
            x += 12f;

            int sections = boss ? 8 : (10 + difficulty);
            for (int s = 0; s < sections; s++)
            {
                int type = rng.Next(6);
                if (boss && s == sections - 2) type = 5; // boss arena near end

                switch (type)
                {
                    case 0: // flat run with gaps
                        {
                            int gaps = 2 + rng.Next(2);
                            for (int g = 0; g < gaps; g++)
                            {
                                float pw = 15f + rng.Next(6);
                                P(l, x, y, pw, PlatformKind.Blue);
                                x += pw + 1.5f + rng.Next(2);
                                if (rng.Next(5) == 0) Spikes(l, x - 2f, y + 0.33f, 2f);
                            }
                            break;
                        }
                    case 1: // staircase up
                        {
                            int steps = 3 + rng.Next(2);
                            for (int st = 0; st < steps; st++)
                            {
                                float stepY = y + 2.0f + rng.Next(2);
                                float stepX = x + 6f + rng.Next(2);
                                PlatformKind kind = (rng.Next(5) == 0) ? PlatformKind.Green : PlatformKind.Blue;
                                P(l, stepX, stepY, 10f, kind);
                                x = stepX + 4f;
                                y = stepY;
                                Orb(l, stepX, stepY + 3f);
                            }
                            break;
                        }
                    case 2: // staircase down
                        {
                            int steps = 4 + rng.Next(3);
                            for (int st = 0; st < steps; st++)
                            {
                                float stepY = y - 2.0f - rng.Next(2);
                                if (stepY < -8f) stepY = -8f;
                                float stepX = x + 7f + rng.Next(4);
                                P(l, stepX, stepY, 8f, PlatformKind.Blue);
                                x = stepX + 5f;
                                y = stepY;
                            }
                            break;
                        }
                    case 3: // green launcher
                        {
                            P(l, x, y - 0.5f, 4f, PlatformKind.Green);
                            x += 6f;
                            float landY = y + 6f + rng.Next(4);
                            P(l, x, landY, 8f, PlatformKind.Blue);
                            x += 10f;
                            y = landY;
                            Orb(l, x - 4f, landY + 4f);
                            break;
                        }
                    case 4: // orange speed
                        {
                            P(l, x, y - 0.4f, 4f, PlatformKind.Orange);
                            x += 6f;
                            P(l, x, y, 12f, PlatformKind.Blue);
                            x += 14f;
                            if (rng.Next(2) == 0) Spikes(l, x - 6f, y + 0.33f, 3f);
                            break;
                        }
                    case 5: // boss arena
                        {
                            P(l, x, y, 14f, PlatformKind.Blue);
                            x += 8f;
                            BossHazard(l, x, y + 1.5f, 6f);
                            x += 12f;
                            P(l, x, y, 14f, PlatformKind.Blue);
                            x += 8f;
                            // moving platforms
                            Mover(l, x, y + 2f, 4f, new Vector2(0f, 3f), 1.2f, rng.Next(100) * 0.1f);
                            x += 8f;
                            P(l, x, y + 5f, 10f, PlatformKind.Blue);
                            x += 12f;
                            y = y + 5f;
                            break;
                        }
                }

                // occasionally add hazards (reduced frequency)
                if (!boss && difficulty > 5 && rng.Next(5) == 0)
                {
                    int hz = rng.Next(4);
                    if (hz == 0) Spikes(l, x - 4f, y + 0.33f, 3f);
                    else if (hz == 1) LaserV(l, x - 2f, y + 2f, 6f, 2.5f, 1.3f);
                    else if (hz == 2) Pulse(l, x, y + 1.5f, 3.2f, 6f);
                    else LaserH(l, x, y + 2.5f, 8f, 2f, 1.5f);
                }

                // occasionally add orbs
                if (rng.Next(2) == 0) Orb(l, x - 3f, y + 4f);
                if (rng.Next(3) == 0) Orb(l, x + 2f, y + 2f);

                // purple redirect in later levels
                if (difficulty > 5 && rng.Next(5) == 0)
                {
                    Purple(l, x + 2f, y + 0.5f, 4f, rng.Next(2) == 0 ? 55f : 125f);
                    x += 6f;
                    y += 3f;
                    P(l, x, y, 7f, PlatformKind.Blue);
                    x += 9f;
                }

                // white freeze in later levels
                if (difficulty > 4 && rng.Next(6) == 0)
                {
                    P(l, x, y + 0.5f, 4f, PlatformKind.White);
                    x += 6f;
                }

                // red platforms in later levels (reduced frequency)
                if (difficulty > 8 && rng.Next(8) == 0)
                {
                    P(l, x, y + 1f, 4.5f, PlatformKind.Red);
                    x += 6f;
                    P(l, x, y + 2.5f, 4.5f, PlatformKind.Red);
                    x += 6f;
                    P(l, x, y + 4f, 7f, PlatformKind.Blue);
                    x += 9f;
                    y += 4f;
                }
            }

            // Boss arena at end for boss levels
            if (boss)
            {
                P(l, x, y, 16f, PlatformKind.Blue);
                x += 10f;
                BossHazard(l, x, y + 1.5f, 8f);
                x += 14f;
                Mover(l, x, y + 1f, 4f, new Vector2(0f, 4f), 1.0f);
                x += 8f;
                P(l, x, y + 5f, 12f, PlatformKind.Blue);
                x += 8f;
                BossHazard(l, x, y + 1.5f, 8f);
                x += 14f;
                P(l, x, y, 16f, PlatformKind.Blue);
                x += 10f;
            }

            // Final approach + goal
            P(l, x, y, 12f, PlatformKind.Blue);
            x += 8f;
            Goal(l, x + 4f, y, 12f);

            l.killY = -14f;
            return l;
        }
    }
}

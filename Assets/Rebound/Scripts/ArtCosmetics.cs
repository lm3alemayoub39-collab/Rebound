using UnityEngine;

namespace Rebound
{
    /// <summary>Extra sprites for the customization and achievements screens.</summary>
    public static partial class Art
    {
        static Color Disk(Vector2 uv, float radius, System.Func<Vector2, Color> shade)
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            if (p.magnitude > radius) return Color.clear;
            return shade(p);
        }

        // ---------------- ball skins
        static Color Shade(Vector2 p, float r)
        {
            // sphere-like shading: bright highlight toward upper-left, dark rim
            float d = Mathf.Clamp01(p.magnitude / r);
            Vector2 light = new Vector2(-0.35f, 0.35f);
            float lambert = Mathf.Clamp01(Vector2.Dot(p.normalized, light.normalized) * 0.5f + 0.5f);
            float g = Mathf.Clamp01(0.30f + lambert * 0.70f - d * 0.28f);
            return new Color(g, g, g, 1f);
        }

        public static Sprite BallSolid => Make("ballsolid", 128, 128,
            uv => Disk(uv, 0.47f, p => Shade(p, 0.47f)));

        public static Sprite BallOutline => Make("balloutline", 128, 128,
            uv => Disk(uv, 0.47f, p => SolidAlpha(Mathf.Abs(p.magnitude - 0.44f) < 0.05f ? 1f : 0f)));

        public static Sprite BallDots => Make("balldots", 128, 128,
            uv => Disk(uv, 0.47f, p =>
            {
                float rings = Mathf.Abs(Mathf.Sin(p.x * 22f) * Mathf.Sin(p.y * 22f));
                return rings < 0.35f ? SolidAlpha(0.12f) : Shade(p, 0.47f);
            }));

        public static Sprite BallSoccer => Make("ballsoccer", 128, 128,
            uv => Disk(uv, 0.47f, p =>
            {
                float patch = Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y, p.x) * 5f));
                float d = Mathf.Abs(p.magnitude - 0.24f);
                return (d < 0.16f && patch > 0.5f) ? SolidAlpha(0.06f) : Shade(p, 0.47f);
            }));

        public static Sprite BallCracked => Make("ballcracked", 128, 128,
            uv => Disk(uv, 0.47f, p =>
            {
                float crack = Mathf.Min(Mathf.Abs(p.y - Mathf.Sin(p.x * 9f) * 0.10f),
                                        Mathf.Abs(p.x - Mathf.Sin(p.y * 7f) * 0.09f));
                return crack < 0.022f ? SolidAlpha(0.12f) : Shade(p, 0.47f);
            }));

        public static Sprite BallStripe => Make("ballstripe", 128, 128,
            uv => Disk(uv, 0.47f, p => Mathf.Sin(p.y * 22f) > 0.2f ? SolidAlpha(0.10f) : Shade(p, 0.47f)));

        public static Sprite BallRainbow => Make("ballrainbow", 128, 128,
            uv => Disk(uv, 0.47f, p =>
            {
                float h = (Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI) + 0.5f);
                var c = Color.HSVToRGB(h, 0.85f, 1f);
                return new Color(c.r, c.g, c.b, 1f);
            }));

        // ---------------- trail options
        public static Sprite TrailStreak => Make("trailstreak", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float d = 1f;
            for (int i = 0; i < 5; i++)
            {
                float o = i * 0.045f;
                d = Mathf.Min(d, SegDist(p, new Vector2(-0.42f, -0.18f + o), new Vector2(0.40f, 0.20f + o)) - 0.018f);
            }
            return SolidAlpha(Clamp01(0.5f - d * 90f));
        });

        public static Sprite TrailDots => Make("traildots", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float best = 0f;
            for (int i = 0; i < 9; i++)
            {
                float t = i / 9f;
                Vector2 c = new Vector2(-0.38f + t * 0.76f, -0.20f + t * 0.40f);
                best = Mathf.Max(best, Clamp01(0.5f - (p - c).magnitude * (40f - t * 20f)));
            }
            return SolidAlpha(best);
        });

        public static Sprite TrailSmoke => Make("trailsmoke", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float a = 0f;
            for (int i = 0; i < 7; i++)
            {
                float t = i / 7f;
                Vector2 c = new Vector2(-0.34f + t * 0.68f, Mathf.Sin(i * 2.1f) * 0.12f);
                a = Mathf.Max(a, Clamp01(0.5f - (p - c).magnitude * 14f) * 0.5f);
            }
            return SolidAlpha(a);
        });

        public static Sprite TrailComet => Make("trailcomet", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float d = Mathf.Min(
                SegDist(p, new Vector2(-0.40f, -0.24f), new Vector2(0.18f, 0.12f)),
                SegDist(p, new Vector2(-0.30f, -0.30f), new Vector2(0.24f, 0.16f))) - 0.035f;
            float head = Clamp01(0.5f - (p - new Vector2(0.30f, 0.20f)).magnitude * 22f);
            return SolidAlpha(Mathf.Max(Clamp01(0.5f - d * 70f) * 0.7f, head));
        });

        public static Sprite TrailOrbit => Make("trailorbit", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float ring = Mathf.Abs((new Vector2(p.x * 1.9f, p.y)).magnitude - 0.30f) - 0.028f;
            float a = Clamp01(0.5f - ring * 90f);
            a = Mathf.Max(a, Clamp01(0.5f - (p - new Vector2(0.30f, 0f)).magnitude * 26f));
            return SolidAlpha(a);
        });

        public static Sprite TrailSparkle => Make("trailsparkle", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float best = 0f;
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f;
                Vector2 c = new Vector2(-0.32f + t * 0.64f, -0.16f + t * 0.32f + Mathf.Sin(i * 3f) * 0.08f);
                float s = 0.06f - t * 0.03f;
                float d = Mathf.Max(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - s;
                best = Mathf.Max(best, Clamp01(0.5f - d * 80f));
            }
            return SolidAlpha(best);
        });

        // ---------------- particle options
        public static Sprite PartSquare => Make("partsquares", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float a = 0f;
            int[] px = { -30, 0, 30, -30, 30, -30, 0, 30 };
            int[] py = { -30, -30, -30, 0, 0, 30, 30, 30 };
            for (int i = 0; i < px.Length; i++)
            {
                Vector2 c = new Vector2(px[i] / 100f, py[i] / 100f);
                float d = Mathf.Max(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - 0.055f;
                a = Mathf.Max(a, Clamp01(0.5f - d * 90f));
            }
            return SolidAlpha(a);
        });

        public static Sprite PartSparkle => Make("partsparkle", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float a = 0f;
            Vector2[] pts = { new Vector2(-0.24f, 0.20f), new Vector2(0.22f, 0.24f), new Vector2(-0.18f, -0.22f), new Vector2(0.24f, -0.18f) };
            foreach (var c in pts)
            {
                float d = Mathf.Min(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - 0.045f;
                a = Mathf.Max(a, Clamp01(0.5f - d * 90f));
            }
            return SolidAlpha(a);
        });

        public static Sprite PartRings => Make("partrings", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            Vector2[] pts = { new Vector2(-0.20f, 0.18f), new Vector2(0.18f, 0.22f), new Vector2(-0.16f, -0.22f) };
            float a = 0f;
            foreach (var c in pts)
                a = Mathf.Max(a, Clamp01(0.5f - (Mathf.Abs((p - c).magnitude - 0.075f)) * 90f));
            return SolidAlpha(a);
        });

        public static Sprite PartTriangle => Make("parttriangles", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            Vector2[] pts = { new Vector2(-0.20f, 0.16f), new Vector2(0.20f, 0.18f), new Vector2(-0.18f, -0.20f), new Vector2(0.22f, -0.16f) };
            float a = 0f;
            foreach (var c in pts)
                a = Mathf.Max(a, TriAlpha(p, c, c + new Vector2(0f, 0.075f), c + new Vector2(0.070f, -0.045f)));
            return SolidAlpha(a);
        });

        public static Sprite PartPlus => Make("partpluses", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            Vector2[] pts = { new Vector2(-0.22f, 0.18f), new Vector2(0.20f, 0.20f), new Vector2(-0.18f, -0.20f), new Vector2(0.22f, -0.18f) };
            float a = 0f;
            foreach (var c in pts)
                a = Mathf.Max(a, Clamp01(0.5f - (Mathf.Min(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - 0.045f) * 90f));
            return SolidAlpha(a);
        });

        public static Sprite PartHex => Make("parthexes", 128, 128, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            Vector2[] pts = { new Vector2(-0.20f, 0.18f), new Vector2(0.20f, 0.20f), new Vector2(-0.18f, -0.20f), new Vector2(0.22f, -0.18f) };
            float a = 0f;
            foreach (var c in pts)
            {
                float r = (p - c).magnitude;
                float h = Mathf.Max(Mathf.Abs(p.x - c.x) * 0.87f + Mathf.Abs(p.y - c.y) * 0.5f, Mathf.Abs(p.y - c.y)) - 0.08f;
                a = Mathf.Max(a, Clamp01(0.5f - h * 90f));
            }
            return SolidAlpha(a);
        });

        // ---------------- extra icons
        public static Sprite TrailIcon => Make("trailicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float d = 1f;
            for (int i = 0; i < 3; i++)
            {
                float y = -0.28f + i * 0.28f;
                d = Mathf.Min(d, SegDist(p, new Vector2(-0.38f, y), new Vector2(0.28f, y + 0.10f)) - 0.05f);
            }
            return SolidAlpha(Clamp01(0.5f - d * 96f));
        });

        public static Sprite ParticleIcon => Make("particleicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float best = 0f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Vector2 c = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.28f;
                best = Mathf.Max(best, Clamp01(0.5f - (p - c).magnitude * 22f));
            }
            best = Mathf.Max(best, Clamp01(0.5f - p.magnitude * 26f));
            return SolidAlpha(best);
        });

        public static Sprite PaletteIcon => Make("paletteicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float d = SdRoundRect(p + new Vector2(0.04f, 0.04f), new Vector2(0.40f, 0.38f), 0.36f);
            float holeD = p.magnitude - 0.12f;
            float a = Clamp01(0.5f - d * 40f);
            if (holeD < 0f) a = 0f;
            return SolidAlpha(a);
        });

        // ---------------- achievement icons
        public static Sprite FastForwardIcon => Make("fastforwardicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float a = TriAlpha(p, new Vector2(-0.36f, -0.30f), new Vector2(0.02f, 0f), new Vector2(-0.36f, 0.30f));
            a = Mathf.Max(a, TriAlpha(p, new Vector2(0.04f, -0.30f), new Vector2(0.40f, 0f), new Vector2(0.04f, 0.30f)));
            return SolidAlpha(a);
        });

        public static Sprite CrownIcon => Make("crownicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float a = 0f;
            a = Mathf.Max(a, TriAlpha(p, new Vector2(-0.42f, 0.26f), new Vector2(-0.26f, -0.06f), new Vector2(-0.08f, 0.18f)));
            a = Mathf.Max(a, TriAlpha(p, new Vector2(-0.08f, 0.18f), new Vector2(0f, 0.38f), new Vector2(0.08f, 0.18f)));
            a = Mathf.Max(a, TriAlpha(p, new Vector2(0.08f, 0.18f), new Vector2(0.26f, -0.06f), new Vector2(0.42f, 0.26f)));
            a = Mathf.Max(a, Clamp01(0.5f - (Mathf.Abs(p.y + 0.22f) - 0.055f) * 60f) * Clamp01((0.36f - Mathf.Abs(p.x)) * 30f));
            return SolidAlpha(a);
        });

        public static Sprite FlagIcon => Make("flagicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            if (p.x < -0.32f || p.x > 0.34f || p.y < -0.34f || p.y > 0.34f) return Color.clear;
            int c = Mathf.FloorToInt((p.x + 0.32f) / 0.11f) + Mathf.FloorToInt((p.y + 0.34f) / 0.11f);
            return SolidAlpha(c % 2 == 0 ? 1f : 0.03f);
        });

        public static Sprite StopwatchIcon => Make("stopwatchicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float ring = Mathf.Abs(p.magnitude - 0.34f) - 0.05f;
            float a = Clamp01(0.5f - ring * 96f);
            float hand = Mathf.Min(SegDist(p, Vector2.zero, new Vector2(0f, 0.24f)),
                                   SegDist(p, Vector2.zero, new Vector2(0.16f, 0.06f))) - 0.04f;
            a = Mathf.Max(a, Clamp01(0.5f - hand * 96f));
            return SolidAlpha(a);
        });

        public static Sprite CrosshairIcon => Make("crosshairicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float ring = Mathf.Abs(p.magnitude - 0.32f) - 0.035f;
            float a = Clamp01(0.5f - ring * 96f);
            float cross = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)) - 0.028f;
            float span = Clamp01((0.46f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 40f);
            a = Mathf.Max(a, Clamp01(0.5f - cross * 96f) * span);
            return SolidAlpha(a);
        });

        public static Sprite RocketIcon => Make("rocketicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float body = TriAlpha(p, new Vector2(-0.16f, -0.20f), new Vector2(0f, 0.44f), new Vector2(0.16f, -0.20f));
            float fin = TriAlpha(p, new Vector2(-0.16f, -0.10f), new Vector2(-0.34f, -0.34f), new Vector2(-0.10f, -0.28f));
            fin = Mathf.Max(fin, TriAlpha(p, new Vector2(0.16f, -0.10f), new Vector2(0.34f, -0.34f), new Vector2(0.10f, -0.28f)));
            return SolidAlpha(Mathf.Max(body, fin));
        });

        public static Sprite GlobeIcon => Make("globeicon", 96, 96, uv =>
        {
            Vector2 p = uv - new Vector2(0.5f, 0.5f);
            float r = p.magnitude;
            if (r > 0.44f) return Color.clear;
            float edge = Clamp01((0.44f - r) * 30f) * Clamp01((r - 0.39f) * 30f + 0.5f);
            float meridian = Clamp01(0.5f - (Mathf.Abs(p.x) - 0.012f) * 80f) * Clamp01((0.40f - Mathf.Abs(p.y)) * 20f);
            float lat = Clamp01(0.5f - (Mathf.Abs(p.y) - 0.012f) * 80f) * Clamp01((0.40f - Mathf.Abs(p.x)) * 20f);
            return SolidAlpha(Mathf.Max(edge, Mathf.Max(meridian, lat)));
        });
    }
}

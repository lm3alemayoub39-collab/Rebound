using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// Procedural art factory. Every sprite, texture and material in the game is generated at
    /// runtime so the project stays self contained (no external art dependency).
    /// </summary>
    public static partial class Art
    {
        public static readonly Color Bg = Hex("#04050E");
        public static readonly Color BgDeep = Hex("#02030A");
        public static readonly Color Panel = Hex("#0A0E24");
        public static readonly Color Cyan = Hex("#25E7FF");
        public static readonly Color Ice = Hex("#9FF8FF");
        public static readonly Color Blue = Hex("#2E6BFF");
        public static readonly Color PlatformBlue = Hex("#3D7DFF");
        public static readonly Color Pink = Hex("#FF2E97");
        public static readonly Color Magenta = Hex("#C13CFF");
        public static readonly Color Green = Hex("#3DFF62");
        public static readonly Color Orange = Hex("#FF9A1F");
        public static readonly Color Red = Hex("#FF2D45");
        public static readonly Color Purple = Hex("#B44BFF");
        public static readonly Color White = Hex("#FFFFFF");
        public static readonly Color Dim = Hex("#8FA2CC");
        public static readonly Color Gold = Hex("#FFD34D");

        public static Font UIFont;

        /// <summary>Set by the asset baker so sprites are generated, not loaded.</summary>
        public static bool BakeMode;

        public static void ClearCache() { Cache.Clear(); }

        static Material _spriteMat;
        static Material _additiveMat;
        static Texture2D _whiteTex;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        static bool _ready;

        public static Material SpriteMaterial
        {
            get { Init(); return _spriteMat; }
        }

        public static Material AdditiveMaterial
        {
            get { Init(); return _additiveMat; }
        }

        public static Texture2D WhiteTexture
        {
            get { Init(); return _whiteTex; }
        }

        public static void Init()
        {
            if (_ready && _spriteMat != null && _whiteTex != null) return;
            _ready = true;

            _spriteMat = Resources.Load<Material>("ReboundArt/SpriteMat");
            _additiveMat = Resources.Load<Material>("ReboundArt/AdditiveMat");
            var white = Resources.Load<Sprite>("ReboundArt/white");
            _whiteTex = white != null ? white.texture : Texture2D.whiteTexture;

            try
            {
                UIFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch { }
            if (UIFont == null)
            {
                try { UIFont = Font.CreateDynamicFontFromOSFont("Arial", 32); }
                catch { }
            }
            if (UIFont == null) UIFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 32);
        }

        // ------------------------------------------------------------------ colors

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (hex[0] == '#') hex = hex.Substring(1);
            if (hex.Length == 6) hex += "FF";
            byte r = Convert.ToByte(hex.Substring(0, 2), 16);
            byte g = Convert.ToByte(hex.Substring(2, 2), 16);
            byte b = Convert.ToByte(hex.Substring(4, 2), 16);
            byte a = Convert.ToByte(hex.Substring(6, 2), 16);
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }

        public static Color A(this Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        public static Color Bright(this Color c, float mul)
        {
            return new Color(c.r * mul, c.g * mul, c.b * mul, c.a);
        }

        public static Color PlatformColor(PlatformKind kind)
        {
            switch (kind)
            {
                case PlatformKind.Green: return Green;
                case PlatformKind.Orange: return Orange;
                case PlatformKind.Red: return Red;
                case PlatformKind.Purple: return Purple;
                case PlatformKind.White: return White;
                default: return PlatformBlue;
            }
        }

        public static Color PlatformGlow(PlatformKind kind)
        {
            switch (kind)
            {
                case PlatformKind.Green: return Green;
                case PlatformKind.Orange: return Orange;
                case PlatformKind.Red: return Red;
                case PlatformKind.Purple: return Magenta;
                case PlatformKind.White: return Ice;
                default: return PlatformBlue;
            }
        }

        // ------------------------------------------------------------------ sprite core

        static Sprite Make(string key, int w, int h, Func<Vector2, Color> pixel, Vector4 border = default(Vector4), float ppu = 0f)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;

            if (!BakeMode)
            {
                var sprite = Resources.Load<Sprite>("ReboundArt/" + key);
                if (sprite == null) Debug.LogWarning("RE:BOUND · Missing baked sprite: " + key);
                Cache[key] = sprite;
                return sprite;
            }

            // Bake path: generate the texture from its pixel function so the
            // editor writer can encode it to PNG.
            if (ppu <= 0f) ppu = Mathf.Max(w, h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = key
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var uv = new Vector2((x + 0.5f) / w, (y + 0.5f) / h);
                    px[y * w + x] = pixel(uv);
                }
            tex.SetPixels32(px);
            tex.Apply();

            var baked = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0,
                SpriteMeshType.FullRect, border);
            baked.name = key;
            Cache[key] = baked;
            return baked;
        }

        static float Clamp01(float v) { return v < 0f ? 0f : (v > 1f ? 1f : v); }

        static float SdRoundRect(Vector2 p, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - half.x + radius, Mathf.Abs(p.y) - half.y + radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        static float SdBevel(Vector2 p, Vector2 half, float cut)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            float d1 = q.x - half.x;
            float d2 = q.y - half.y;
            float d3 = (q.x + q.y - (half.x + half.y - cut)) * 0.70710678f;
            return Mathf.Max(Mathf.Max(d1, d2), d3);
        }

        static Color SolidAlpha(float alpha)
        {
            return new Color(1f, 1f, 1f, Clamp01(alpha));
        }

        // ------------------------------------------------------------------ world sprites

        public static Sprite WhiteSprite
        {
            get { return Make("white", 4, 4, _ => Color.white); }
        }

        public static Sprite Circle
        {
            get
            {
                return Make("circle", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = p.magnitude - 0.5f;
                    return SolidAlpha(Clamp01(0.5f - d * 128f));
                });
            }
        }

        public static Sprite Glow
        {
            get
            {
                return Make("glow", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = Clamp01(p.magnitude * 2f);
                    float a = Mathf.Pow(1f - r, 2.6f);
                    a = a * 0.95f;
                    return SolidAlpha(a);
                });
            }
        }

        public static Sprite Ring
        {
            get
            {
                return Make("ring", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude * 2f;
                    float d = Mathf.Abs(r - 0.78f) - 0.055f;
                    return SolidAlpha(Clamp01(0.5f - d * 64f));
                });
            }
        }

        public static Sprite Vignette
        {
            get
            {
                return Make("vignette", 256, 256, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude * 2f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.35f) / 0.85f));
                    return new Color(0f, 0f, 0f, a * 0.85f);
                });
            }
        }

        public static Sprite SoftRing
        {
            get
            {
                return Make("softring", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude * 2f;
                    float d = Mathf.Abs(r - 0.72f) - 0.10f;
                    float a = Clamp01(0.5f - d * 24f);
                    return SolidAlpha(a * 0.85f);
                });
            }
        }

        public static Sprite Triangle
        {
            get
            {
                return Make("triangle", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float yTop = 0.5f;
                    float yBot = -0.46f;
                    float t = (p.y - yTop) / (yBot - yTop);
                    if (t < 0f || t > 1f) return SolidAlpha(0f);
                    float half = t * 0.5f;
                    float d = Mathf.Abs(p.x) - half;
                    float a = Clamp01(0.5f - d * 96f);
                    a *= Clamp01(0.5f + (yTop - p.y) * 96f);
                    a *= Clamp01(0.5f + (p.y - yBot) * 96f);
                    return SolidAlpha(a);
                });
            }
        }

        public static Sprite Diamond
        {
            get
            {
                return Make("diamond", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = Mathf.Abs(p.x) + Mathf.Abs(p.y) - 0.5f;
                    return SolidAlpha(Clamp01(0.5f - d * 70f));
                });
            }
        }

        public static Sprite Spark
        {            get
            {
                return Make("spark", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
                    float d1 = ax / 0.5f + ay / 0.10f - 1f;
                    float d2 = ax / 0.10f + ay / 0.5f - 1f;
                    float d = Mathf.Min(d1, d2);
                    return SolidAlpha(Clamp01(0.5f - d * 45f));
                });
            }
        }

        public static Sprite RoundedFill
        {
            get
            {
                return Make("rfill", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.16f);
                    return SolidAlpha(Clamp01(1f - d * 64f));
                }, new Vector4(18, 18, 18, 18), 100f);
            }
        }

        public static Sprite RoundedOutline
        {
            get
            {
                return Make("rline", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.16f);
                    float bd = Mathf.Abs(d + 0.025f) - 0.025f;
                    return SolidAlpha(Clamp01(0.5f - bd * 64f));
                }, new Vector4(18, 18, 18, 18), 100f);
            }
        }

        public static Sprite RoundedEdge
        {
            get
            {
                return Make("redge", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.16f);
                    float bd = Mathf.Abs(d + 0.032f) - 0.032f;
                    return SolidAlpha(Clamp01(0.5f - bd * 64f));
                }, new Vector4(18, 18, 18, 18), 100f);
            }
        }

        public static Sprite RoundedGlow
        {
            get
            {
                return Make("rglow", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.14f);
                    float a = Mathf.Pow(Clamp01(1f - Mathf.Max(d, 0f) / 0.20f), 2.3f) * 0.95f;
                    return SolidAlpha(a);
                }, new Vector4(36, 36, 36, 36), 100f);
            }
        }

        // ------------------------------------------------------------------ chamfered UI frames

        public static Sprite FrameFill
        {
            get
            {
                return Make("framefill", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.145f);
                    return SolidAlpha(Clamp01(0.5f - d * 128f));
                }, new Vector4(32, 32, 32, 32), 100f);
            }
        }

        public static Sprite FrameOutline
        {
            get
            {
                return Make("frameoutline", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.145f);
                    float bd = Mathf.Abs(d + 0.014f) - 0.014f;
                    return SolidAlpha(Clamp01(0.5f - bd * 128f));
                }, new Vector4(32, 32, 32, 32), 100f);
            }
        }

        public static Sprite FrameGlow
        {
            get
            {
                return Make("frameglow", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.145f);
                    float a = Mathf.Pow(Clamp01(1f - Mathf.Max(d, 0f) / 0.14f), 2.2f) * 0.95f;
                    return SolidAlpha(a);
                }, new Vector4(38, 38, 38, 38), 100f);
            }
        }

        public static Sprite KeyFill
        {
            get
            {
                return Make("keyfill", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.24f);
                    return SolidAlpha(Clamp01(0.5f - d * 64f));
                }, new Vector4(12, 12, 12, 12), 100f);
            }
        }

        public static Sprite KeyOutline
        {
            get
            {
                return Make("keyoutline", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdRoundRect(p, new Vector2(0.5f, 0.5f), 0.24f);
                    float bd = Mathf.Abs(d + 0.020f) - 0.020f;
                    return SolidAlpha(Clamp01(0.5f - bd * 64f));
                }, new Vector4(12, 12, 12, 12), 100f);
            }
        }

        // Long capsule used for the progress track. Horizontal borders preserve
        // the chamfered caps while the middle stretches.
        public static Sprite BarFill
        {
            get
            {
                return Make("barfill", 256, 32, uv =>
                {
                    float px = uv.x * 256f, py = uv.y * 32f;
                    float cx = Mathf.Clamp(px, 16f, 240f);
                    // Chamfered ends: 45° corner cuts of `cut` units.
                    float d = SdBevel(new Vector2(Mathf.Abs(px - 128f), Mathf.Abs(py - 16f)), new Vector2(112f, 16f), 8f);
                    return SolidAlpha(Clamp01(1f - d * 0.0625f));
                }, new Vector4(16, 0, 16, 0), 100f);
            }
        }

        public static Sprite BarOutline
        {
            get
            {
                return Make("baroutline", 256, 32, uv =>
                {
                    float px = uv.x * 256f, py = uv.y * 32f;
                    float cx = Mathf.Clamp(px, 16f, 240f);
                    // Chamfered ends: 45° corner cuts of `cut` units.
                    float d = SdBevel(new Vector2(Mathf.Abs(px - 128f), Mathf.Abs(py - 16f)), new Vector2(112f, 16f), 8f);
                    float bd = Mathf.Abs(d) - 1.6f;
                    return SolidAlpha(Clamp01(0.5f - bd * 4f));
                }, new Vector4(16, 0, 16, 0), 100f);
            }
        }

        public static Sprite SlashStripes
        {
            get
            {
                return Make("slashstripes", 256, 48, uv =>
                {
                    float px = uv.x * 256f, py = uv.y * 48f;
                    float sx = px + (py - 24f) * 0.58f;
                    float t = Mathf.Repeat(sx, 44f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(t - 11f) / 11f);
                    return SolidAlpha(a);
                }, default(Vector4), 100f);
            }
        }

        public static Sprite BevelFill
        {
            get
            {
                return Make("bfill", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.17f);
                    return SolidAlpha(Clamp01(0.5f - d * 64f));
                }, new Vector4(16, 16, 16, 16), 100f);
            }
        }

        public static Sprite BevelOutline
        {
            get
            {
                return Make("bline", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.17f);
                    float bd = Mathf.Abs(d + 0.022f) - 0.022f;
                    return SolidAlpha(Clamp01(0.5f - bd * 64f));
                }, new Vector4(16, 16, 16, 16), 100f);
            }
        }

        public static Sprite BevelGlow
        {
            get
            {
                return Make("bglow", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdBevel(p, new Vector2(0.5f, 0.5f), 0.14f);
                    float a = Mathf.Pow(Clamp01(1f - Mathf.Max(d, 0f) / 0.20f), 2.4f) * 0.9f;
                    return SolidAlpha(a);
                }, new Vector4(38, 38, 38, 38), 100f);
            }
        }

        public static Sprite Hexagon
        {
            get
            {
                return Make("hexagon", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdHexagon(p, 0.45f);
                    return SolidAlpha(Clamp01(0.5f - d * 80f));
                }, default(Vector4), 100f);
            }
        }

        public static Sprite HexagonOutline
        {
            get
            {
                return Make("hexoutline", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = SdHexagon(p, 0.45f);
                    float bd = Mathf.Abs(d - 0.015f) - 0.015f;
                    return SolidAlpha(Clamp01(0.5f - bd * 80f));
                }, default(Vector4), 100f);
            }
        }

        static float SdHexagon(Vector2 p, float r)
        {
            p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
            return Mathf.Max((p.x * 0.866025f + p.y) - r, p.y - r * 0.5f);
        }

        public static Sprite Grid
        {
            get
            {
                return Make("grid", 64, 64, uv =>
                {
                    float x = uv.x * 64f, y = uv.y * 64f;
                    float line = (x < 1f || y < 1f) ? 0.85f : 0f;
                    if (x % 16f < 0.9f || y % 16f < 0.9f) line = Mathf.Max(line, 0.30f);
                    return SolidAlpha(line);
                }, default(Vector4), 64f);
            }
        }

        public static Sprite Gear
        {
            get
            {
                return Make("gear", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude * 2f;
                    float a = Mathf.Atan2(p.y, p.x);
                    bool body = r < 0.80f;
                    bool teeth = r < 0.97f && Mathf.Cos(a * 10f) > 0.25f;
                    bool hole = r < 0.31f;
                    bool fill = (body || teeth) && !hole;
                    if (!fill) return SolidAlpha(0f);
                    float edge = 1f;
                    if (r > 0.74f) edge = Clamp01((0.80f - r) * 30f + 0.5f);
                    if (teeth && r > 0.80f) edge = Clamp01((0.97f - r) * 40f + 0.5f);
                    if (r < 0.37f) edge *= Clamp01((r - 0.31f) * 40f + 0.5f);
                    return SolidAlpha(edge);
                });
            }
        }

        public static Sprite GearOutline
        {
            get
            {
                return Make("gearline", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude * 2f;
                    float a = Mathf.Atan2(p.y, p.x);
                    bool body = r < 0.80f;
                    bool teeth = r < 0.97f && Mathf.Cos(a * 10f) > 0.25f;
                    bool hole = r < 0.31f;
                    bool fill = (body || teeth) && !hole;
                    if (!fill) return SolidAlpha(0f);
                    bool inner = (r < 0.745f && r > 0.37f);
                    if (inner) return SolidAlpha(0f);
                    return SolidAlpha(1f);
                });
            }
        }

        public static Sprite PlayIcon
        {
            get
            {
                return Make("playicon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float half = Mathf.Clamp01((0.46f - p.x) / 0.92f) * 0.46f;
                    float d = Mathf.Abs(p.y) - half;
                    float a = Clamp01(0.5f - d * 96f);
                    a *= Clamp01(0.5f + (0.46f - p.x) * 96f);
                    a *= Clamp01(0.5f + (p.x + 0.46f) * 96f);
                    return SolidAlpha(a);
                });
            }
        }

        public static Sprite GridIcon
        {
            get
            {
                return Make("gridicon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float best = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = (i % 2 == 0) ? -0.21f : 0.21f;
                        float sy = (i < 2) ? 0.21f : -0.21f;
                        Vector2 q = p - new Vector2(sx, sy);
                        float d = SdRoundRect(q, new Vector2(0.16f, 0.16f), 0.05f);
                        best = Mathf.Max(best, Clamp01(0.5f - d * 96f));
                    }
                    return SolidAlpha(best);
                });
            }
        }

        public static Sprite StarIcon
        {
            get
            {
                return Make("staricon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float best = 0f;
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (i * 72f - 90f) * Mathf.Deg2Rad;
                        Vector2 tip = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.48f;
                        Vector2 left = new Vector2(Mathf.Cos(a + 0.45f), Mathf.Sin(a + 0.45f)) * 0.20f;
                        Vector2 right = new Vector2(Mathf.Cos(a - 0.45f), Mathf.Sin(a - 0.45f)) * 0.20f;
                        best = Mathf.Max(best, TriAlpha(p, Vector2.zero, tip, left));
                        best = Mathf.Max(best, TriAlpha(p, Vector2.zero, tip, right));
                    }
                    return SolidAlpha(best);
                });
            }
        }

        static float TriAlpha(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 e0 = b - a, e1 = c - a, e2 = p - a;
            float d00 = Vector2.Dot(e0, e0), d01 = Vector2.Dot(e0, e1), d11 = Vector2.Dot(e1, e1);
            float d20 = Vector2.Dot(e2, e0), d21 = Vector2.Dot(e2, e1);
            float denom = d00 * d11 - d01 * d01;
            if (Mathf.Abs(denom) < 1e-6f) return 0f;
            float v = (d11 * d20 - d01 * d21) / denom;
            float w = (d00 * d21 - d01 * d20) / denom;
            float u = 1f - v - w;
            float m = Mathf.Min(u, Mathf.Min(v, w));
            return Clamp01(m * 60f + 0.5f);
        }

        public static Sprite PowerIcon
        {
            get
            {
                return Make("powericon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float r = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    float ring = 0f;
                    if (!(ang > 55f && ang < 125f))
                    {
                        float d = Mathf.Abs(r - 0.34f) - 0.045f;
                        ring = Clamp01(0.5f - d * 96f);
                    }
                    float bar = 0f;
                    if (p.y > 0.05f)
                    {
                        float d = Mathf.Abs(p.x) - 0.045f;
                        bar = Clamp01(0.5f - d * 96f) * Clamp01((0.48f - p.y) * 96f + 0.5f);
                    }
                    return SolidAlpha(Mathf.Max(ring, bar));
                });
            }
        }

        public static Sprite LockIcon
        {
            get
            {
                return Make("lockicon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float body = SdRoundRect(p - new Vector2(0f, -0.13f), new Vector2(0.28f, 0.22f), 0.06f);
                    float bodyA = Clamp01(0.5f - body * 96f);
                    float ringD = Mathf.Abs(p.magnitude - 0.19f) - 0.05f;
                    float ringA = (p.y > 0.02f) ? Clamp01(0.5f - ringD * 96f) : 0f;
                    return SolidAlpha(Mathf.Max(bodyA, ringA));
                });
            }
        }

        public static Sprite CheckIcon
        {
            get
            {
                return Make("checkicon", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = Mathf.Min(
                        SegDist(p, new Vector2(-0.30f, 0.00f), new Vector2(-0.08f, -0.24f)),
                        SegDist(p, new Vector2(-0.08f, -0.24f), new Vector2(0.30f, 0.26f)));
                    return SolidAlpha(Clamp01(0.5f - (d - 0.055f) * 96f));
                });
            }
        }

        static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        public static Sprite PlusIcon
        {
            get
            {
                return Make("plusicon", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float a = Mathf.Min(Mathf.Abs(p.x) - 0.055f, Mathf.Abs(p.y) - 0.30f);
                    float b = Mathf.Min(Mathf.Abs(p.y) - 0.055f, Mathf.Abs(p.x) - 0.30f);
                    float d = Mathf.Min(a, b);
                    return SolidAlpha(Clamp01(0.5f - d * 64f));
                });
            }
        }

        public static Sprite CrossIcon
        {
            get
            {
                return Make("crossicon", 64, 64, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = Mathf.Min(
                        SegDist(p, new Vector2(-0.24f, -0.24f), new Vector2(0.24f, 0.24f)),
                        SegDist(p, new Vector2(-0.24f, 0.24f), new Vector2(0.24f, -0.24f)));
                    return SolidAlpha(Clamp01(0.5f - (d - 0.055f) * 64f));
                });
            }
        }

        public static Sprite Chevron
        {
            get
            {
                return Make("chevron", 96, 96, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float d = Mathf.Min(
                        SegDist(p, new Vector2(-0.30f, 0.00f), new Vector2(0.00f, 0.28f)),
                        SegDist(p, new Vector2(0.00f, 0.28f), new Vector2(0.30f, 0.00f)));
                    return SolidAlpha(Clamp01(0.5f - (d - 0.055f) * 96f));
                });
            }
        }

        public static Sprite TrophyIcon
        {
            get
            {
                return Make("trophyicon", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float best = 0f;

                    // Cup bowl.
                    if (p.y > -0.02f && p.y < 0.36f)
                    {
                        float t = (p.y + 0.02f) / 0.38f;
                        float half = Mathf.Lerp(0.16f, 0.30f, t);
                        best = Mathf.Max(best, Clamp01((half - Mathf.Abs(p.x)) * 64f + 0.5f));
                    }
                    // Rim.
                    if (p.y > 0.30f && p.y < 0.38f)
                        best = Mathf.Max(best, Clamp01((0.34f - Mathf.Abs(p.x)) * 64f + 0.5f));

                    // Handles.
                    Vector2 hp = new Vector2(Mathf.Abs(p.x) - 0.33f, p.y - 0.18f);
                    float hd = Mathf.Abs(hp.magnitude - 0.13f) - 0.035f;
                    if (Mathf.Abs(p.x) > 0.27f)
                        best = Mathf.Max(best, Clamp01(0.5f - hd * 64f));

                    // Stem and base.
                    if (p.y > -0.18f && p.y < 0.02f)
                        best = Mathf.Max(best, Clamp01((0.055f - Mathf.Abs(p.x)) * 64f + 0.5f));
                    if (p.y > -0.27f && p.y < -0.18f)
                        best = Mathf.Max(best, Clamp01((0.22f - Mathf.Abs(p.x)) * 64f + 0.5f));
                    if (p.y > -0.35f && p.y < -0.27f)
                        best = Mathf.Max(best, Clamp01((0.28f - Mathf.Abs(p.x)) * 64f + 0.5f));

                    return SolidAlpha(best);
                });
            }
        }

        public static Sprite ExitIcon
        {
            get
            {
                return Make("exiticon", 128, 128, uv =>
                {
                    Vector2 p = uv - new Vector2(0.5f, 0.5f);
                    float best = 0f;

                    // Door frame, open on the right.
                    float d = SdRoundRect(p - new Vector2(-0.10f, 0f), new Vector2(0.26f, 0.32f), 0.06f);
                    float frame = Mathf.Abs(d + 0.028f) - 0.028f;
                    if (p.x < 0.16f)
                        best = Mathf.Max(best, Clamp01(0.5f - frame * 64f));

                    // Arrow shaft.
                    if (p.x > 0.02f && p.x < 0.30f)
                        best = Mathf.Max(best, Clamp01((0.045f - Mathf.Abs(p.y)) * 64f + 0.5f));

                    // Arrow head.
                    float ax = p.x - 0.22f;
                    if (ax > -0.02f && ax < 0.20f)
                    {
                        float half = 0.18f * (1f - ax / 0.20f);
                        best = Mathf.Max(best, Clamp01((half - Mathf.Abs(p.y)) * 64f + 0.5f));
                    }

                    return SolidAlpha(best);
                });
            }
        }

        // ------------------------------------------------------------------ world helpers

        public static SpriteRenderer AddSprite(Transform parent, Sprite sprite, Color color, Vector3 localPos,
            Vector2 size, int order, bool additive = false, string name = "Sprite")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            sr.sharedMaterial = additive ? AdditiveMaterial : SpriteMaterial;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            return sr;
        }

        public static SpriteRenderer AddSlicedSprite(Transform parent, Sprite sprite, Color color, Vector3 localPos,
            Vector2 size, int order, bool additive = false, string name = "Sliced")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.sortingOrder = order;
            sr.sharedMaterial = additive ? AdditiveMaterial : SpriteMaterial;
            return sr;
        }

        public static LineRenderer AddLine(Transform parent, IList<Vector2> points, Color color, float width,
            int order, bool loop = false, bool additive = true, string name = "Line")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = loop;
            lr.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) lr.SetPosition(i, new Vector3(points[i].x, points[i].y, 0f));
            lr.startWidth = width;
            lr.endWidth = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.startColor = color;
            lr.endColor = color;
            lr.sortingOrder = order;
            lr.sharedMaterial = additive ? AdditiveMaterial : SpriteMaterial;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        public static LineRenderer AddNeonLine(Transform parent, IList<Vector2> points, Color color, float width,
            int order, bool loop = false, float glow = 3.4f, float glowAlpha = 0.22f)
        {
            AddLine(parent, points, color.A(glowAlpha), width * glow, order - 1, loop, true, "LineGlow");
            return AddLine(parent, points, color, width, order, loop, true, "LineCore");
        }

        public static void AddGlow(Transform parent, Color color, Vector3 pos, float size, int order, string name = "Glow")
        {
            AddSprite(parent, Glow, color, pos, new Vector2(size, size), order, true, name);
        }

        public static GameObject CreateOrbVisual(Transform parent, Color color, float scale, int order, string name = "Orb")
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            AddSprite(root.transform, Glow, color.A(0.55f), Vector3.zero, Vector2.one * scale * 2.6f, order - 1, true, "Glow");
            AddSprite(root.transform, Ring, color.A(0.9f), Vector3.zero, Vector2.one * scale * 1.15f, order, true, "Ring");
            AddSprite(root.transform, Circle, color, Vector3.zero, Vector2.one * scale * 0.62f, order + 1, false, "Core");
            AddSprite(root.transform, Circle, Color.white, Vector3.zero, Vector2.one * scale * 0.28f, order + 2, true, "Hot");
            return root;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }

        public static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                if (Application.isPlaying) UnityEngine.Object.Destroy(child);
                else UnityEngine.Object.DestroyImmediate(child);
            }
        }
    }
}

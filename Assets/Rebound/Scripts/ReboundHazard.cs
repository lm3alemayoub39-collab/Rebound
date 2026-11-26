using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>Spikes, lasers, pulse emitters and bosses. Kills the player on contact.</summary>
    public class ReboundHazard : MonoBehaviour
    {
        public HazardKind kind;
        public bool Disabled { get { return Time.time < _disabledUntil; } }

        [SerializeField] ReboundGame _game;
        [SerializeField] HazardSpec _spec;
        Vector2 _base;
        float _disabledUntil = -100f;
        float _phase;
        [SerializeField] Transform _movingPart;
        [SerializeField] List<SpriteRenderer> _sprites = new List<SpriteRenderer>();
        [SerializeField] List<Collider2D> _colliders = new List<Collider2D>();
        [SerializeField] List<Color> _baseColors = new List<Color>();
        [SerializeField] List<Transform> _spinRings = new List<Transform>();
        float _spawnTimer;
        readonly List<GameObject> _rings = new List<GameObject>();

        public void Bind(ReboundGame game)
        {
            _game = game;
            if (_spec == null) return;
            kind = _spec.kind;
            _base = _spec.pos;
            _phase = _spec.pos.x * 0.7f + _spec.pos.y;
            _disabledUntil = -100f;
            _spawnTimer = 0f;
            for (int i = _rings.Count - 1; i >= 0; i--)
                if (_rings[i] != null) UnityEngine.Object.Destroy(_rings[i]);
            _rings.Clear();

            if (_movingPart == null)
            {
                string childName = kind == HazardKind.Spikes ? "Spikes" :
                    kind == HazardKind.LaserH ? "LaserH" :
                    kind == HazardKind.LaserV ? "LaserV" :
                    kind == HazardKind.LaserSpin ? "LaserSpin" :
                    kind == HazardKind.Pulse ? "PulseEmitter" : "Boss";
                _movingPart = transform.Find(childName);
            }
            RestoreVisual();
        }

        public void Configure(HazardSpec spec, ReboundGame game)
        {
            kind = spec.kind;
            _spec = spec;
            _game = game;
            _base = spec.pos;
            _phase = spec.pos.x * 0.7f + spec.pos.y;
            transform.position = new Vector3(_base.x, _base.y, 0f);

            switch (kind)
            {
                case HazardKind.Spikes: BuildSpikes(); break;
                case HazardKind.LaserH: BuildLaser(true); break;
                case HazardKind.LaserV: BuildLaser(false); break;
                case HazardKind.LaserSpin: BuildLaserSpin(); break;
                case HazardKind.Pulse: BuildPulse(); break;
                case HazardKind.Boss: BuildBoss(); break;
                default: BuildSpikes(); break;
            }
        }

        // ------------------------------------------------------------------ spikes

        void BuildSpikes()
        {
            float w = Mathf.Max(1f, _spec.width);
            int count = Mathf.Max(2, Mathf.CeilToInt(w / 0.62f));
            float step = w / count;
            var root = new GameObject("Spikes");
            root.transform.SetParent(transform, false);

            for (int i = 0; i < count; i++)
            {
                float x = -w * 0.5f + step * (i + 0.5f);
                Art.AddSprite(root.transform, Art.Glow, Art.Pink.A(0.25f),
                    new Vector3(x, 0.33f, 0f), new Vector2(step * 2.6f, 1.2f), 5, true, "SpikeGlow");
                var sr = Art.AddSprite(root.transform, Art.Triangle, Art.Pink.A(0.9f),
                    new Vector3(x, 0.33f, 0f), new Vector2(step * 1.45f, 0.8f), 6, true, "Spike");
                _sprites.Add(sr);
                _baseColors.Add(sr.color);
            }
            Art.AddLine(root.transform, new[]
            {
                new Vector2(-w * 0.5f, 0.04f),
                new Vector2(w * 0.5f, 0.04f)
            }, Art.Pink.A(0.8f), 0.045f, 7);

            var col = gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w * 0.94f, 0.72f);
            col.offset = new Vector2(0f, 0.36f);
            _colliders.Add(col);
        }

        // ------------------------------------------------------------------ lasers

        void BuildLaser(bool horizontal)
        {
            float length = horizontal ? Mathf.Max(1f, _spec.width) : Mathf.Max(2f, _spec.height);
            var root = new GameObject(horizontal ? "LaserH" : "LaserV");
            root.transform.SetParent(transform, false);
            _movingPart = root.transform;

            Color color = Art.Pink;
            Vector2 coreSize = horizontal ? new Vector2(length, 0.10f) : new Vector2(0.10f, length);
            Vector2 glowSize = horizontal ? new Vector2(length + 1.4f, 0.9f) : new Vector2(0.9f, length + 1.4f);

            var glow = Art.AddSlicedSprite(root.transform, Art.RoundedGlow, color.A(0.35f), Vector3.zero,
                glowSize, 6, true, "LaserGlow");
            _sprites.Add(glow);
            _baseColors.Add(glow.color);
            var core = Art.AddSprite(root.transform, Art.WhiteSprite, color.A(0.95f), Vector3.zero,
                coreSize, 7, true, "LaserCore");
            _sprites.Add(core);
            _baseColors.Add(core.color);
            Art.AddSprite(root.transform, Art.WhiteSprite, Color.white.A(0.85f), Vector3.zero,
                horizontal ? new Vector2(length, 0.03f) : new Vector2(0.03f, length), 8, true, "LaserHot");

            Vector2 a = horizontal ? new Vector2(-length * 0.5f, 0f) : new Vector2(0f, -length * 0.5f);
            Vector2 b = -a;
            Art.AddSprite(root.transform, Art.Glow, color.A(0.5f), a, new Vector2(1.1f, 1.1f), 6, true, "EmitterGlow");
            Art.AddSprite(root.transform, Art.Circle, color, a, new Vector2(0.20f, 0.20f), 7, true, "Emitter");
            Art.AddSprite(root.transform, Art.Glow, color.A(0.5f), b, new Vector2(1.1f, 1.1f), 6, true, "EmitterGlow");
            Art.AddSprite(root.transform, Art.Circle, color, b, new Vector2(0.20f, 0.20f), 7, true, "Emitter");

            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = horizontal ? new Vector2(length, 0.16f) : new Vector2(0.16f, length);
            _colliders.Add(col);
        }

        void BuildLaserSpin()
        {
            var root = new GameObject("LaserSpin");
            root.transform.SetParent(transform, false);
            _movingPart = root.transform;
            float length = Mathf.Max(2f, _spec.width);

            Color color = Art.Pink;
            Art.AddSlicedSprite(root.transform, Art.RoundedGlow, color.A(0.35f), Vector3.zero,
                new Vector2(length + 1.2f, 1.0f), 6, true, "Glow");
            var core = Art.AddSprite(root.transform, Art.WhiteSprite, color.A(0.95f), Vector3.zero,
                new Vector2(length, 0.12f), 7, true, "Core");
            _sprites.Add(core);
            _baseColors.Add(core.color);
            Art.AddSprite(root.transform, Art.WhiteSprite, Color.white.A(0.9f), Vector3.zero,
                new Vector2(length, 0.035f), 8, true, "Hot");
            Art.AddSprite(root.transform, Art.Glow, color.A(0.6f), Vector3.zero,
                new Vector2(1.6f, 1.6f), 6, true, "PivotGlow");
            Art.AddSprite(root.transform, Art.Circle, color, Vector3.zero,
                new Vector2(0.26f, 0.26f), 7, true, "Pivot");

            var col = root.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(length, 0.18f);
            _colliders.Add(col);
        }

        // ------------------------------------------------------------------ pulse

        void BuildPulse()
        {
            var root = new GameObject("PulseEmitter");
            root.transform.SetParent(transform, false);
            Color color = Art.Cyan;
            Art.AddSprite(root.transform, Art.Glow, color.A(0.5f), Vector3.zero,
                new Vector2(3.2f, 3.2f), 5, true, "EmitterGlow");
            Art.AddSprite(root.transform, Art.Ring, color.A(0.9f), Vector3.zero,
                new Vector2(1.3f, 1.3f), 6, true, "EmitterRing");
            var core = Art.AddSprite(root.transform, Art.Circle, color, Vector3.zero,
                new Vector2(0.42f, 0.42f), 7, true, "EmitterCore");
            _sprites.Add(core);
            _baseColors.Add(core.color);
            _spawnTimer = 0.4f;
        }

        // ------------------------------------------------------------------ boss

        void BuildBoss()
        {
            float scale = Mathf.Max(2.2f, _spec.width * 0.55f);
            var root = new GameObject("Boss");
            root.transform.SetParent(transform, false);
            _movingPart = root.transform;

            Art.AddSprite(root.transform, Art.Glow, Art.Red.A(0.42f), Vector3.zero,
                new Vector2(scale * 3.4f, scale * 3.4f), 3, true, "BossGlow");

            for (int i = 0; i < 3; i++)
            {
                var ring = Art.AddSprite(root.transform, Art.Ring, Art.Pink.A(0.82f - i * 0.18f), Vector3.zero,
                    new Vector2(scale * (1.7f + i * 0.45f), scale * (1.7f + i * 0.45f)), 5 + i, true, "BossRing");
                _spinRings.Add(ring.transform);
                _sprites.Add(ring);
                _baseColors.Add(ring.color);
            }

            int spikes = 10;
            for (int i = 0; i < spikes; i++)
            {
                float a = i * Mathf.PI * 2f / spikes;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var sp = Art.AddSprite(root.transform, Art.Triangle, Art.Red.A(0.95f),
                    new Vector3(dir.x * scale * 0.95f, dir.y * scale * 0.95f, 0f),
                    new Vector2(scale * 0.52f, scale * 0.74f), 6, true, "BossSpike");
                sp.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            }

            Art.AddSprite(root.transform, Art.Circle, Art.Hex("#2A0410"), Vector3.zero,
                new Vector2(scale * 1.5f, scale * 1.5f), 7, false, "BossShell");
            var core = Art.AddSprite(root.transform, Art.Circle, Art.Red, Vector3.zero,
                new Vector2(scale * 0.98f, scale * 0.98f), 8, true, "BossCore");
            _sprites.Add(core);
            _baseColors.Add(core.color);
            Art.AddSprite(root.transform, Art.Circle, Color.white, Vector3.zero,
                new Vector2(scale * 0.38f, scale * 0.38f), 9, true, "BossEye");

            var col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = scale * 0.55f;
            _colliders.Add(col);
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            if (Disabled)
            {
                ApplyDisabledVisual();
                return;
            }

            RestoreVisual();

            switch (kind)
            {
                case HazardKind.LaserH:
                    if (_movingPart != null && _spec != null)
                        _movingPart.localPosition = new Vector3(0f, Mathf.Sin(Time.time * _spec.speed + _phase) * _spec.range, 0f);
                    break;
                case HazardKind.LaserV:
                    if (_movingPart != null && _spec != null)
                        _movingPart.localPosition = new Vector3(Mathf.Sin(Time.time * _spec.speed + _phase) * _spec.range, 0f, 0f);
                    break;
                case HazardKind.LaserSpin:
                    if (_movingPart != null && _spec != null)
                        _movingPart.localRotation = Quaternion.Euler(0f, 0f, Time.time * _spec.speed * 40f + _phase * 30f);
                    break;
                case HazardKind.Pulse:
                    if (_spec == null) break;
                    _spawnTimer -= Time.deltaTime;
                    if (_spawnTimer <= 0f)
                    {
                        _spawnTimer = Mathf.Max(1.2f, _spec.period);
                        SpawnPulseRing();
                    }
                    break;
                case HazardKind.Boss:
                    if (_movingPart != null && _spec != null)
                    {
                        _movingPart.localPosition = new Vector3(
                            Mathf.Sin(Time.time * _spec.speed + _phase) * _spec.range,
                            Mathf.Cos(Time.time * _spec.speed * 0.73f + _phase) * _spec.range * 0.55f,
                            0f);
                        for (int i = 0; i < _spinRings.Count; i++)
                        {
                            if (_spinRings[i] == null) continue;
                            float dir = (i % 2 == 0) ? 1f : -1f;
                            _spinRings[i].localRotation = Quaternion.Euler(0f, 0f, Time.time * (42f + i * 26f) * dir);
                        }
                    }
                    break;
            }
        }

        void SpawnPulseRing()
        {
            if (_game == null) return;
            var prefab = Resources.Load<GameObject>("FX/PulseRing");
            if (prefab == null) return;
            var go = Instantiate(prefab, transform.parent);
            go.transform.position = transform.position;
            var ring = go.GetComponent<PulseRing>();
            if (ring != null) ring.Setup(this, _spec.range, _game);
            _rings.Add(go);
            if (_rings.Count > 5)
            {
                var old = _rings[0];
                _rings.RemoveAt(0);
                if (old != null) Destroy(old);
            }
        }

        void ApplyDisabledVisual()
        {
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i] == null || _baseColors[i] == null) continue;
                Color c = _baseColors[i];
                _sprites[i].color = new Color(0.35f, 0.4f, 0.55f, c.a * 0.35f);
            }
            foreach (var c in _colliders) if (c != null) c.enabled = false;
        }

        void RestoreVisual()
        {
            for (int i = 0; i < _sprites.Count; i++)
            {
                if (_sprites[i] == null || _baseColors[i] == null) continue;
                _sprites[i].color = _baseColors[i];
            }
            foreach (var c in _colliders) if (c != null) c.enabled = true;
        }

        public void Disable(float seconds)
        {
            _disabledUntil = Mathf.Max(_disabledUntil, Time.time + seconds);
        }

        void OnTriggerEnter2D(Collider2D other) { TryKill(other); }
        void OnTriggerStay2D(Collider2D other) { TryKill(other); }

        void TryKill(Collider2D other)
        {
            if (Disabled || _game == null) return;
            var p = other.GetComponent<ReboundPlayer>();
            if (p == null || !p.Alive) return;
            _game.KillPlayer(kind == HazardKind.Pulse ? "PULSE" : (kind == HazardKind.Spikes ? "SPIKES" : "LASER"));
        }
    }
}

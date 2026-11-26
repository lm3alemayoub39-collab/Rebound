using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    public class ReboundPlayer : MonoBehaviour
    {
        public bool Alive { get { return _alive; } }
        public bool IsLocal { get; private set; }
        public int PlayerIndex { get; private set; }
        public string PlayerName { get; private set; }
        public int TeamSlot { get; private set; }
        public float LastBounceTime { get { return _lastContactTime; } }
        public Vector2 Velocity { get { return _rb != null ? _rb.linearVelocity : Vector2.zero; } }
        public Camera AimCamera;

        [SerializeField] ReboundGame _game;
        [SerializeField] Rigidbody2D _rb;
        [SerializeField] CircleCollider2D _col;
        [SerializeField] GameObject _visual;
        [SerializeField] GameObject _aimRoot;
        [SerializeField] TrailRenderer _trail;
        [SerializeField] List<SpriteRenderer> _aimDots = new List<SpriteRenderer>();
        [SerializeField] SpriteRenderer _aimRing;
        [SerializeField] SpriteRenderer _ballRing;
        [SerializeField] SpriteRenderer _ballGlow;

        public void Bind(ReboundGame game)
        {
            _game = game;
            _session = null;
            IsLocal = true;
            PlayerIndex = 0;
            TeamSlot = 0;
            PlayerName = Save.OnlineName;
            _skinIndex = Save.BallSkin;
            _trailIndex = Save.BallTrail;
            Prepare(Vector2.zero, false);
            if (_rb != null) _rb.linearVelocity = new Vector2(2.2f, 0f);
        }

        /// <summary>Bind a baked player template for a co-op run.</summary>
        public void BindAs(ReboundGame game, CoopSession session, CoopPlayer info)
        {
            _game = game;
            _session = session;
            IsLocal = info.local;
            PlayerIndex = info.slot;
            TeamSlot = info.slot;
            PlayerName = info.name;
            _skinIndex = info.skin;
            _trailIndex = info.trail;
            Prepare(info.spawn, !info.local);
        }

        void Prepare(Vector2 spawn, bool kinematic)
        {
            _alive = true;
            _ghost = false;
            _airBounceAvailable = true;
            _perfectUsed = false;
            _lastContactTime = -100f;
            _perfectBuffer = -100f;
            _tint = _session != null ? NetClient.TeamColor(TeamSlot) : BallPalette.Current;

            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (_col == null) _col = GetComponent<CircleCollider2D>();
            if (_visual == null) _visual = transform.Find("Visual")?.gameObject;
            if (_aimRoot == null) _aimRoot = transform.Find("Aim")?.gameObject;
            if (_trail == null) _trail = GetComponentInChildren<TrailRenderer>(true);

            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.bodyType = kinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
                _rb.linearVelocity = Vector2.zero;
                _rb.angularVelocity = 0f;
            }
            if (_col != null) _col.enabled = true;
            if (_trail != null) _trail.emitting = true;
            if (_visual != null) _visual.SetActive(true);
            if (_aimRoot != null) _aimRoot.SetActive(true);
            if (spawn != Vector2.zero) transform.position = new Vector3(spawn.x, spawn.y, 0f);
            ApplyCosmetics();
        }

        void ApplyCosmetics()
        {
            var core = _visual != null ? _visual.transform.Find("BallCore")?.GetComponent<SpriteRenderer>() : null;
            if (core != null)
            {
                core.sprite = Cosmetics.SkinSprite(_skinIndex);
                core.color = Color.white;
                // One baked NeonSprite material drives every glossy skin; the sprite
                // texture is supplied per-renderer, so the atlas art is unaffected.
                var skinMat = Resources.Load<Material>("ReboundFX/Skin_0");
                if (skinMat != null) core.sharedMaterial = skinMat;
            }
            var inner = _visual != null ? _visual.transform.Find("BallInner")?.GetComponent<SpriteRenderer>() : null;
            if (inner != null) inner.color = _tint.A(0.28f);
            if (_trail != null)
            {
                // Trail uses one of the project's Vefects 2D trail shader materials.
                var trailMat = Resources.Load<Material>("ReboundFX/Trail_" + _trailIndex);
                if (trailMat != null) _trail.sharedMaterial = trailMat;
                switch (_trailIndex)
                {
                    case 1: _trail.time = 0.42f; _trail.startWidth = 0.44f; break;
                    case 2: _trail.time = 0.70f; _trail.startWidth = 0.55f; break;
                    case 3: _trail.time = 0.20f; _trail.startWidth = 0.58f; break;
                    case 4: _trail.time = 0.55f; _trail.startWidth = 0.50f; break;
                    case 5: _trail.time = 0.35f; _trail.startWidth = 0.38f; break;
                    default: _trail.time = 0.28f; _trail.startWidth = 0.30f; break;
                }
            }
            SetColor(_tint);
        }

        CoopSession _session;
        int _skinIndex;
        int _trailIndex;
        bool _ghost;
        Vector2 _netVelocity;
        Vector2 _aim = Vector2.up;
        bool _alive;
        bool _airBounceAvailable;
        bool _perfectUsed;
        float _lastContactTime = -100f;
        float _perfectBuffer = -100f;
        PlatformKind _lastKind = PlatformKind.Blue;
        Color _tint;

        public void Setup(ReboundGame game, Vector2 spawn)
        {
            _game = game;
            _alive = true;
            _airBounceAvailable = true;
            _perfectUsed = false;
            _lastContactTime = -100f;
            _perfectBuffer = -100f;
            _tint = BallPalette.Current;

            transform.position = new Vector3(spawn.x, spawn.y, 0f);

            _rb = gameObject.AddComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 1f;
            _rb.mass = 1f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.linearDamping = 0f;

            _col = gameObject.AddComponent<CircleCollider2D>();
            _col.radius = 0.42f;
            var mat = new PhysicsMaterial2D("BallMat") { bounciness = 0f, friction = 0.1f };
            _col.sharedMaterial = mat;

            BuildVisual();
            _rb.linearVelocity = new Vector2(2.2f, 0f);
        }

        void BuildVisual()
        {
            _visual = new GameObject("Visual");
            _visual.transform.SetParent(transform, false);

            _ballGlow = Art.AddSprite(_visual.transform, Art.Glow, _tint.A(0.30f), Vector3.zero,
                new Vector2(1.7f, 1.7f), 8, true, "BallGlow");
            Art.AddSprite(_visual.transform, Art.Circle, Color.white, Vector3.zero,
                new Vector2(0.80f, 0.80f), 10, false, "BallCore");
            _ballRing = Art.AddSprite(_visual.transform, Art.Ring, _tint.A(0.9f), Vector3.zero,
                new Vector2(0.98f, 0.98f), 11, true, "BallRing");
            Art.AddSprite(_visual.transform, Art.Circle, _tint.A(0.28f), new Vector3(0.05f, 0.06f, 0f),
                new Vector2(0.44f, 0.44f), 9, true, "BallInner");

            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(transform, false);
            _trail = trailGo.AddComponent<TrailRenderer>();
            _trail.time = 0.28f;
            _trail.minVertexDistance = 0.04f;
            _trail.startWidth = 0.30f;
            _trail.endWidth = 0.02f;
            _trail.numCapVertices = 4;
            _trail.sharedMaterial = Art.AdditiveMaterial;
            _trail.sortingOrder = 8;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(_tint, 0f),
                    new GradientColorKey(_tint, 0.35f),
                    new GradientColorKey(_tint, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.75f, 0f),
                    new GradientAlphaKey(0.42f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            _trail.colorGradient = grad;
            _trail.emitting = true;

            BuildAim();
        }

        void BuildAim()
        {
            _aimRoot = new GameObject("Aim");
            _aimRoot.transform.SetParent(transform, false);

            for (int i = 0; i < 12; i++)
            {
                var sr = Art.AddSprite(_aimRoot.transform, Art.Circle, _tint.A(0.30f - i * 0.015f),
                    Vector3.zero, new Vector2(0.075f, 0.075f), 7, true, "AimDot");
                _aimDots.Add(sr);
            }
            _aimRing = Art.AddSprite(_aimRoot.transform, Art.Ring, _tint.A(0.35f), Vector3.zero,
                new Vector2(0.52f, 0.52f), 7, true, "AimRing");
            _aimRoot.SetActive(false);
        }

        void Update()
        {
            if (!_alive || _game == null || !_game.IsPlaying) return;

            bool coop = _session != null && _session.IsCoop;
            if (coop && !IsLocal)
            {
                if (_aimRoot != null && _aimRoot.activeSelf) _aimRoot.SetActive(false);
                return;
            }

            InputFrame input = ReadInput(coop);
            if (input.skipPressed && coop) _session.RequestSkip();

            UpdateAim(input);
            if (input.jumpPressed) HandleSpace();
            UpdateAimDots();

            if (!coop && PlayerIndex == 0 && In.RestartPressed) _game.RestartLevel();
        }

        void FixedUpdate()
        {
            if (!_alive || _game == null || !_game.IsPlaying || _rb == null) return;
            bool coop = _session != null && _session.IsCoop;
            if (coop && !IsLocal) return;

            float axis = coop ? ReadInput(coop).move : LegacyAxis();

            Vector2 v = _rb.linearVelocity;
            float speed = v.magnitude * 3.6f;
            if (speed > Save.MaxSpeed)
            {
                Save.MaxSpeed = speed;
                Save.Store();
            }
            if (axis != 0f)
            {
                float target = axis * 8.4f;
                v.x = Mathf.MoveTowards(v.x, target, 22f * Time.fixedDeltaTime);
            }
            else
            {
                v.x = Mathf.MoveTowards(v.x, 0f, 0.8f * Time.fixedDeltaTime);
            }
            _rb.linearVelocity = v;

            if (transform.position.y < _game.KillY - 2f)
            {
                if (coop) _session.KillPlayer(this);
                else _game.KillPlayer("VOID");
            }
        }

        static float LegacyAxis()
        {
            float axis = 0f;
            if (In.Left) axis -= 1f;
            if (In.Right) axis += 1f;
            return axis;
        }

        /// <summary>
        /// Local split-screen uses the device claimed on the LOCAL PLAYERS panel.
        /// Online clients always drive their own ball with the primary
        /// keyboard/mouse scheme, even when their team slot is 2/3/4.
        /// </summary>
        InputFrame ReadInput(bool coop)
        {
            if (!coop) return ReboundInput.GetDefault(PlayerIndex, true);
            if (_session.Mode == CoopMode.Host || _session.Mode == CoopMode.Client)
                return ReboundInput.GetDefault(0, true);
            if (_session.Mode == CoopMode.Local)
                return ReboundInput.Get(PlayerIndex, true);
            return ReboundInput.GetDefault(PlayerIndex, true);
        }

        void UpdateAim(InputFrame input)
        {
            if (input.aim == Vector2.zero)
            {
                var cam = AimCamera != null ? AimCamera : Camera.main;
                _aim = ReboundInput.MouseAim(cam, In.MousePosition, transform.position);
            }
            else _aim = input.aim;
        }

        void UpdateAimDots()
        {
            bool show = _airBounceAvailable && _alive && _game != null && _game.IsPlaying;
            if (_aimRoot.activeSelf != show) _aimRoot.SetActive(show);
            if (!show) return;

            for (int i = 0; i < _aimDots.Count; i++)
            {
                float d = 1.05f + i * 0.42f;
                _aimDots[i].transform.localPosition = new Vector3(_aim.x * d, _aim.y * d, 0f);
                float a = Mathf.Lerp(0.32f, 0.06f, i / (float)_aimDots.Count);
                _aimDots[i].color = _tint.A(a);
            }
            float end = 1.05f + _aimDots.Count * 0.42f;
            _aimRing.transform.localPosition = new Vector3(_aim.x * end, _aim.y * end, 0f);
            _aimRing.color = _tint.A(0.32f);
        }

        void HandleSpace()
        {
            // Perfect timing right after a bounce.
            if (!_perfectUsed && Time.time - _lastContactTime <= 0.17f)
            {
                _perfectUsed = true;
                Vector2 v = _rb.linearVelocity * 1.16f;
                v.y += 2.4f;
                _rb.linearVelocity = v;
                _game.OnPerfect(transform.position, _lastKind);
                StartCoroutine(PerfectTrail());
                return;
            }

            // Air bounce toward the aim direction, once per airtime. In co-op the
            // boost is paid for from the team's shared energy meter.
            if (_airBounceAvailable && !NearPlatformBelow(1.15f))
            {
                if (_session != null && _session.IsCoop && !_session.TrySpendEnergy(22f))
                {
                    _game.UI?.ShowToast("SHARED ENERGY EMPTY");
                    return;
                }
                Vector2 dir = _aim;
                if (dir.y < -0.25f) dir.y = -0.25f;
                dir.Normalize();
                _rb.linearVelocity = dir * 15.8f;
                _airBounceAvailable = false;
                _game.OnAirBoost(transform.position, dir);
                if (_session != null && _session.IsCoop) _session.PlayerBoosted(this);
                return;
            }

            // Buffer the press so a landing within the next frames counts as perfect.
            _perfectBuffer = Time.time;
        }

        public bool NearPlatformBelow(float distance)
        {
            var hits = Physics2D.RaycastAll(transform.position, Vector2.down, distance);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && hits[i].collider.GetComponent<ReboundPlatform>() != null)
                    return true;
            }
            return false;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (!_alive || _game == null || !_game.IsPlaying || _rb == null) return;

            Vector2 normal = collision.contacts.Length > 0 ? collision.contacts[0].normal : Vector2.up;
            Vector2 towardBall = ((Vector2)transform.position - (Vector2)collision.collider.bounds.center).normalized;
            if (Vector2.Dot(normal, towardBall) < 0f) normal = -normal;

            var otherPlayer = collision.collider.GetComponent<ReboundPlayer>();
            if (otherPlayer != null)
            {
                // Team Launch: balls spring off one another instead of blocking,
                // so one player can never permanently trap another.
                Vector2 away = ((Vector2)transform.position - (Vector2)otherPlayer.transform.position).normalized;
                if (away == Vector2.zero) away = Vector2.up;
                Vector2 reflected = Vector2.Reflect(_rb.linearVelocity, away) * 0.55f;
                Vector2 boost = away * Mathf.Max(6f, Mathf.Abs(_rb.linearVelocity.y) * 0.7f);
                _rb.linearVelocity = Vector2.ClampMagnitude(reflected + boost, 24f);
                otherPlayer.Launch(-away * Mathf.Max(5f, boost.magnitude * 0.5f));
                if (_session != null && _session.IsCoop) _game.OnAirBoost(transform.position, away);
                return;
            }

            var platform = collision.collider.GetComponent<ReboundPlatform>();
            if (platform == null)
            {
                Vector2 reflected = Vector2.Reflect(_rb.linearVelocity, normal) * 0.82f;
                if (reflected.y < 0f && normal.y > 0.3f) reflected.y = Mathf.Abs(reflected.y) * 0.5f;
                _rb.linearVelocity = reflected;
                return;
            }

            if (normal.y < 0.15f)
            {
                Vector2 side = Vector2.Reflect(_rb.linearVelocity, normal) * 0.90f;
                if (side.y < 1.5f) side.y = Mathf.Max(side.y, 3.5f);
                _rb.linearVelocity = side;
                return;
            }

            _lastContactTime = Time.time;
            _lastKind = platform.kind;
            _perfectUsed = false;
            _airBounceAvailable = true;
            if (_session != null && _session.IsCoop) _session.NotifyBounce(this, transform.position);

            bool perfect = Time.time - _perfectBuffer <= 0.18f;
            if (perfect) _perfectBuffer = -100f;

            Vector2 bounce = platform.ComputeBounce(_rb.linearVelocity, normal, perfect);
            _rb.linearVelocity = bounce;

            if (perfect)
            {
                _perfectUsed = true;
                _game.OnPerfect(transform.position, platform.kind);
                StartCoroutine(PerfectTrail());
            }
            else
            {
                _game.OnBounce(transform.position, platform.kind);
            }

            platform.OnBounced();
        }

        IEnumerator PerfectTrail()
        {
            _trail.time = 0.50f;
            _trail.startWidth = 0.50f;
            _ballGlow.transform.localScale = Vector3.one * 2.6f;
            yield return new WaitForSeconds(0.35f);
            if (_trail != null)
            {
                _trail.time = 0.30f;
                _trail.startWidth = 0.30f;
            }
            if (_ballGlow != null) _ballGlow.transform.localScale = Vector3.one * 1.7f;
        }

        public void Freeze(bool hide)
        {
            _alive = false;
            if (_rb != null) _rb.simulated = false;
            if (_trail != null) _trail.emitting = false;
            if (_aimRoot != null) _aimRoot.SetActive(false);
            if (hide && _visual != null) _visual.SetActive(false);
        }

        public void SetTrailEmitting(bool on)
        {
            if (_trail != null) _trail.emitting = on;
        }

        /// <summary>Turn the ball into a faint, non-solid ghost awaiting a revive.</summary>
        public void SetGhost(bool ghost)
        {
            _ghost = ghost;
            _alive = !ghost;
            if (_rb != null) _rb.simulated = !ghost;
            if (_col != null) _col.enabled = !ghost;
            if (_trail != null) _trail.emitting = !ghost;
            if (_aimRoot != null) _aimRoot.SetActive(false);
            if (_visual != null)
            {
                foreach (var sr in _visual.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Color c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, ghost ? 0.22f : Mathf.Max(c.a, 0.28f));
                }
            }
        }

        public void ReviveAt(Vector2 position)
        {
            _alive = true;
            _ghost = false;
            _airBounceAvailable = true;
            _perfectUsed = false;
            transform.position = new Vector3(position.x, position.y, 0f);
            if (_rb != null)
            {
                _rb.simulated = true;
                _rb.bodyType = IsLocal ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
                _rb.linearVelocity = Vector2.zero;
            }
            if (_col != null) _col.enabled = true;
            if (_trail != null) _trail.emitting = true;
            if (_visual != null)
                foreach (var sr in _visual.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Color c = sr.color;
                    sr.color = new Color(c.r, c.g, c.b, Mathf.Max(c.a, 0.28f));
                }
        }

        public void TeleportTo(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            if (_trail != null) _trail.Clear();
        }

        public void SetNetworkTarget(Vector3 position, Vector2 velocity)
        {
            _netVelocity = velocity;
            if (_rb != null && _rb.bodyType == RigidbodyType2D.Kinematic)
            {
                _rb.position = position;
                _rb.linearVelocity = velocity;
            }
        }

        public void SetPredicted() { _perfectUsed = false; }

        public void Launch(Vector2 velocity)
        {
            if (_rb == null || !_alive) return;
            _rb.linearVelocity = Vector2.ClampMagnitude(velocity, 28f);
            _airBounceAvailable = false;
        }

        public void SetColor(Color color)
        {
            _tint = color;
            if (_ballRing != null) _ballRing.color = color.A(0.9f);
            if (_ballGlow != null) _ballGlow.color = color.A(0.42f);
            if (_trail != null)
            {
                var grad = new Gradient();
                grad.SetKeys(
                    new[]
                    {
                        new GradientColorKey(_tint, 0f),
                        new GradientColorKey(color, 0.35f),
                        new GradientColorKey(color, 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.75f, 0f),
                        new GradientAlphaKey(0.42f, 0.45f),
                        new GradientAlphaKey(0f, 1f)
                    });
                _trail.colorGradient = grad;
            }
        }
    }
}

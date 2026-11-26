using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    public class ReboundPlatform : MonoBehaviour
    {
        public PlatformKind kind = PlatformKind.Blue;
        public float width = 4f;
        public int dir = 1;
        public float bounceAngle = 60f;
        public Vector2 moveOffset;
        public float moveSpeed = 1f;
        public float movePhase;

        ReboundGame _game;
        BoxCollider2D _collider;
        Rigidbody2D _body;
        SpriteRenderer _glow;
        SpriteRenderer _fill;
        SpriteRenderer _edge;
        float _glowBase;
        bool _collapsed;
        Vector2 _basePos;

        public void Configure(PlatformSpec spec, ReboundGame game)
        {
            Apply(spec, game);

            var col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, 0.55f);
            _collider = col;

            // One-way pads: the ball passes through from below and only lands on top.
            var effector = gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            effector.surfaceArc = 170f;
            col.usedByEffector = true;

            if (moveOffset.sqrMagnitude > 0.001f)
            {
                _body = gameObject.AddComponent<Rigidbody2D>();
                _body.bodyType = RigidbodyType2D.Kinematic;
                _body.gravityScale = 0f;
                _body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }

        /// <summary>
        /// Binds a platform from its spec: tuning fields, world pose, visuals and
        /// runtime state. Used when authoring scene-baked pads and when adopting
        /// them into a live run.
        /// </summary>
        public void Apply(PlatformSpec spec, ReboundGame game)
        {
            kind = spec.kind;
            width = spec.width;
            dir = spec.dir;
            bounceAngle = spec.bounceAngle;
            moveOffset = spec.moveOffset;
            moveSpeed = spec.moveSpeed;
            movePhase = spec.movePhase;
            _game = game;

            transform.position = new Vector3(spec.pos.x, spec.pos.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, spec.angle);
            _basePos = spec.pos;

            // Physics references live on the same GameObject (baked scenes carry the
            // colliders/rollers; runtime-generated pads get them from Configure).
            _collider = gameObject.GetComponent<BoxCollider2D>();
            if (moveOffset.sqrMagnitude > 0.001f)
                _body = gameObject.GetComponent<Rigidbody2D>();

            // Reuse the visuals baked in the scene; only author them when a pad
            // is being created from scratch.
            var bakedGlow = transform.Find("Glow");
            if (bakedGlow != null)
            {
                _glow = bakedGlow.GetComponent<SpriteRenderer>();
                _fill = transform.Find("Fill")?.GetComponent<SpriteRenderer>();
                _edge = transform.Find("Edge")?.GetComponent<SpriteRenderer>();
                _glowBase = 0.20f;
            }
            else BuildVisual();
        }

        /// <summary>Binds a baked pad to the run without changing its authored tuning.</summary>
        public void Bind(ReboundGame game)
        {
            _game = game;
            _basePos = transform.position;
            _collider = gameObject.GetComponent<BoxCollider2D>();
            if (moveOffset.sqrMagnitude > 0.001f)
                _body = gameObject.GetComponent<Rigidbody2D>();

            var bakedGlow = transform.Find("Glow");
            if (bakedGlow != null)
            {
                _glow = bakedGlow.GetComponent<SpriteRenderer>();
                _fill = transform.Find("Fill")?.GetComponent<SpriteRenderer>();
                _edge = transform.Find("Edge")?.GetComponent<SpriteRenderer>();
                _glowBase = 0.20f;
            }
            else BuildVisual();
        }

        void BuildVisual()
        {
            Color color = Art.PlatformColor(kind);
            Color glow = Art.PlatformGlow(kind);

            // Soft outer glow behind the pad.
            _glow = Art.AddSlicedSprite(transform, Art.RoundedGlow, glow.A(0.20f), Vector3.zero,
                new Vector2(width + 1.1f, 1.35f), -2, true, "Glow");
            _glowBase = 0.20f;

            // Dark navy body.
            _fill = Art.AddSlicedSprite(transform, Art.RoundedFill, Art.Hex("#050A1E").A(1f), Vector3.zero,
                new Vector2(width, 0.55f), 0, false, "Fill");

            // Bright glowing rounded-rectangle edge.
            _edge = Art.AddSlicedSprite(transform, Art.RoundedEdge, color.A(0.95f), Vector3.zero,
                new Vector2(width, 0.55f), 1, true, "Edge");
        }

        void Update()
        {
            if (_collapsed) return;
            if (_glow != null)
            {
                float pulse = 0.82f + Mathf.Sin(Time.time * 3.2f + transform.position.x * 0.7f) * 0.18f;
                _glow.color = Art.PlatformGlow(kind).A(_glowBase * pulse);
            }
            if (_edge != null)
            {
                float pulse = 0.86f + Mathf.Sin(Time.time * 3.2f + transform.position.x * 0.7f) * 0.14f;
                _edge.color = Art.PlatformColor(kind).A(0.95f * pulse);
            }
        }

        void FixedUpdate()
        {
            if (_body != null && !_collapsed)
            {
                float t = (Mathf.Sin(Time.time * moveSpeed + movePhase) + 1f) * 0.5f;
                Vector2 target = _basePos + moveOffset * t;
                _body.MovePosition(target);
            }
        }

        public Vector2 ComputeBounce(Vector2 incoming, Vector2 normal, bool perfect)
        {
            Vector2 v = Vector2.Reflect(incoming, normal.normalized) * 0.90f;

            if (v.y < 0f) v.y = Mathf.Abs(v.y) * 0.55f;

            switch (kind)
            {
                case PlatformKind.Green:
                    v.y = Mathf.Max(v.y, 17f);
                    break;
                case PlatformKind.Orange:
                    v.x = dir * Mathf.Max(Mathf.Abs(v.x), 12f);
                    v.y = Mathf.Max(v.y, 8.5f);
                    break;
                case PlatformKind.Purple:
                    float a = bounceAngle * Mathf.Deg2Rad;
                    v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 18f;
                    break;
                case PlatformKind.Red:
                case PlatformKind.White:
                case PlatformKind.Blue:
                default:
                    v.y = Mathf.Max(v.y, 10.5f);
                    break;
            }

            if (perfect)
            {
                v *= 1.14f;
                v.y += 2.2f;
            }

            v.x = Mathf.Clamp(v.x, -26f, 26f);
            v.y = Mathf.Clamp(v.y, -12f, 28f);
            return v;
        }

        public void OnBounced()
        {
            if (kind == PlatformKind.Red) StartCoroutine(Collapse());
            if (kind == PlatformKind.White && _game != null)
            {
                _game.PulseHazards(transform.position, 26f, 5.5f);
                var prefab = Resources.Load<GameObject>("FX/PulseFx");
                if (prefab != null) Instantiate(prefab, transform);
            }
        }

        IEnumerator Collapse()
        {
            if (_collapsed) yield break;
            _collapsed = true;
            if (_collider != null) _collider.enabled = false;

            if (_game != null) _game.Shards(transform.position, Art.Red, 18);

            float t = 0f;
            Vector3 startScale = transform.localScale;
            Color fill = _fill.color;
            Color edge = _edge != null ? _edge.color : Art.PlatformColor(kind).A(0.95f);
            while (t < 0.4f)
            {
                t += Time.deltaTime;
                float k = 1f - t / 0.4f;
                transform.localScale = new Vector3(startScale.x * (0.6f + 0.4f * k), startScale.y * k, 1f);
                _fill.color = fill.A(fill.a * k);
                if (_edge != null) _edge.color = edge.A(edge.a * k);
                if (_glow != null) _glow.color = _glow.color.A(_glow.color.a * k);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }

}

using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>The level exit: rings spin, the core pulses, and touching it completes the level.</summary>
    public class ReboundGoal : MonoBehaviour
    {
        [SerializeField] ReboundGame _game;
        [SerializeField] List<Transform> _rings = new List<Transform>();
        [SerializeField] Transform _core;
        bool _done;
        float _phase;

        public void Bind(ReboundGame game)
        {
            _game = game;
            _done = false;
            _phase = transform.position.x * 0.4f;
            if (_rings.Count == 0)
                foreach (Transform child in transform)
                    if (child.name == "GoalRing") _rings.Add(child);
            if (_core == null) _core = transform.Find("GoalCore");
            var col = GetComponent<CircleCollider2D>();
            if (col != null) col.enabled = true;
        }

        public void Setup(ReboundGame game, Vector2 pos, Color accent)
        {
            _game = game;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            _phase = pos.x * 0.4f;

            Art.AddSprite(transform, Art.Glow, accent.A(0.45f), Vector3.zero,
                new Vector2(7f, 7f), 4, true, "GoalGlow");
            Art.AddSprite(transform, Art.SoftRing, accent.A(0.35f), Vector3.zero,
                new Vector2(4.2f, 4.2f), 5, true, "GoalHalo");

            for (int i = 0; i < 3; i++)
            {
                var ring = Art.AddSprite(transform, Art.Ring, accent.A(0.9f - i * 0.2f), Vector3.zero,
                    new Vector2(1.4f + i * 0.55f, 1.4f + i * 0.55f), 6 + i, true, "GoalRing");
                _rings.Add(ring.transform);
            }

            _core = Art.CreateOrbVisual(transform, Art.White, 0.42f, 8, "GoalCore").transform;
            Art.AddSprite(transform, Art.Diamond, accent.A(0.8f), Vector3.zero,
                new Vector2(0.55f, 0.55f), 9, true, "GoalDiamond");

            var beam = Art.AddSprite(transform, Art.WhiteSprite, accent.A(0.10f), new Vector3(0f, 2f, 0f),
                new Vector2(0.35f, 6f), 3, true, "GoalBeam");
            beam.gameObject.AddComponent<PulseAlpha>();

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.2f;
        }

        void Update()
        {
            if (_rings.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < _rings.Count; i++)
            {
                float dir = i % 2 == 0 ? 1f : -1f;
                _rings[i].localRotation = Quaternion.Euler(0f, 0f, t * (22f + i * 14f) * dir + _phase);
                float s = 1f + Mathf.Sin(t * 2.2f + i * 1.7f) * 0.06f;
                _rings[i].localScale = new Vector3(s, s, 1f);
            }
            if (_core != null)
            {
                float s = 0.9f + Mathf.Sin(t * 4f) * 0.08f;
                _core.localScale = new Vector3(s, s, 1f);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_done) return;
            var p = other.GetComponent<ReboundPlayer>();
            if (p == null || !p.Alive) return;
            // Co-op exits are decided by CoopSession (all living players must be
            // at the goal), not by the first ball that touches the ring.
            if (_game != null && _game.Coop != null && _game.Coop.IsCoop) return;
            _done = true;
            if (_game != null) _game.CompleteLevel();
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    public class ReboundOrb : MonoBehaviour
    {
        public int Index;
        public bool Collected;

        [SerializeField] ReboundGame _game;
        [SerializeField] Transform _visual;
        [SerializeField] SpriteRenderer _ring;
        float _phase;

        public void Bind(ReboundGame game)
        {
            _game = game;
            Collected = false;
            _phase = transform.position.x * 0.9f + transform.position.y * 0.37f;
            if (_visual == null) _visual = transform.Find("OrbVisual");
            if (_visual != null && _ring == null)
                _ring = _visual.Find("Ring")?.GetComponent<SpriteRenderer>();
            var col = GetComponent<CircleCollider2D>();
            if (col != null) col.enabled = true;
            gameObject.SetActive(true);
        }

        public void Setup(ReboundGame game, int index, Vector2 pos)
        {
            _game = game;
            Index = index;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            _phase = pos.x * 0.9f + pos.y * 0.37f;

            var root = Art.CreateOrbVisual(transform, Art.Magenta, 0.42f, 5, "OrbVisual");
            _visual = root.transform;
            _ring = root.transform.Find("Ring")?.GetComponent<SpriteRenderer>();

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
        }

        void Update()
        {
            if (Collected || _visual == null) return;
            float bob = Mathf.Sin(Time.time * 2.2f + _phase) * 0.16f;
            _visual.localPosition = new Vector3(0f, bob, 0f);
            if (_ring != null) _ring.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 70f + _phase * 30f);
            float s = 1f + Mathf.Sin(Time.time * 3f + _phase) * 0.06f;
            _visual.localScale = new Vector3(s, s, 1f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (Collected) return;
            var p = other.GetComponent<ReboundPlayer>();
            if (p == null || !p.Alive) return;
            Collected = true;
            var col = GetComponent<CircleCollider2D>();
            if (col != null) col.enabled = false;
            if (_game != null) _game.OnOrbCollected(this);
            gameObject.SetActive(false);
        }
    }
}

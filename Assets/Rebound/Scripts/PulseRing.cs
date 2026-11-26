using UnityEngine;

namespace Rebound
{
    /// <summary>Expanding pulse wave spawned by pulse hazards.</summary>
    public class PulseRing : MonoBehaviour
    {
        ReboundHazard _owner;
        ReboundGame _game;
        float _range;
        float _t;
        float _life = 1.15f;
        SpriteRenderer _sr;
        CircleCollider2D _col;
        Color _color;

        public void Setup(ReboundHazard owner, float range, ReboundGame game)
        {
            _owner = owner;
            _game = game;
            _range = range;
            _sr = GetComponent<SpriteRenderer>();
            _color = _sr != null ? _sr.color : Art.Cyan.A(0.8f);

            _col = gameObject.AddComponent<CircleCollider2D>();
            _col.isTrigger = true;
            _col.radius = 0.36f;
            transform.localScale = Vector3.one * 0.7f;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / _life);
            float s = Mathf.Lerp(0.7f, _range * 2.8f, k);
            transform.localScale = new Vector3(s, s, 1f);
            if (_sr != null) _sr.color = _color.A(Mathf.Lerp(0.8f, 0f, k));
            if (k >= 1f) Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (_owner != null && _owner.Disabled) return;
            var p = other.GetComponent<ReboundPlayer>();
            if (p == null || !p.Alive) return;
            if (_game != null) _game.KillPlayer("PULSE");
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Rebound
{
    /// <summary>A bridge, door or platform driven by one or more co-op sources.</summary>
    public class CoopTarget : CoopMechanism
    {
        public Vector2 offset = new Vector2(0f, 5f);
        public float angleOffset;
        public float speed = 5f;
        public bool requireAllSources;
        public bool invert;
        public bool latch;
        public bool fadeWhenOn;
        public Color onColor = Color.white;

        readonly HashSet<int> _sources = new HashSet<int>();
        readonly HashSet<int> _on = new HashSet<int>();
        Vector2 _basePos;
        Quaternion _baseRot;
        Rigidbody2D _body;
        SpriteRenderer[] _renderers;
        Color[] _baseColors;
        bool _latched;

        public override void Bind(CoopSession session)
        {
            _basePos = transform.position;
            _baseRot = transform.rotation;
            _body = GetComponent<Rigidbody2D>();
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++) _baseColors[i] = _renderers[i].color;
            _sources.Clear();
            _on.Clear();
            _latched = false;
        }

        public void AddSource(int sourceId)
        {
            if (sourceId >= 0) _sources.Add(sourceId);
        }

        public void SetSource(int sourceId, bool on)
        {
            if (sourceId < 0) return;
            _sources.Add(sourceId);
            if (on) _on.Add(sourceId); else _on.Remove(sourceId);
            if (latch && on) _latched = true;
            bool result = requireAllSources
                ? (_sources.Count > 0 && _on.Count == _sources.Count)
                : (_on.Count > 0 || _latched);
            if (invert) result = !result;
            active = result;
            value = result ? 1f : 0f;
        }

        public override void ApplyState(bool on, float v)
        {
            active = on;
            value = v;
        }

        public override void ResetMechanism()
        {
            base.ResetMechanism();
            _sources.Clear();
            _on.Clear();
            _latched = false;
        }

        void Update()
        {
            if (_basePos == Vector2.zero && _sources.Count == 0 && !active) _basePos = transform.position;
            Vector2 target = _basePos + (active ? offset : Vector2.zero);
            Quaternion rot = _baseRot * Quaternion.Euler(0f, 0f, active ? angleOffset : 0f);
            if (_body == null)
            {
                transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, 180f * speed * Time.deltaTime);
            }

            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    Color c = _baseColors[i];
                    if (active && fadeWhenOn) c.a *= 0.18f;
                    else if (active) c = Color.Lerp(c, onColor, 0.55f);
                    _renderers[i].color = c;
                }
            }
        }

        void FixedUpdate()
        {
            Vector2 target = _basePos + (active ? offset : Vector2.zero);
            Quaternion rot = _baseRot * Quaternion.Euler(0f, 0f, active ? angleOffset : 0f);
            float dt = Mathf.Max(0.0001f, Time.fixedDeltaTime);
            Vector2 next = Vector2.MoveTowards(transform.position, target, speed * dt);
            transform.position = new Vector3(next.x, next.y, transform.position.z);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, rot, 180f * speed * dt);
            // Keep the kinematic body in step so colliders and riders follow the pad.
            if (_body != null)
            {
                _body.position = next;
                _body.rotation = transform.eulerAngles.z;
            }
        }
    }
}

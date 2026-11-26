using UnityEngine;

namespace Rebound
{
    /// <summary>Slow alpha pulse for the goal beam sprite.</summary>
    public class PulseAlpha : MonoBehaviour
    {
        SpriteRenderer _sr;
        Color _base;

        void Start() { _sr = GetComponent<SpriteRenderer>(); if (_sr != null) _base = _sr.color; }

        void Update()
        {
            if (_sr == null) return;
            _sr.color = _base.A(_base.a * (0.55f + Mathf.Sin(Time.time * 2.4f) * 0.45f));
        }
    }
}

using UnityEngine;

namespace Rebound
{
    /// <summary>One-shot expanding ring used by white bounce pads.</summary>
    public class ExpandRing : MonoBehaviour
    {
        public float life = 0.45f;
        public float startScale = 1f;
        public float endScale = 6f;
        float _t;
        SpriteRenderer _sr;
        Color _color;

        void Start()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _color = _sr.color;
        }

        void Update()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / life);
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, k);
            if (_sr != null) _sr.color = _color.A(_color.a * (1f - k));
            if (k >= 1f) Destroy(gameObject);
        }
    }
}

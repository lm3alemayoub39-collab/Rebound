using UnityEngine;

namespace Rebound
{
    /// <summary>Short-lived particle shard emitted by bursts and collapsing platforms.</summary>
    public class ReboundShard : MonoBehaviour
    {
        float _t;

        void Update()
        {
            _t += Time.deltaTime;
            float k = 1f - _t / 0.5f;
            if (k < 0f) { Destroy(gameObject); return; }
            transform.localScale = Vector3.one * Mathf.Max(0.01f, k);
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = sr.color.A(Mathf.Max(0f, k));
        }
    }
}

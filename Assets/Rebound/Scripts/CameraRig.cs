using UnityEngine;

namespace Rebound
{
    public class ReboundCamera : MonoBehaviour
    {
        public Transform Target;
        public Transform[] Group;
        public float GroupPadding = 3.5f;
        public Vector2 Offset = new Vector2(1.8f, 1.2f);
        public float SmoothTime = 0.22f;
        public float MenuSize = 6.2f;
        public float GameSize = 6.4f;

        Camera _cam;
        Vector3 _velocity;
        float _shakeAmount;
        float _shakeTime;
        float _shakeDuration;
        bool _menu = true;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null) _cam.orthographicSize = MenuSize;
        }

        public void SetMenu()
        {
            _menu = true;
            Target = null;
            Group = null;
            transform.position = new Vector3(0f, 0f, -10f);
            if (_cam != null)
            {
                _cam.orthographicSize = MenuSize;
                _cam.backgroundColor = Color.black;
            }
            _velocity = Vector3.zero;
        }

        public void Follow(Transform target, bool snap)
        {
            _menu = false;
            Group = null;
            Target = target;
            if (_cam != null)
            {
                _cam.orthographicSize = GameSize;
                _cam.backgroundColor = Color.black;
            }
            if (snap && target != null)
            {
                transform.position = new Vector3(target.position.x + Offset.x, target.position.y + Offset.y, -10f);
                _velocity = Vector3.zero;
            }
        }

        public void FollowGroup(Transform[] targets, bool snap)
        {
            _menu = false;
            Group = targets;
            Target = targets != null && targets.Length > 0 ? targets[0] : null;
            if (_cam != null) _cam.orthographicSize = GameSize;
            if (snap && targets != null && targets.Length > 0)
            {
                transform.position = new Vector3(targets[0].position.x + Offset.x, targets[0].position.y + Offset.y, -10f);
                _velocity = Vector3.zero;
            }
        }

        public void Shake(float amount, float duration)
        {
            if (!Save.ScreenShake) return;
            _shakeAmount = Mathf.Max(_shakeAmount, amount);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
            _shakeTime = Mathf.Max(_shakeTime, duration);
        }

        void LateUpdate()
        {
            if (_menu || Target == null)
            {
                _shakeTime = 0f;
                return;
            }

            Vector3 desired = new Vector3(Target.position.x + Offset.x, Target.position.y + Offset.y, -10f);
            float size = GameSize;

            if (Group != null && Group.Length > 1)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                for (int i = 0; i < Group.Length; i++)
                {
                    if (Group[i] == null) continue;
                    Vector3 p = Group[i].position;
                    minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
                }
                if (minX <= maxX)
                {
                    desired = new Vector3((minX + maxX) * 0.5f + Offset.x, (minY + maxY) * 0.5f + Offset.y, -10f);
                    float aspect = _cam != null ? _cam.aspect : 1.8f;
                    float needH = (maxY - minY) * 0.5f + GroupPadding;
                    float needW = (maxX - minX) * 0.5f + GroupPadding;
                    size = Mathf.Clamp(Mathf.Max(needH, needW / Mathf.Max(0.5f, aspect)), GameSize, 16f);
                }
            }

            if (_cam != null) _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, size, 1f - Mathf.Exp(-4f * Time.deltaTime));

            var rb = Target.GetComponent<Rigidbody2D>();
            if (rb != null && Group == null)
            {
                desired.x += Mathf.Clamp(rb.linearVelocity.x * 0.12f, -1.6f, 1.6f);
                desired.y += Mathf.Clamp(rb.linearVelocity.y * 0.05f, -0.6f, 0.6f);
            }

            Vector3 pos = Vector3.SmoothDamp(transform.position, desired, ref _velocity, SmoothTime);
            pos.z = -10f;

            if (_shakeTime > 0f)
            {
                _shakeTime -= Time.deltaTime;
                float k = Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
                float amp = _shakeAmount * k * k;
                pos.x += Random.Range(-amp, amp);
                pos.y += Random.Range(-amp, amp);
                if (_shakeTime <= 0f) _shakeAmount = 0f;
            }

            transform.position = pos;
        }
    }
}

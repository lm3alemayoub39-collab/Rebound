using UnityEngine;

namespace Rebound
{
    /// <summary>See-saw bridge: balanced only while balls occupy both sides.</summary>
    public class CoopTiltPlatform : CoopMechanism
    {
        public int[] targetIds = new int[0];
        public float halfWidth = 6f;
        public float maxAngle = 16f;
        public float balanceTime = 0.8f;
        public bool latch;
        public Color activeColor = Color.green;

        float _timer;
        bool _latched;
        Rigidbody2D _body;
        SpriteRenderer _edge;
        Color _baseColor;

        public override void Bind(CoopSession session)
        {
            _body = GetComponent<Rigidbody2D>();
            _edge = transform.Find("Edge")?.GetComponent<SpriteRenderer>();
            if (_edge == null) _edge = GetComponentInChildren<SpriteRenderer>();
            if (_edge != null) _baseColor = _edge.color;
            _timer = 0f;
            _latched = false;
        }

        public override void ResetMechanism()
        {
            base.ResetMechanism();
            _timer = 0f;
            _latched = false;
        }

        public override void HostTick(CoopSession session)
        {
            if (session == null) return;
            int left = 0, right = 0;
            Vector2 c = transform.position;
            var team = session.Team;
            for (int i = 0; i < team.Count; i++)
            {
                var p = team[i];
                if (!p.alive || p.body == null) continue;
                Vector3 pos = p.body.transform.position;
                if (pos.y < c.y - 0.4f || pos.y > c.y + 2.1f) continue;
                if (Mathf.Abs(pos.x - c.x) > halfWidth) continue;
                if (pos.x < c.x - 0.6f) left++;
                else if (pos.x > c.x + 0.6f) right++;
            }

            float angle = (right - left) * maxAngle;
            if (left > 0 && right > 0)
            {
                _timer += Time.deltaTime;
                angle *= Mathf.Clamp01(1f - _timer / Mathf.Max(0.1f, balanceTime));
            }
            else
            {
                _timer = 0f;
            }
            value = angle;
            bool balanced = left > 0 && right > 0 && _timer >= balanceTime;
            if (balanced && latch) _latched = true;
            active = balanced || _latched;
            if (_latched) value = 0f;
            for (int i = 0; i < targetIds.Length; i++) session.PowerTarget(targetIds[i], id, active);
            if (_edge != null) _edge.color = active ? activeColor.A(0.95f) : _baseColor;
        }

        public override void ApplyState(bool on, float v)
        {
            base.ApplyState(on, v);
            if (_edge != null) _edge.color = on ? activeColor.A(0.95f) : _baseColor;
        }

        void FixedUpdate()
        {
            Quaternion target = Quaternion.Euler(0f, 0f, value);
            float dt = Mathf.Max(0.0001f, Time.fixedDeltaTime);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 180f * dt);
            if (_body != null) _body.rotation = transform.eulerAngles.z;
        }
    }
}

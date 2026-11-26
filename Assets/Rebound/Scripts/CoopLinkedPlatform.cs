using UnityEngine;

namespace Rebound
{
    /// <summary>Powers targets only while the whole team moves in one direction.</summary>
    public class CoopLinkedPlatform : CoopMechanism
    {
        public int[] targetIds = new int[0];
        public float holdTime = 0.65f;
        public float latchDuration = 8f;
        public Color activeColor = Color.green;

        float _timer;
        float _latchUntil;
        SpriteRenderer _glow;
        Color _baseColor;

        public override void Bind(CoopSession session)
        {
            _glow = transform.Find("Glow")?.GetComponent<SpriteRenderer>();
            if (_glow == null) _glow = GetComponentInChildren<SpriteRenderer>();
            if (_glow != null) _baseColor = _glow.color;
            _timer = 0f;
            _latchUntil = -1f;
        }

        public override void ResetMechanism()
        {
            base.ResetMechanism();
            _timer = 0f;
            _latchUntil = -1f;
        }

        public override void HostTick(CoopSession session)
        {
            if (session == null) return;
            float speed = session.VelocityCongruence();
            if (speed > 0f) _timer += Time.deltaTime;
            else _timer = Mathf.Max(0f, _timer - Time.deltaTime * 2f);

            if (_timer >= holdTime)
            {
                _timer = 0f;
                _latchUntil = Time.time + latchDuration;
            }
            active = Time.time < _latchUntil;
            value = Mathf.Clamp01(_timer / Mathf.Max(0.01f, holdTime));
            for (int i = 0; i < targetIds.Length; i++) session.PowerTarget(targetIds[i], id, active);
            if (_glow != null) _glow.color = active ? activeColor.A(0.9f) : _baseColor;
        }

        public override void ApplyState(bool on, float v)
        {
            base.ApplyState(on, v);
            if (_glow != null) _glow.color = on ? activeColor.A(0.9f) : _baseColor;
        }
    }
}

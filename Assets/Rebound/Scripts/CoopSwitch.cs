using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// Pressure plate. Can require a player count, a colour slot, a total
    /// weight (players + cubes), or a timed/latching press.
    /// </summary>
    public class CoopSwitch : CoopMechanism
    {
        public int[] targetIds = new int[0];
        public int requiredPlayers = 1;
        public float requiredWeight;
        public int colorSlot = -1;
        public bool latch;
        public bool autoReset;
        public float resetTime = 1.8f;
        public Vector2 areaHalf = new Vector2(1.1f, 0.85f);
        public Color activeColor = Color.white;

        SpriteRenderer _glow;
        SpriteRenderer _plate;
        Color _baseGlow;
        Color _basePlate;
        bool _latched;
        float _releaseAt;

        public override void Bind(CoopSession session)
        {
            _glow = transform.Find("Glow")?.GetComponent<SpriteRenderer>();
            _plate = transform.Find("Plate")?.GetComponent<SpriteRenderer>();
            if (_glow != null) _baseGlow = _glow.color;
            if (_plate != null) _basePlate = _plate.color;
            _latched = false;
            _releaseAt = -1f;
        }

        public override void ResetMechanism()
        {
            base.ResetMechanism();
            _latched = false;
            _releaseAt = -1f;
        }

        public override void HostTick(CoopSession session)
        {
            if (session == null) return;
            Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.28f);
            bool on;
            if (requiredWeight > 0f)
            {
                on = session.TotalWeightInArea(center, areaHalf) >= requiredWeight - 0.01f;
            }
            else if (colorSlot >= 0)
            {
                on = session.PlayersInArea(center, areaHalf, colorSlot) >= Mathf.Max(1, requiredPlayers);
            }
            else
            {
                on = session.PlayersInArea(center, areaHalf) >= Mathf.Max(1, requiredPlayers);
            }

            if (on) _releaseAt = -1f;
            else if (autoReset && active && _releaseAt < 0f) _releaseAt = Time.time + resetTime;

            bool result = on || _latched;
            if (on && latch) _latched = true;
            if (autoReset && _releaseAt > 0f && Time.time >= _releaseAt)
            {
                _releaseAt = -1f;
                _latched = false;
                result = false;
            }
            active = result;
            value = result ? 1f : 0f;

            for (int i = 0; i < targetIds.Length; i++)
                session.PowerTarget(targetIds[i], id, result);

            RefreshVisual();
        }

        public override void ApplyState(bool on, float v)
        {
            base.ApplyState(on, v);
            RefreshVisual();
        }

        void RefreshVisual()
        {
            if (_glow != null) _glow.color = active ? activeColor.A(_baseGlow.a) : _baseGlow;
            if (_plate != null) _plate.color = active ? Color.Lerp(_basePlate, activeColor, 0.7f) : _basePlate;
        }
    }
}

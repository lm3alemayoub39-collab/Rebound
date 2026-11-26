using UnityEngine;

namespace Rebound
{
    /// <summary>Bounce timing pad: the required number of balls must bounce inside the window.</summary>
    public class CoopSyncPad : CoopMechanism
    {
        public int[] targetIds = new int[0];
        public int requiredPlayers = 2;
        public float window = 1.4f;
        public bool latch;
        public Vector2 areaHalf = new Vector2(1.6f, 1.8f);
        public Color activeColor = Color.yellow;

        bool _latched;
        SpriteRenderer _glow;
        Color _baseColor;

        public override void Bind(CoopSession session)
        {
            _glow = transform.Find("Glow")?.GetComponent<SpriteRenderer>();
            if (_glow == null) _glow = GetComponentInChildren<SpriteRenderer>();
            if (_glow != null) _baseColor = _glow.color;
            _latched = false;
        }

        public override void ResetMechanism()
        {
            base.ResetMechanism();
            _latched = false;
        }

        public override void HostTick(CoopSession session)
        {
            if (session == null) return;
            Vector2 center = transform.position;
            int hits = 0;
            var team = session.Team;
            for (int i = 0; i < team.Count; i++)
            {
                var p = team[i];
                if (!p.alive || p.body == null) continue;
                Vector3 pos = p.body.transform.position;
                if (Mathf.Abs(pos.x - center.x) > areaHalf.x || Mathf.Abs(pos.y - center.y) > areaHalf.y) continue;
                if (Time.time - p.lastBounce <= window) hits++;
            }
            bool on = hits >= Mathf.Min(requiredPlayers, Mathf.Max(1, team.Count));
            if (on && latch) _latched = true;
            active = on || _latched;
            value = active ? 1f : 0f;
            for (int i = 0; i < targetIds.Length; i++) session.PowerTarget(targetIds[i], id, active);
            Refresh();
        }

        public override void ApplyState(bool on, float v)
        {
            base.ApplyState(on, v);
            Refresh();
        }

        void Refresh()
        {
            if (_glow != null) _glow.color = active ? activeColor.A(0.85f) : _baseColor;
        }
    }
}

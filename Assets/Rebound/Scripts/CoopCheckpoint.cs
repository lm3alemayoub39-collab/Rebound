using UnityEngine;

namespace Rebound
{
    /// <summary>Shared checkpoint pad: lights up only when the whole team is inside.</summary>
    public class CoopCheckpoint : CoopMechanism
    {
        public int slot;
        public Vector2 areaHalf = new Vector2(2f, 1.6f);
        public Color activeColor = Color.green;

        SpriteRenderer _ring;
        Color _baseColor;

        public override void Bind(CoopSession session)
        {
            _ring = transform.Find("Ring")?.GetComponent<SpriteRenderer>();
            if (_ring == null) _ring = GetComponentInChildren<SpriteRenderer>();
            if (_ring != null) _baseColor = _ring.color;
        }

        public bool Contains(Vector3 position)
        {
            Vector2 c = transform.position;
            return Mathf.Abs(position.x - c.x) <= areaHalf.x && Mathf.Abs(position.y - c.y) <= areaHalf.y;
        }

        public override void ApplyState(bool on, float v)
        {
            base.ApplyState(on, v);
            if (_ring != null) _ring.color = on ? activeColor.A(0.95f) : _baseColor;
        }
    }
}

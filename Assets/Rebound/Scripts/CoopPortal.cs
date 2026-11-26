using UnityEngine;

namespace Rebound
{
    /// <summary>Linked teleport gate. The owner of each ball triggers its own portal.</summary>
    public class CoopPortal : CoopMechanism
    {
        public int targetId = -1;
        public Color portalColor = Color.magenta;
        Transform _visual;

        public override void Bind(CoopSession session)
        {
            _visual = transform.Find("Visual");
            if (_visual == null) _visual = transform;
        }

        void Update()
        {
            if (_visual == null) return;
            float s = 1f + Mathf.Sin(Time.time * 3f + id * 1.7f) * 0.08f;
            _visual.localScale = new Vector3(s, s, 1f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<ReboundPlayer>();
            if (player == null || !player.Alive) return;
            var session = Session;
            if (session == null || !session.IsCoop) return;
            if (player.IsLocal) session.Teleport(player, id);
        }
    }
}

using UnityEngine;

namespace Rebound
{
    /// <summary>Team launch marker: bouncing here with a partner nearby launches the ball high.</summary>
    public class CoopLaunchPad : MonoBehaviour
    {
        public float launchSpeed = 22f;
        public float partnerRadius = 3.2f;
        public Color color = Color.green;

        float _cooldown;
        SpriteRenderer _glow;

        void Awake() { _glow = GetComponentInChildren<SpriteRenderer>(); }

        void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            if (_glow != null) _glow.color = color.A(_cooldown > 0f ? 0.2f : 0.75f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<ReboundPlayer>();
            if (player == null || !player.Alive || _cooldown > 0f) return;
            var session = CoopSession.Instance;
            if (session == null || !session.IsCoop || session.Players.Count < 2) return;
            bool partner = false;
            for (int i = 0; i < session.Players.Count; i++)
            {
                var p = session.Players[i];
                if (p.body == null || p.body == player || !p.alive) continue;
                if (Vector2.Distance(p.body.transform.position, transform.position) <= partnerRadius) { partner = true; break; }
            }
            if (!partner) return;
            player.Launch(new Vector2(player.Velocity.x * 0.35f, launchSpeed));
            _cooldown = 1.2f;
            if (session.Game != null && session.Game.UI != null) session.Game.UI.ShowToast("PLAYER LAUNCH!");
        }
    }
}

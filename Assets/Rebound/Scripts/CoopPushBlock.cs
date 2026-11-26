using UnityEngine;

namespace Rebound
{
    /// <summary>Physics cube that players can push. Host simulates; clients mirror.</summary>
    public class CoopPushBlock : MonoBehaviour
    {
        public int id;
        public float weight = 3f;
        public Vector2 startPos;
        public Vector2 Velocity { get { return _body != null ? _body.linearVelocity : Vector2.zero; } }

        Rigidbody2D _body;
        bool _authority;

        void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody2D>();
            startPos = transform.position;
        }

        public void SetAuthority(bool on)
        {
            _authority = on;
            if (_body == null) return;
            _body.bodyType = on ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
            _body.simulated = true;
            _body.gravityScale = on ? 1f : 0f;
            _body.linearDamping = on ? 1.6f : 0f;
            _body.angularDamping = 4f;
            if (!on) _body.linearVelocity = Vector2.zero;
        }

        public void Bind(CoopSession session)
        {
            _body = GetComponent<Rigidbody2D>();
            if (_body == null) _body = gameObject.AddComponent<Rigidbody2D>();
            SetAuthority(session == null || session.HasAuthority);
        }

        public void ApplyState(NetBlockState state)
        {
            if (_authority || _body == null) return;
            transform.position = new Vector3(state.x, state.y, 0f);
            transform.rotation = Quaternion.Euler(0f, 0f, state.rot);
            _body.linearVelocity = new Vector2(state.vx, state.vy);
        }

        public void ResetBlock()
        {
            transform.position = new Vector3(startPos.x, startPos.y, 0f);
            transform.rotation = Quaternion.identity;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }
    }
}

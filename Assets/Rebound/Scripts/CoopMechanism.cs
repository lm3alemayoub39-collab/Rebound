using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// Base class for puzzle devices whose state is decided by the host and
    /// mirrored to other clients. Scene-baked devices are given stable ids by
    /// the level author so snapshots stay tiny.
    /// </summary>
    public abstract class CoopMechanism : MonoBehaviour
    {
        public int id = -1;
        public bool active;
        public float value;

        protected CoopSession Session { get { return CoopSession.Instance; } }

        public virtual void Bind(CoopSession session) { }

        public virtual void HostTick(CoopSession session) { }

        public virtual void ApplyState(bool on, float v)
        {
            active = on;
            value = v;
        }

        public virtual void ResetMechanism()
        {
            active = false;
            value = 0f;
        }
    }
}

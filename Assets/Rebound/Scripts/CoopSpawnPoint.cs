using UnityEngine;

namespace Rebound
{
    /// <summary>Baked spawn marker for a co-op chamber.</summary>
    public class CoopSpawnPoint : MonoBehaviour
    {
        public int slot;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = NetClient.TeamColor(slot);
            Gizmos.DrawWireSphere(transform.position, 0.6f);
        }
    }
}

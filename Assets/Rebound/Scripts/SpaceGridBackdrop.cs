using UnityEngine;

namespace Rebound
{
    /// <summary>Keeps the space grid centred on the active camera.</summary>
    public class SpaceGridBackdrop : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            transform.position = new Vector3(p.x, p.y, 0f);
        }
    }
}

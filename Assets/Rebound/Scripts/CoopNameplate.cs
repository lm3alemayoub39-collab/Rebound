using UnityEngine;

namespace Rebound
{
    /// <summary>
    /// World-space label above a ball. It billboards toward that player's own
    /// viewport camera so split-screen labels stay correctly oriented.
    /// </summary>
    public class CoopNameplate : MonoBehaviour
    {
        TextMesh _text;
        ReboundPlayer _owner;
        Transform _follow;
        Vector3 _offset = new Vector3(0f, 1.25f, 0f);

        public void Bind(string name, Color color, ReboundPlayer owner)
        {
            _text = GetComponent<TextMesh>();
            _owner = owner;
            _follow = owner != null ? owner.transform : transform.parent;
            if (_text == null) _text = gameObject.AddComponent<TextMesh>();
            _text.text = name.ToUpperInvariant();
            _text.font = Art.UIFont;
            if (_text.font != null && _text.GetComponent<MeshRenderer>() != null)
                _text.GetComponent<MeshRenderer>().sharedMaterial = _text.font.material;
            _text.fontSize = 44;
            _text.characterSize = 0.055f;
            _text.anchor = TextAnchor.MiddleCenter;
            _text.alignment = TextAlignment.Center;
            _text.color = color;
            transform.localScale = Vector3.one;
            UpdatePose();
        }

        void LateUpdate() { UpdatePose(); }

        void UpdatePose()
        {
            if (_follow == null)
            {
                if (transform.parent != null) _follow = transform.parent;
                else return;
            }
            transform.position = _follow.position + _offset;

            Camera cam = _owner != null ? _owner.AimCamera : null;
            if (cam == null) cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(cam.transform.position - transform.position, Vector3.up);
        }
    }
}

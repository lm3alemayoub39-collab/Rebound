using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rebound
{
    /// <summary>Hover scale + glow feedback for authored menu buttons.</summary>
    public class UIButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform scaleTarget;
        public Image glow;
        public Color accent = Color.white;
        public float hoverScale = 1.035f;

        bool _hover;
        float _t;

        public void OnPointerEnter(PointerEventData eventData) { _hover = true; }
        public void OnPointerExit(PointerEventData eventData) { _hover = false; }

        void Update()
        {
            _t = Mathf.MoveTowards(_t, _hover ? 1f : 0f, Time.unscaledDeltaTime * 9f);
            if (scaleTarget != null)
            {
                float s = Mathf.Lerp(1f, hoverScale, _t);
                scaleTarget.localScale = new Vector3(s, s, 1f);
            }
            if (glow != null) glow.color = accent.A(0.10f + _t * 0.16f);
        }
    }
}

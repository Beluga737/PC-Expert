using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PCExpert
{
    /// <summary>Quiet pointer feedback for runtime-built buttons: hover overlay and a small press scale.</summary>
    public class UiButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public Image overlay;
        public Color overlayColor = Color.white;
        public float hoverAlpha = 0.05f;
        public float pressAlpha = 0.08f;
        public float pressScale = 0.98f;
        public bool interactable = true;

        private bool _hovered, _pressed;
        private float _hoverT, _pressT;

        public void SetInteractable(bool value)
        {
            interactable = value;
            if (!value) { _hovered = false; _pressed = false; }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!interactable) return;
            _hovered = true;
            AudioDirector.PlayHover();
        }
        public void OnPointerExit(PointerEventData eventData) { _hovered = false; _pressed = false; }
        public void OnPointerDown(PointerEventData eventData) { if (interactable) _pressed = true; }
        public void OnPointerUp(PointerEventData eventData) { _pressed = false; }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _hoverT = 0f;
            _pressT = 0f;
            Apply();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _hoverT = Mathf.MoveTowards(_hoverT, _hovered ? 1f : 0f, dt / 0.14f);
            _pressT = Mathf.MoveTowards(_pressT, _pressed ? 1f : 0f, dt / 0.10f);
            Apply();
        }

        private void Apply()
        {
            float hover = EaseOut(_hoverT);
            float press = EaseOut(_pressT);
            if (overlay != null)
            {
                Color c = overlayColor;
                c.a = Mathf.Max(hoverAlpha * hover, pressAlpha * press);
                overlay.color = c;
            }
            float s = 1f + (pressScale - 1f) * press;
            transform.localScale = new Vector3(s, s, 1f);
        }

        private static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }
    }
}

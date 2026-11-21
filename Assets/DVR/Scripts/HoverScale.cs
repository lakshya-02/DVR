using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DVR
{
    // Grows a button slightly while a controller ray rests on it. Added at runtime by DiscDeck.
    public sealed class HoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float Grown = 1.05f;
        private float target = 1;
        private Selectable selectable;

        private void Awake() => selectable = GetComponent<Selectable>();

        public void OnPointerEnter(PointerEventData eventData) =>
            target = selectable == null || selectable.interactable ? Grown : 1;

        public void OnPointerExit(PointerEventData eventData) => target = 1;

        private void OnDisable()
        {
            target = 1;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            var scale = transform.localScale.x;
            if (Mathf.Approximately(scale, target)) return;
            scale = Mathf.MoveTowards(scale, target, Time.unscaledDeltaTime * 0.6f);
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}

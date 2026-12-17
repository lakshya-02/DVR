using System.Collections;
using UnityEngine;

namespace DVR
{
    // Fades and lifts a floating panel in, and fades it down out. Added at runtime by DiscDeck.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PanelMotion : MonoBehaviour
    {
        private const float Lift = 0.025f;
        private CanvasGroup group;
        private Vector3 home;
        private bool homeKnown;
        private Coroutine running;

        public void Show()
        {
            Prepare();
            if (running != null) StopCoroutine(running);
            if (!gameObject.activeSelf) group.alpha = 0;
            gameObject.SetActive(true);
            running = StartCoroutine(Animate(0.2f, true));
        }

        public void Hide()
        {
            Prepare();
            if (!gameObject.activeInHierarchy) { gameObject.SetActive(false); return; }
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(Animate(0.14f, false));
        }

        private void Prepare()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (homeKnown) return;
            home = transform.localPosition;
            homeKnown = true;
        }

        private IEnumerator Animate(float duration, bool show)
        {
            group.interactable = show;
            var from = group.alpha;
            for (var t = 0f; t < 1; t += Time.unscaledDeltaTime / duration)
            {
                var e = 1 - (1 - t) * (1 - t);
                group.alpha = Mathf.Lerp(from, show ? 1 : 0, e);
                var offset = show ? Lift * (1 - e) : Lift * 0.6f * e;
                transform.localPosition = home + Vector3.down * offset;
                yield return null;
            }
            group.alpha = show ? 1 : 0;
            transform.localPosition = home;
            running = null;
            if (!show) gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            // An interrupted animation must not leave the panel half-faded or displaced.
            running = null;
            if (group != null) group.alpha = 1;
            if (homeKnown) transform.localPosition = home;
        }
    }
}

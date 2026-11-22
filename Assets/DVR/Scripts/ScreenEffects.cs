using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DVR
{
    // TV feel on the projection screen: tuning static, CRT power on and off, and a channel banner.
    public sealed class ScreenEffects : MonoBehaviour
    {
        [SerializeField] private Television television;
        [SerializeField] private RectTransform picture;
        [SerializeField] private RawImage staticNoise;
        [SerializeField] private Image powerLine;
        [SerializeField] private CanvasGroup banner;
        [SerializeField] private TMP_Text bannerNumber, bannerName, bannerDetail;

        private bool hadPicture;
        private bool tuning;
        private float tuneUntil;
        private Coroutine bannerRoutine, powerRoutine;
        private Vector2 bannerHome;

        private void Awake()
        {
            bannerHome = ((RectTransform)banner.transform).anchoredPosition;
            banner.alpha = 0;
            staticNoise.enabled = false;
            powerLine.enabled = false;
        }

        // Show static until the next picture arrives (or the attempt gives up).
        public void Tune()
        {
            tuning = true;
            tuneUntil = Time.unscaledTime + 25f;
            staticNoise.enabled = true;
            SetAlpha(staticNoise, 0.9f);
        }

        public void StopTuning() => tuning = false;

        public void ShowBanner(string number, string name, string detail)
        {
            bannerNumber.text = number;
            bannerName.text = name;
            bannerDetail.text = detail;
            if (bannerRoutine != null) StopCoroutine(bannerRoutine);
            bannerRoutine = StartCoroutine(Banner());
        }

        private void Update()
        {
            var playing = television.HasPicture;
            if (playing != hadPicture)
            {
                if (powerRoutine != null) StopCoroutine(powerRoutine);
                powerRoutine = StartCoroutine(playing ? PowerOn() : PowerOff());
                if (playing) tuning = false;
            }
            hadPicture = playing;

            if (tuning && Time.unscaledTime > tuneUntil) tuning = false;
            if (!staticNoise.enabled) return;
            // Shift the noise every frame so it reads as moving snow.
            staticNoise.uvRect = new Rect(Random.value, Random.value, 1.6f, 0.9f);
            if (!tuning)
            {
                var alpha = staticNoise.color.a - Time.unscaledDeltaTime * 4f;
                SetAlpha(staticNoise, alpha);
                if (alpha <= 0) staticNoise.enabled = false;
            }
        }

        private IEnumerator PowerOn()
        {
            powerLine.enabled = false;
            for (var t = 0f; t < 1; t += Time.unscaledDeltaTime / 0.24f)
            {
                var e = 1 - (1 - t) * (1 - t);
                picture.localScale = new Vector3(Mathf.Lerp(1.04f, 1, e), Mathf.Lerp(0.015f, 1, e), 1);
                yield return null;
            }
            picture.localScale = Vector3.one;
        }

        private IEnumerator PowerOff()
        {
            picture.localScale = Vector3.one;
            powerLine.enabled = true;
            var line = powerLine.rectTransform;
            var width = ((RectTransform)line.parent).sizeDelta.x;
            for (var t = 0f; t < 1; t += Time.unscaledDeltaTime / 0.28f)
            {
                line.sizeDelta = new Vector2(width * (1 - t * t), Mathf.Lerp(10, 3, t));
                SetAlpha(powerLine, 1 - t * 0.6f);
                yield return null;
            }
            powerLine.enabled = false;
        }

        private IEnumerator Banner()
        {
            var rect = (RectTransform)banner.transform;
            for (var t = 0f; t < 1; t += Time.unscaledDeltaTime / 0.22f)
            {
                var e = 1 - (1 - t) * (1 - t) * (1 - t);
                banner.alpha = e;
                rect.anchoredPosition = bannerHome + new Vector2(-60 * (1 - e), 0);
                yield return null;
            }
            banner.alpha = 1;
            rect.anchoredPosition = bannerHome;
            yield return new WaitForSecondsRealtime(3.5f);
            for (var t = 0f; t < 1; t += Time.unscaledDeltaTime / 0.5f)
            {
                banner.alpha = 1 - t;
                yield return null;
            }
            banner.alpha = 0;
            bannerRoutine = null;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var color = graphic.color;
            color.a = Mathf.Clamp01(alpha);
            graphic.color = color;
        }
    }
}

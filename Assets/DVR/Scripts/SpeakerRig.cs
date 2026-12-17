using System.Globalization;
using System.Collections.Generic;
using Oculus.Interaction;
using UnityEngine;

namespace DVR
{
    // The room's loudspeakers: switches layouts and remembers where each speaker was put.
    public sealed class SpeakerRig : MonoBehaviour
    {
        public enum Layout { Stereo = 0, Headphones = 2 }

        [SerializeField] private SpeakerOutput[] speakers;
        [SerializeField] private SpeakerOutput headphones;
        [SerializeField] private Transform screen;
        private float screenExtent = 0.72f;
        private bool modelsVisible = true;
        public int HeadphoneChannels => headphones.CarrierChannels;

        private Pose[] defaults;
        private Layout layout;
        private readonly List<SpeakerOutput> extra = new();
        public int ExtraCount => extra.Count;

        public Layout Current => layout;
        public string Label => layout switch
        {
            Layout.Stereo => "Screen speakers",
            _ => "Headphones",
        };

        public void Configure(SpeakerOutput[] room, SpeakerOutput direct, Transform picture)
        {
            speakers = room;
            headphones = direct;
            screen = picture;
        }

        private void Awake()
        {
            defaults = new Pose[speakers.Length];
            for (var i = 0; i < speakers.Length; i++)
            {
                var t = speakers[i].transform;
                defaults[i] = new Pose(t.localPosition, t.localRotation);
                var grabbable = speakers[i].GetComponent<Grabbable>();
                var speaker = speakers[i];
                if (grabbable != null)
                    grabbable.WhenPointerEventRaised += e => { if (e.Type == PointerEventType.Unselect) Save(speaker); };
            }
            layout = PlayerPrefs.GetInt("dvr.speakers.layout", 0) == 2 ? Layout.Headphones : Layout.Stereo;
            var count = Mathf.Clamp(PlayerPrefs.GetInt("dvr.speakers.extra", 0), 0, 6) / 2 * 2;
            for (var i = 0; i < count; i++) CreateExtra();
            Apply();
        }

        private void CreateExtra()
        {
            var index = extra.Count;
            var speaker = Instantiate(speakers[index % 2], transform);
            speaker.name = "Extra speaker " + (index + 1);
            var fallback = new Pose(defaults[index % 2].position + new Vector3(0, 0, -0.7f * (index / 2 + 1)), defaults[index % 2].rotation);
            Restore(speaker, fallback);
            var grab = speaker.GetComponent<Grabbable>();
            if (grab) grab.WhenPointerEventRaised += e => { if (e.Type == PointerEventType.Unselect) Save(speaker); };
            extra.Add(speaker);
        }

        public void AddPair()
        {
            if (extra.Count >= 6) return;
            CreateExtra(); CreateExtra();
            if (layout == Layout.Headphones) layout = Layout.Stereo;
            SaveLayout();
        }

        public void RemovePair()
        {
            for (var i = 0; i < 2 && extra.Count > 0; i++)
            {
                var speaker = extra[extra.Count - 1];
                extra.RemoveAt(extra.Count - 1);
                PlayerPrefs.DeleteKey(Key(speaker));
                speaker.gameObject.SetActive(false);
                Destroy(speaker.gameObject);
            }
            SaveLayout();
        }

        public void Cycle()
        {
            layout = layout == Layout.Stereo ? Layout.Headphones : Layout.Stereo;
            SaveLayout();
        }

        private void SaveLayout()
        {
            PlayerPrefs.SetInt("dvr.speakers.layout", (int)layout);
            PlayerPrefs.SetInt("dvr.speakers.extra", extra.Count);
            PlayerPrefs.Save();
            Apply();
        }

        public void ResetPositions()
        {
            for (var i = 0; i < speakers.Length; i++)
            {
                PlayerPrefs.DeleteKey(Key(speakers[i]));
                Restore(speakers[i], defaults[i]);
            }
            for (var i = 0; i < extra.Count; i++)
            {
                PlayerPrefs.DeleteKey(Key(extra[i]));
                Restore(extra[i], new Pose(defaults[i % 2].position + new Vector3(0, 0, -0.7f * (i / 2 + 1)), defaults[i % 2].rotation));
            }
            PlayerPrefs.Save();
        }

        private void Apply()
        {
            for (var i = 0; i < speakers.Length; i++)
            {
                var role = speakers[i].Channel;
                var on = layout == Layout.Stereo && role is SpeakerOutput.Role.Left or SpeakerOutput.Role.Right;
                speakers[i].gameObject.SetActive(on);
                if (on) Restore(speakers[i], defaults[i]);
            }
            headphones.gameObject.SetActive(layout == Layout.Headphones);
            foreach (var speaker in extra) speaker.gameObject.SetActive(layout != Layout.Headphones);
            var gain = 1f / (1 + extra.Count / 2);
            foreach (var speaker in speakers) speaker.Gain = gain;
            foreach (var speaker in extra) speaker.Gain = gain;
            SetModelsVisible(modelsVisible);
        }

        private static string Key(SpeakerOutput speaker) => "dvr.screen-speaker." +
            (speaker.name.StartsWith("Extra speaker ") ? speaker.name : speaker.Channel.ToString());

        // Screen-relative poses use normalised horizontal offsets to follow screen width.
        private static void Save(SpeakerOutput speaker)
        {
            var t = speaker.transform;
            Vector3 p = t.localPosition;
            p.x /= speaker.GetComponentInParent<SpeakerRig>().screenExtent;
            Quaternion q = t.localRotation;
            PlayerPrefs.SetString(Key(speaker), string.Join(",", System.Array.ConvertAll(
                new[] { p.x, p.y, p.z, q.x, q.y, q.z, q.w }, v => v.ToString("R", CultureInfo.InvariantCulture))));
            PlayerPrefs.Save();
        }

        private static void Restore(SpeakerOutput speaker, Pose fallback)
        {
            var parts = PlayerPrefs.GetString(Key(speaker), "").Split(',');
            var values = new float[7];
            var valid = parts.Length == 7;
            for (var i = 0; valid && i < 7; i++)
                valid = float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i])
                    && !float.IsNaN(values[i]) && !float.IsInfinity(values[i]);
            var t = speaker.transform;
            var extent = speaker.GetComponentInParent<SpeakerRig>().screenExtent;
            var fallbackPosition = fallback.position;
            fallbackPosition.x *= extent / 0.72f;
            if (!valid) { t.SetLocalPositionAndRotation(fallbackPosition, fallback.rotation); return; }
            t.SetLocalPositionAndRotation(new Vector3(values[0] * extent, values[1], values[2]),
                new Quaternion(values[3], values[4], values[5], values[6]).normalized);
        }

        public void SetModelsVisible(bool visible)
        {
            modelsVisible = visible;
            foreach (var renderer in GetComponentsInChildren<Renderer>(true)) renderer.enabled = visible;
        }

        private void LateUpdate()
        {
            if (screen == null) return;
            transform.SetPositionAndRotation(screen.position, screen.rotation);
            var extent = screen.lossyScale.x * 0.52f + 0.2f;
            var ratio = extent / screenExtent;
            foreach (var speaker in speakers) ScaleOffset(speaker, ratio);
            foreach (var speaker in extra) ScaleOffset(speaker, ratio);
            screenExtent = extent;
        }

        private static void ScaleOffset(SpeakerOutput speaker, float ratio)
        {
            var p = speaker.transform.localPosition;
            p.x *= ratio;
            speaker.transform.localPosition = p;
        }
    }
}

using System.Globalization;
using Oculus.Interaction;
using UnityEngine;

namespace DVR
{
    // The room's loudspeakers: switches layouts and remembers where each speaker was put.
    public sealed class SpeakerRig : MonoBehaviour
    {
        public enum Layout { Stereo, Surround, Headphones }

        [SerializeField] private SpeakerOutput[] speakers;
        [SerializeField] private SpeakerOutput headphones;

        private Pose[] defaults;
        private Layout layout;

        public Layout Current => layout;
        public string Label => layout switch
        {
            Layout.Stereo => "Speakers: Stereo",
            Layout.Surround => "Speakers: 5.1",
            _ => "Headphones",
        };

        public void Configure(SpeakerOutput[] room, SpeakerOutput direct)
        {
            speakers = room;
            headphones = direct;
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
            layout = (Layout)Mathf.Clamp(PlayerPrefs.GetInt("dvr.speakers.layout", 0), 0, 2);
            Apply();
        }

        public void Cycle()
        {
            layout = (Layout)(((int)layout + 1) % 3);
            PlayerPrefs.SetInt("dvr.speakers.layout", (int)layout);
            PlayerPrefs.Save();
            Apply();
        }

        public void ResetPositions()
        {
            for (var i = 0; i < speakers.Length; i++)
            {
                PlayerPrefs.DeleteKey(Key(speakers[i]));
                speakers[i].transform.SetLocalPositionAndRotation(defaults[i].position, defaults[i].rotation);
            }
            PlayerPrefs.Save();
        }

        private void Apply()
        {
            for (var i = 0; i < speakers.Length; i++)
            {
                var role = speakers[i].Channel;
                var on = layout == Layout.Surround
                    || layout == Layout.Stereo && role is SpeakerOutput.Role.Left or SpeakerOutput.Role.Right;
                speakers[i].gameObject.SetActive(on);
                if (on) Restore(speakers[i], defaults[i]);
            }
            headphones.gameObject.SetActive(layout == Layout.Headphones);
        }

        private static string Key(SpeakerOutput speaker) => "dvr.speaker." + speaker.Channel;

        // Poses are kept relative to the station so they follow a recenter at the same seat.
        private static void Save(SpeakerOutput speaker)
        {
            var t = speaker.transform;
            Vector3 p = t.localPosition;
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
                valid = float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]);
            var t = speaker.transform;
            if (!valid) { t.SetLocalPositionAndRotation(fallback.position, fallback.rotation); return; }
            t.SetLocalPositionAndRotation(new Vector3(values[0], values[1], values[2]),
                new Quaternion(values[3], values[4], values[5], values[6]).normalized);
        }
    }
}

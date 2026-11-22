using UnityEngine;

namespace DVR
{
    // One loudspeaker in the room. Generates its channel from AudioBridge inside the audio chain,
    // before the spatializer, so each speaker is heard from where it stands.
    [RequireComponent(typeof(AudioSource))]
    public sealed class SpeakerOutput : MonoBehaviour
    {
        public enum Role { Left, Right, Centre, SurroundLeft, SurroundRight, Sub, Headphones }

        [SerializeField] private Role role;
        [SerializeField] private Transform cone;
        [SerializeField] private MeshRenderer glow;

        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly Color Marquee = new(1f, 0.71f, 0.28f);
        private MaterialPropertyBlock block;
        private float shown;

        private float low;
        private float level;
        private Vector3 coneRest;

        public Role Channel => role;
        public float Level => level;

        public void Configure(Role channel, Transform woofer, MeshRenderer ring = null)
        {
            role = channel;
            cone = woofer;
            glow = ring;
        }

        private void Awake()
        {
            var source = GetComponent<AudioSource>();
            // A silent looping clip keeps the source running; OnAudioFilterRead replaces its samples.
            source.clip = AudioClip.Create("Speaker carrier", 1024, 1, AudioSettings.outputSampleRate, false);
            source.loop = true;
            source.playOnAwake = true;
            source.spatializePostEffects = true;
            var spatial = role != Role.Headphones;
            source.spatialBlend = spatial ? 1 : 0;
            source.spatialize = spatial && !string.IsNullOrEmpty(AudioSettings.GetSpatializerPluginName());
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = role == Role.Sub ? 3f : 1.2f;
            source.maxDistance = 20f;
            source.dopplerLevel = 0;
            if (cone) coneRest = cone.localPosition;
        }

        private void OnEnable()
        {
            AudioBridge.Configure();
            var source = GetComponent<AudioSource>();
            if (!source.isPlaying) source.Play();
        }

        private void Update()
        {
            // Bass-driven cone motion, a small visual cue that this speaker is live.
            if (cone) cone.localPosition = coneRest + Vector3.forward * (-0.004f * Mathf.Clamp01(level * 6));
            if (!glow) return;
            // Fast attack, slow release, like a VU lamp.
            var target = Mathf.Clamp01(level * 5);
            shown = target > shown ? target : Mathf.Lerp(shown, target, Time.deltaTime * 4);
            block ??= new MaterialPropertyBlock();
            block.SetColor(Emission, Marquee * (0.05f + 2.2f * shown));
            glow.SetPropertyBlock(block);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            var frames = data.Length / channels;
            if (!AudioBridge.Block(AudioSettings.dspTime, frames, out var l, out var r))
            {
                System.Array.Clear(data, 0, data.Length);
                level *= 0.9f;
                return;
            }

            var sum = 0f;
            for (var i = 0; i < frames; i++)
            {
                float a = l[i], b = r[i];
                if (role == Role.Headphones && channels >= 2)
                {
                    data[i * channels] = a;
                    data[i * channels + 1] = b;
                    for (var c = 2; c < channels; c++) data[i * channels + c] = 0;
                    sum += a * a;
                    continue;
                }

                float s = role switch
                {
                    Role.Left => a,
                    Role.Right => b,
                    Role.Centre => 0.5f * (a + b),
                    Role.SurroundLeft => 0.7f * a - 0.2f * b,
                    Role.SurroundRight => 0.7f * b - 0.2f * a,
                    _ => low += 0.02f * (0.5f * (a + b) - low),
                };
                if (role == Role.Sub) s *= 2.2f;
                for (var c = 0; c < channels; c++) data[i * channels + c] = s;
                sum += s * s;
            }
            level = Mathf.Sqrt(sum / Mathf.Max(1, frames));
        }
    }
}

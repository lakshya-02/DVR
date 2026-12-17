using UnityEngine;
using static UnityEngine.Mathf;

namespace DVR
{
    // The preview and the walkable performance share transforms and a single playback clock.
    public sealed partial class Afterglow : MonoBehaviour
    {
        internal const int Layer = 30;
        private Material material;
        private Performer left, right;
        private Camera shot;
        private RenderTexture film;
        private readonly AudioSource[] stems = new AudioSource[3];
        private double start, offset;
        private bool paused;
        public double Seconds => offset + (paused ? 0 : System.Math.Max(0, AudioSettings.dspTime - start));
        public Texture Film => film;
        public float InteriorMix { get; set; }
        public bool Inside { get => !shot.enabled; set => shot.enabled = !value; }

        public void Prepare(Shader shader)
        {
            material = new Material(shader);
            var mesh = new StageMesh();
            BuildVenue(mesh);
            left = BuildPerformer(mesh,-1);
            right = BuildPerformer(mesh,1);
            shot = new GameObject("Performance camera").AddComponent<Camera>();
            shot.transform.SetParent(transform,false);
            shot.stereoTargetEye = StereoTargetEyeMask.None;
            shot.clearFlags = CameraClearFlags.SolidColor;
            shot.backgroundColor = Color.black;
            shot.cullingMask = 1 << Layer;
            shot.fieldOfView = 39;
            shot.depth = -10;
            shot.nearClipPlane = .05f;
            shot.farClipPlane = 22;
            film = new RenderTexture(1280,720,24) { name = "Afterglow live feed", antiAliasing = 2 };
            shot.targetTexture = film;
            for (int i=0; i<stems.Length; i++)
            {
                var source = new GameObject(i==2 ? "House rhythm" : "Solo " + i).AddComponent<AudioSource>();
                stems[i] = source;
                source.transform.SetParent(i==0 ? left.body : i==1 ? right.body : transform,false);
                source.transform.localPosition = i==2 ? new Vector3(0,1,2.9f) : Vector3.up*.3f;
                source.playOnAwake = false;
                source.loop = true;
                source.clip = Score(i);
                source.minDistance = 1.7f;
                source.maxDistance = 14;
                source.dopplerLevel = 0;
                source.volume = 0;
            }
            start = AudioSettings.dspTime + .12;
            foreach (var source in stems) source.PlayScheduled(start);
            Update();
        }

        public void TogglePause()
        {
            if (!paused)
            {
                offset = Seconds;
                foreach (var s in stems) s.Pause();
            }
            else
            {
                start = AudioSettings.dspTime;
                foreach (var s in stems) s.UnPause();
            }
            paused = !paused;
        }

        public void Seek(float seconds)
        {
            offset = System.Math.Max(0, Seconds + seconds);
            start = AudioSettings.dspTime;
            foreach (var s in stems) s.timeSamples = (int)(offset * s.clip.frequency % s.clip.samples);
        }

        private void Update()
        {
            float beat = (float)(Seconds % 16) * 2;
            left.Dance(beat,-1);
            right.Dance(beat,1);
            material.SetFloat("_Beat", Exp(-4 * (beat-Floor(beat))));
            shot.transform.localPosition = new(.46f*Sin(beat*PI/16),1.27f+.12f*Sin(beat*PI/8),-3.63f+.24f*Cos(beat*PI/8));
            shot.transform.LookAt(transform.TransformPoint(new Vector3(0,1.01f,0)),Vector3.up);
            // Unity crossfades the same signal from the stereo programme to positional audio.
            for (int i=0; i<stems.Length; i++)
            {
                var s = stems[i];
                s.volume = AudioBridge.Volume;
                s.panStereo = (i==2 ? 0 : i==0 ? -.48f : .48f) * (1-InteriorMix);
                s.spatialBlend = InteriorMix;
            }
        }

        // Original eight-bar loop. Each performer carries one melodic voice.
        private static AudioClip Score(int voice)
        {
            const int rate = 24000;
            var samples = new float[rate*16];
            int[] chord = { 0, 5, 8, 3 };
            int[] melody = { 0, 7, 12, 15, 10, 7, 3, 7 };
            var noise = new System.Random(14);
            for (int i=0; i<samples.Length; i++)
            {
                int step = i/(rate/4);
                float t = (i%(rate/4))/(float)rate;
                float root = 110 * Pow(2,chord[step/16]/12f);
                float tail = Min(1,(.25f-t)*160);
                if (voice==2)
                {
                    float kick = step%2==0 ? .22f*Sin(2*PI*55*t+7*(1-Exp(-45*t)))*Exp(-18*t) : 0;
                    float bass = .13f*Sin(PI*root*t)*Exp(-8*t);
                    float hat = (float)(noise.NextDouble()-.5)*Exp(-47*t)*(step%4==2 ? .23f : .055f);
                    samples[i] = (kick+bass+hat)*tail;
                }
                else if (step%2 == voice)
                {
                    float phase = 2*PI*root*Pow(2,melody[(step/2+voice*3)%8]/12f)*(voice+2)*t;
                    samples[i] = .13f*(Sin(phase)+.28f*Sin(2*phase))*Min(1,t*190)*Exp(-13*t)*tail;
                }
            }
            var clip = AudioClip.Create("Afterglow " + voice,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        private void OnDestroy()
        {
            foreach (var s in stems) if (s) Destroy(s.clip);
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true)) Destroy(filter.sharedMesh);
            if (shot) shot.targetTexture = null;
            if (film) { film.Release(); Destroy(film); }
            Destroy(material);
        }
    }
}

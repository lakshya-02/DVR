using System.Collections;
using Unity.InferenceEngine;
using UnityEngine;

namespace DVR
{
    // AI 2D-to-3D: estimates per-pixel depth for the picture with Depth Anything V2 Small
    // (Apache-2.0, see MEDIA.md) and hands a smoothed depth texture to the screen.
    // Everything stays on the GPU: normalisation and range scaling are compiled into the model,
    // and inference is spread over several frames so the headset holds its frame rate.
    public sealed class DepthEstimator : MonoBehaviour
    {
        public const int Width = 280, Height = 154;    // multiples of 14, close to 16:9; relief needs little detail
        private const int MinLayers = 1, MaxLayers = 48;

        [SerializeField] private ModelAsset model;
        [SerializeField] private ScreenSurface screen;
        [SerializeField] private Shader blendShader;
        [SerializeField] private Shader prepShader;

        private Worker worker, normaliser;
        private RenderTexture prepared;
        private Material prep;
        private Tensor<float> input;
        private RenderTexture raw;
        private readonly RenderTexture[] smooth = new RenderTexture[2];
        private int current;
        private Material blend;
        private IEnumerator running;
        private bool active;
        private float relief;
        private int preparationStep;
        private Texture source;
        private bool history;
        private bool discard;

        // Inference is time-sliced by an adaptive layer budget so the headset keeps its refresh rate.
        // A fixed 60 layers per frame dropped Quest 3 to ~10 FPS.
        private float layers = 4;
        private float frameTimeSum;
        private int frameCount;

        public bool Active => active;
        public bool OutputValid => history && raw != null && raw.IsCreated();
        public int Estimates { get; private set; }
        /// <summary>Average frame time (s) since the last ResetStats, for the device probe.</summary>
        public float AverageFrameTime => frameCount > 0 ? frameTimeSum / frameCount : 0;
        public void ResetStats() { frameTimeSum = 0; frameCount = 0; }
        public string Backend { get; private set; } = "none";

        public void Configure(ModelAsset asset, ScreenSurface surface, Shader blending, Shader preparing)
        {
            model = asset;
            screen = surface;
            blendShader = blending;
            prepShader = preparing;
        }

        /// <param name="metres">Depth relief at the current screen size. 0 turns AI depth off.</param>
        public void SetActive(bool on, float metres = 0.18f)
        {
            if (active == (on && model != null) && Mathf.Approximately(relief, metres)) return;
            active = on && model != null;
            relief = metres;
            screen.DepthMetres = 0;
            history = false;
            discard = true;
            // Ask for sustained-high clocks only while the network runs.
            OVRManager.suggestedGpuPerfLevel = active ? OVRManager.ProcessorPerformanceLevel.SustainedHigh
                : OVRManager.ProcessorPerformanceLevel.SustainedLow;
            OVRManager.suggestedCpuPerfLevel = active ? OVRManager.ProcessorPerformanceLevel.SustainedHigh
                : OVRManager.ProcessorPerformanceLevel.SustainedLow;
            layers = MinLayers;
        }

        private bool Prepare()
        {
            if (preparationStep == 3) return true;
            if (model == null) return false;
            try
            {
                var backend = SystemInfo.supportsComputeShaders ? BackendType.GPUCompute : BackendType.GPUPixel;
                // Stage CPU setup across frames; button handlers never construct the network.
                if (preparationStep == 0) { worker = new Worker(Network(model), backend); preparationStep++; return false; }
                if (preparationStep == 1) { normaliser = new Worker(Normaliser(), backend); preparationStep++; return false; }
                prepared = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGBHalf) { name = "AI depth input" };
                prep = new Material(prepShader);
                Backend = backend.ToString();
                input = new Tensor<float>(new TensorShape(1, 3, Height, Width));
                // GLES cannot image-store R16F on this Quest. Tensor output needs a load/store format.
                raw = new RenderTexture(Width, Height, 0, RenderTextureFormat.RFloat)
                    { name = "AI depth (raw)", enableRandomWrite = true };
                if (!raw.Create()) throw new System.InvalidOperationException("AI depth output texture is unsupported.");
                for (var i = 0; i < 2; i++)
                {
                    smooth[i] = new RenderTexture(Width, Height, 0, RenderTextureFormat.RHalf)
                        { name = "AI depth", useMipMap = true, autoGenerateMips = true, wrapMode = TextureWrapMode.Clamp };
                    smooth[i].Create();
                }
                blend = new Material(blendShader);
                preparationStep = 3;
                Debug.Log($"[DVR] AI depth ready on {Backend}");
                return true;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning($"[DVR] AI depth unavailable: {error.Message}");
                SetActive(false);
                Release();
                return false;
            }
        }

        /// <summary>The imported network: ImageNet-normalised RGB (1,3,H,W) in, relative inverse depth (1,H,W) out.</summary>
        public static Model Network(ModelAsset asset) => ModelLoader.Load(asset);

        /// <summary>Scales raw depth (1,H,W) to 0..1 with 1 = nearest, as (1,1,H,W). Kept separate from the
        /// network: fusing it with the imported model crashes the Inference Engine 2.6 graph optimiser.</summary>
        public static Model Normaliser()
        {
            var graph = new FunctionalGraph();
            var depth = graph.AddInput(DataType.Float, new TensorShape(1, Height, Width));
            var near = Functional.ReduceMax(depth, new[] { 1, 2 }, true);
            var far = Functional.ReduceMin(depth, new[] { 1, 2 }, true);
            graph.AddOutput(((depth - far) / (near - far + 1e-3f)).Reshape(new[] { 1, 1, Height, Width }));
            return graph.Compile();
        }

        /// <summary>Writes the ImageNet-normalised frame the network expects.</summary>
        public static void Prepare(Texture source, RenderTexture target, Material prep) => Graphics.Blit(source, target, prep);

        private void Update()
        {
            if (!active && running == null) return;
            if (!screen.Visible || screen.CurrentTexture == null)
            {
                history = false;
                discard = true;
                screen.DepthMetres = 0;
                if (running == null) return;
            }
            if (active && !Prepare()) return;
            if (source != screen.CurrentTexture)
            {
                history = false;
                discard = true;
                screen.DepthMetres = 0;
            }
            try { Estimate(); }
            catch (System.Exception error)
            {
                Debug.LogWarning($"[DVR] AI depth stopped ({error.GetType().Name}); flat video remains available.");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                Debug.LogException(error);
#endif
                SetActive(false);
                Release();
            }
        }

        private void Estimate()
        {
            var frame = Time.unscaledDeltaTime;
            frameTimeSum += frame;
            frameCount++;
            var target = 1f / Mathf.Max(60f, OVRPlugin.systemDisplayFrequency);
            // Grow slowly while frames are on time, back off fast when one runs late.
            if (frame > target * 1.15f) layers = Mathf.Max(MinLayers, layers * 0.6f);
            else if (frame < target * 1.05f) layers = Mathf.Min(MaxLayers, layers + 0.5f);
            if (running == null)
            {
                if (!active || !screen.Visible || screen.CurrentTexture == null) return;
                source = screen.CurrentTexture;
                discard = false;
                Prepare(screen.CurrentTexture, prepared, prep);
                TextureConverter.ToTensor(prepared, input);
                running = worker.ScheduleIterable(input);
            }
            for (var i = 0; i < (history ? (int)layers : MinLayers); i++)
            {
                if (running.MoveNext()) continue;
                if (!discard && active && screen.Visible && source == screen.CurrentTexture) Publish();
                running = null;
                break;
            }
        }

        private void Publish()
        {
            if (worker.PeekOutput() is not Tensor<float> depth) return;
            normaliser.Schedule(depth);
            if (normaliser.PeekOutput() is not Tensor<float> output) return;
            TextureConverter.RenderToTexture(output, raw);
            var previous = smooth[current];
            current ^= 1;
            blend.SetTexture("_Previous", history ? previous : raw);
            Graphics.Blit(raw, smooth[current], blend);
            screen.DepthTexture = smooth[current];
            screen.DepthMetres = relief;
            if (!history) layers = MinLayers;
            history = true;
            Estimates++;
        }

        private void OnDestroy() => Release();

        private void Release()
        {
            worker?.Dispose();
            normaliser?.Dispose();
            input?.Dispose();
            if (prepared) { prepared.Release(); Destroy(prepared); }
            if (prep) Destroy(prep);
            if (raw) { raw.Release(); Destroy(raw); }
            foreach (var texture in smooth) if (texture) { texture.Release(); Destroy(texture); }
            if (blend) Destroy(blend);
            worker = normaliser = null;
            running = null;
            input = null;
            prepared = raw = null;
            smooth[0] = smooth[1] = null;
            prep = blend = null;
            preparationStep = 0;
        }
    }
}

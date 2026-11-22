using System.Collections.Generic;
using UnityEngine;

namespace DVR
{
    // The projection surface: a grid that can be flat or wrap around the viewer, shows the video
    // letterboxed, selects each eye's half of a 3D file, and lifts toward the viewer by a depth map.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ScreenSurface : MonoBehaviour
    {
        public enum Curve { Flat, Curved, Wrap }
        public enum Layout { Mono, SideBySide, TopBottom }

        private const int Columns = 96, Rows = 54;
        private static readonly float[] Angles = { 0f, 45f, 110f };   // total arc in degrees

        [SerializeField] private float width = 1.04f, height = 0.585f;
        [SerializeField] private Renderer[] flatFrame;
        [SerializeField] private Transform overlay;

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");
        private static readonly int DepthTex = Shader.PropertyToID("_Depth");
        private static readonly int VisibleId = Shader.PropertyToID("_Visible");
        private static readonly int ContentAspectId = Shader.PropertyToID("_ContentAspect");
        private static readonly int ScreenAspectId = Shader.PropertyToID("_ScreenAspect");
        private static readonly int LayoutId = Shader.PropertyToID("_Layout");
        private static readonly int DepthAmountId = Shader.PropertyToID("_DepthAmount");

        private Material material;
        // Lazy: Television may set properties before this component's Awake runs.
        private Material Mat => material ? material : material = GetComponent<MeshRenderer>().material;
        private Mesh mesh;
        private float angle, targetAngle;
        private float overlayRest;
        private bool visible;
        private readonly List<Vector3> vertices = new(), normals = new();

        public Curve Shape { get; private set; }
        public Layout StereoLayout { get; private set; }
        /// <summary>How far the edges come toward the viewer, in local units.</summary>
        public float Sag { get; private set; }

        public bool Visible
        {
            get => visible;
            set { visible = value; Mat.SetFloat(VisibleId, value ? 1 : 0); }
        }

        public Texture CurrentTexture { get; private set; }
        public Texture Texture { set { CurrentTexture = value; Mat.SetTexture(MainTex, value); } }
        public float ContentAspect { set => Mat.SetFloat(ContentAspectId, Mathf.Max(0.1f, value)); }
        public Texture DepthTexture { set => Mat.SetTexture(DepthTex, value); }
        /// <summary>Depth relief in metres at the current screen scale; 0 switches it off.</summary>
        public float DepthMetres { set => Mat.SetFloat(DepthAmountId, value / Mathf.Max(0.01f, transform.lossyScale.z)); }

        public void Configure(Renderer[] frame, Transform canvas)
        {
            flatFrame = frame;
            overlay = canvas;
        }

        private void Awake()
        {
            Mat.SetFloat(ScreenAspectId, width / height);
            mesh = new Mesh { name = "Projection surface" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (overlay) overlayRest = overlay.localPosition.z;
            Shape = (Curve)Mathf.Clamp(PlayerPrefs.GetInt("dvr.screen.curve", 0), 0, 2);
            angle = targetAngle = Angles[(int)Shape];
            Build();
            Visible = false;
        }

        public Curve CycleCurve()
        {
            Shape = (Curve)(((int)Shape + 1) % Angles.Length);
            targetAngle = Angles[(int)Shape];
            PlayerPrefs.SetInt("dvr.screen.curve", (int)Shape);
            PlayerPrefs.Save();
            return Shape;
        }

        public void SetLayout(Layout layout)
        {
            StereoLayout = layout;
            Mat.SetFloat(LayoutId, (int)layout);
        }

        private void Update()
        {
            if (Mathf.Approximately(angle, targetAngle)) return;
            angle = Mathf.MoveTowards(angle, targetAngle, Time.unscaledDeltaTime * 180f);
            Build();
        }

        // Arc length stays equal to the width, so the picture keeps its area as it curves.
        private void Build()
        {
            vertices.Clear();
            normals.Clear();
            var uv = new List<Vector2>((Columns + 1) * (Rows + 1));
            var theta = angle * Mathf.Deg2Rad;
            var radius = theta > 0.001f ? width / theta : 0f;
            for (var row = 0; row <= Rows; row++)
            {
                var v = (float)row / Rows;
                for (var column = 0; column <= Columns; column++)
                {
                    var u = (float)column / Columns;
                    float x, z;
                    Vector3 normal;
                    if (radius <= 0) { x = (u - 0.5f) * width; z = 0; normal = Vector3.back; }
                    else
                    {
                        var phi = (u - 0.5f) * theta;
                        x = radius * Mathf.Sin(phi);
                        z = -radius * (1 - Mathf.Cos(phi));            // edges come toward the viewer (-Z)
                        normal = new Vector3(-Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                    }
                    vertices.Add(new Vector3(x, (v - 0.5f) * height, z));
                    normals.Add(normal);
                    uv.Add(new Vector2(u, v));
                }
            }

            if (mesh.vertexCount == 0)
            {
                var triangles = new int[Columns * Rows * 6];
                var t = 0;
                for (var row = 0; row < Rows; row++)
                    for (var column = 0; column < Columns; column++)
                    {
                        var a = row * (Columns + 1) + column;
                        var b = a + Columns + 1;
                        triangles[t++] = a; triangles[t++] = b; triangles[t++] = a + 1;
                        triangles[t++] = a + 1; triangles[t++] = b; triangles[t++] = b + 1;
                    }
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
            }
            else
            {
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
            }
            // Generous bounds: depth relief moves vertices in the shader.
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(width * 1.2f, height * 1.2f, width));

            Sag = radius > 0 ? radius * (1 - Mathf.Cos(theta / 2)) : 0;
            var flat = angle < 1f;
            if (flatFrame != null)
                foreach (var part in flatFrame) if (part) part.enabled = flat;
            if (overlay)
            {
                var p = overlay.localPosition;
                overlay.localPosition = new Vector3(p.x, p.y, overlayRest - Sag - (flat ? 0 : 0.004f));
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace DVR
{
    // Each rigid group shares one vertex-coloured mesh. No colliders or per-prop draw calls.
    internal sealed class StageMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> colors = new();
        private readonly List<int> triangles = new();

        public Transform Finish(Transform parent, string name, Material material, Vector3 pivot = default)
        {
            var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            part.layer = Afterglow.Layer;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = pivot;
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.UploadMeshData(true);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            vertices.Clear(); colors.Clear(); triangles.Clear();
            return part.transform;
        }

        public static Color Tint(int rgb, bool glow = false)
        {
            Color c = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(glow ? 255 : 0));
            return c.linear;
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            var i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for (int j = 0; j < 4; j++) colors.Add(color);
            triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
            triangles.Add(i); triangles.Add(i + 2); triangles.Add(i + 3);
        }

        public void Box(Vector3 p, Vector3 size, Color color, float yaw = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var x = q * Vector3.right * size.x * .5f;
            var y = Vector3.up * size.y * .5f;
            var z = q * Vector3.forward * size.z * .5f;
            Face(p-x-y-z,p-x+y-z,p+x+y-z,p+x-y-z,color);
            Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,color);
            Face(p-x+y-z,p-x+y+z,p+x+y+z,p+x+y-z,color);
            Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,color);
            Face(p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,color);
            Face(p+x-y-z,p+x+y-z,p+x+y+z,p+x-y+z,color);
        }

        // Ellipsoid with independently adjustable radii, also used for domes and shoes.
        public void Orb(Vector3 p, Vector3 r, Color color, int sides = 12)
        {
            Vector3 Point(float t, float lat) => p + new Vector3(r.x * Sin(t) * Cos(lat), r.y * Sin(lat), r.z * Cos(t) * Cos(lat));
            for (int i = 0; i < sides; i++)
            for (int j = -3; j < 3; j++)
            {
                float a = i * 2 * PI / sides, b = (i+1) * 2 * PI / sides, u = j * PI / 6, v = (j+1) * PI / 6;
                Face(Point(a,u),Point(b,u),Point(b,v),Point(a,v),color);
            }
        }

        public void Ring(Vector3 p, float radius, float width, Color c, bool upright = false)
        {
            Vector3 Axis(int i) => new Vector3(Sin(i * PI / 48), upright ? Cos(i * PI / 48) : 0, upright ? 0 : Cos(i * PI / 48));
            for (int i = 0; i < 96; i++)
            {
                Vector3 a = Axis(i), b = Axis(i+1);
                Face(p+a*radius,p+a*(radius+width),p+b*(radius+width),p+b*radius,c);
            }
        }
    }
}

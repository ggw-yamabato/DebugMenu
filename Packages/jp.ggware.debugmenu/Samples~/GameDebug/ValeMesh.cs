using System.Collections.Generic;
using UnityEngine;

namespace ggw.DebugMenu.Samples
{
    // One mesh per moving part or scenery layer. No imported models or physics components.
    internal sealed class ValeMesh
    {
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Color32> _colors = new();
        private readonly List<int> _indices = new();

        internal Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_indices, 0);
            return mesh;
        }

        private void Vertex(Vector3 p, Vector3 n, int rgb, byte alpha)
        {
            _vertices.Add(p);
            _normals.Add(n);
            _colors.Add(new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, alpha));
        }

        internal void Tri(Vector3 a, Vector3 b, Vector3 c, int rgb, byte alpha = 255)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = _vertices.Count;
            Vertex(a, n, rgb, alpha);
            Vertex(b, n, rgb, alpha);
            Vertex(c, n, rgb, alpha);
            _indices.Add(i);
            _indices.Add(i + 1);
            _indices.Add(i + 2);
        }

        internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb, byte alpha = 255)
        {
            Tri(a, b, c, rgb, alpha);
            Tri(a, c, d, rgb, alpha);
        }

        internal void Box(Vector3 center, Vector3 size, int rgb, float tilt = 0, byte alpha = 255)
        {
            var rotation = Quaternion.AngleAxis(tilt, Vector3.forward);
            var x = rotation * Vector3.right * (size.x / 2);
            var y = rotation * Vector3.up * (size.y / 2);
            var z = Vector3.forward * (size.z / 2);
            Face(x, y, z);
            Face(y, z, x);
            Face(z, x, y);

            void Face(Vector3 axis, Vector3 u, Vector3 v)
            {
                var p = center + axis;
                Quad(p-u-v, p+u-v, p+u+v, p-u+v, rgb, alpha);
                p = center - axis;
                Quad(p-u-v, p-u+v, p+u+v, p+u-v, rgb, alpha);
            }
        }

        // Flat-shaded tapered ring, with the base at p.
        internal void Ring(Vector3 p, float bottom, float top, float height, int rgb,
            int sides = 8, float depth = 1, byte alpha = 255)
        {
            var q = p + Vector3.up * height;
            Vector3 Point(int i)
            {
                float a = i * Mathf.PI * 2 / sides;
                return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * depth);
            }
            for (int i = 0; i < sides; i++)
            {
                var a = Point(i);
                var b = Point(i + 1);
                Tri(p + a*bottom, q + a*top, p + b*bottom, rgb, alpha);
                if (top <= 0) continue;
                Tri(q + a*top, q + b*top, p + b*bottom, rgb, alpha);
                Tri(q, q + b*top, q + a*top, rgb, alpha);
            }
        }

        internal void Stone(Vector3 p, float r, int rgb, float depth = .85f)
        {
            Ring(p, r, r * .78f, r * .72f, rgb, 6, depth);
            Ring(p + Vector3.up * (r * .72f), r * .78f, r * .33f, r * .42f, rgb, 6, depth);
        }
    }
}

using System.Collections.Generic;
using EternalSky.Utilities;
using UnityEngine;

namespace EternalSky.EditorTools
{
    /// <summary>Assembles flat-shaded placeholder models from convex primitives coloured by palette slot.</summary>
    internal sealed class LowPolyMeshBuilder
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public LowPolyMeshBuilder Box(Vector3 center, Vector3 size, int slot, Vector3 eulerAngles = default)
        {
            Quaternion rotation = Quaternion.Euler(eulerAngles);
            Vector3 half = size * 0.5f;
            var corners = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var sign = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                corners[i] = center + rotation * Vector3.Scale(half, sign);
            }

            int[] quads = { 0, 1, 3, 2, 4, 5, 7, 6, 0, 1, 5, 4, 2, 3, 7, 6, 0, 2, 6, 4, 1, 3, 7, 5 };
            for (int q = 0; q < quads.Length; q += 4)
            {
                Quad(center, corners[quads[q]], corners[quads[q + 1]], corners[quads[q + 2]], corners[quads[q + 3]], slot);
            }

            return this;
        }

        /// <summary>Tapered cylinder between two points. A top radius of zero makes a cone.</summary>
        public LowPolyMeshBuilder Taper(Vector3 bottom, Vector3 top, float bottomRadius, float topRadius, int sides, int slot)
        {
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, top - bottom);
            Vector3 center = (bottom + top) * 0.5f;

            for (int i = 0; i < sides; i++)
            {
                Vector3 a = rotation * RingDirection(i, sides);
                Vector3 b = rotation * RingDirection(i + 1, sides);
                Vector3 bottomA = bottom + a * bottomRadius;
                Vector3 bottomB = bottom + b * bottomRadius;
                Vector3 topA = top + a * topRadius;
                Vector3 topB = top + b * topRadius;

                Triangle(center, bottomA, bottomB, topB, slot);
                if (topRadius > 0f)
                {
                    Triangle(center, bottomA, topB, topA, slot);
                    Triangle(center, top, topA, topB, slot);
                }

                Triangle(center, bottom, bottomA, bottomB, slot);
            }

            return this;
        }

        /// <summary>Irregular rounded lump, for heads, boulders and shrubs.</summary>
        public LowPolyMeshBuilder Blob(Vector3 center, Vector3 radii, int slot, float irregularity = 0f, int seed = 0)
        {
            const float t = 1.618034f;
            Vector3[] points =
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            int[] faces =
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };

            var random = new System.Random(seed);
            for (int i = 0; i < points.Length; i++)
            {
                float scale = 1f + ((float)random.NextDouble() * 2f - 1f) * irregularity;
                points[i] = center + Vector3.Scale(points[i].normalized * scale, radii);
            }

            for (int f = 0; f < faces.Length; f += 3)
            {
                Triangle(center, points[faces[f]], points[faces[f + 1]], points[faces[f + 2]], slot);
            }

            return this;
        }

        public Mesh Build(string meshName)
        {
            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 RingDirection(int index, int sides)
        {
            float angle = Mathf.PI * 2f * (index % sides) / sides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private void Quad(Vector3 interior, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int slot)
        {
            Triangle(interior, a, b, c, slot);
            Triangle(interior, a, c, d, slot);
        }

        /// <summary>Adds a triangle facing away from the primitive's interior, whatever the input order.</summary>
        private void Triangle(Vector3 interior, Vector3 a, Vector3 b, Vector3 c, int slot)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            if (Vector3.Dot(normal, (a + b + c) / 3f - interior) < 0f)
            {
                (b, c) = (c, b);
                normal = -normal;
            }

            Vector2 uv = PaletteTexture.GetSlotUv(slot);
            foreach (Vector3 vertex in new[] { a, b, c })
            {
                triangles.Add(vertices.Count);
                vertices.Add(vertex);
                normals.Add(normal);
                uvs.Add(uv);
            }
        }
    }
}

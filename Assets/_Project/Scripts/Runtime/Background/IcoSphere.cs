using System.Collections.Generic;
using UnityEngine;

namespace Radial.Background
{
    // Unit-radius flat-shaded icosphere: 0 subdivisions = icosahedron (crystal), 1 = 80-face low-poly puff.
    public static class IcoSphere
    {
        private static readonly int[] Faces =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
        };

        public static Mesh Create(int subdivisions, string name)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] corners =
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };

            var triangles = new List<Vector3>(Faces.Length);
            foreach (int index in Faces)
                triangles.Add(corners[index].normalized);

            for (int s = 0; s < subdivisions; s++)
            {
                var next = new List<Vector3>(triangles.Count * 4);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    Vector3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                    next.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
                }

                triangles = next;
            }

            var vertices = new Vector3[triangles.Count];
            var normals = new Vector3[triangles.Count];
            var indices = new int[triangles.Count];
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, a + b + c) < 0f)
                {
                    (b, c) = (c, b); // Unity front faces are those whose cross(b-a, c-a) points outward
                    normal = -normal;
                }

                vertices[i] = a;
                vertices[i + 1] = b;
                vertices[i + 2] = c;
                normals[i] = normals[i + 1] = normals[i + 2] = normal;
                indices[i] = i;
                indices[i + 1] = i + 1;
                indices[i + 2] = i + 2;
            }

            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

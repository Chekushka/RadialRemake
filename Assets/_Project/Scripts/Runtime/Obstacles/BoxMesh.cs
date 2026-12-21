using UnityEngine;

namespace Radial.Obstacles
{
    // Centered box with flat-shaded faces (24 vertices) so every side reads under lighting.
    public static class BoxMesh
    {
        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back,
        };

        public static Mesh Create(Vector3 size, string name = "Box")
        {
            var vertices = new Vector3[24];
            var normals = new Vector3[24];
            var triangles = new int[36];
            Vector3 half = size * 0.5f;

            for (int face = 0; face < 6; face++)
            {
                Vector3 n = FaceNormals[face];
                Vector3 u = new(n.y, n.z, n.x);
                Vector3 v = Vector3.Cross(n, u);
                for (int corner = 0; corner < 4; corner++)
                {
                    float su = corner is 0 or 3 ? -1f : 1f;
                    float sv = corner < 2 ? -1f : 1f;
                    int index = face * 4 + corner;
                    vertices[index] = Vector3.Scale(n + u * su + v * sv, half);
                    normals[index] = n;
                }

                int baseVertex = face * 4;
                int t = face * 6;
                triangles[t] = baseVertex;
                triangles[t + 1] = baseVertex + 1;
                triangles[t + 2] = baseVertex + 2;
                triangles[t + 3] = baseVertex;
                triangles[t + 4] = baseVertex + 2;
                triangles[t + 5] = baseVertex + 3;
            }

            var mesh = new Mesh { name = name, vertices = vertices, normals = normals, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

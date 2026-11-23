// Small procedural meshes for the interface: quads, rings and an arrow.
// All lie in the local XY plane and face -Z (the side a camera looking along +Z sees),
// which matches TextMeshPro text and Quaternion.LookRotation(away_from_camera).
using System.Collections.Generic;
using UnityEngine;

namespace SunPath
{
    public static class MeshShapes
    {
        public static Mesh quad(Vector2 size, string name = "Quad")
        {
            float half_width = size.x * 0.5f, half_height = size.y * 0.5f;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-half_width, -half_height, 0f), new Vector3(-half_width, half_height, 0f),
                new Vector3(half_width, half_height, 0f), new Vector3(half_width, -half_height, 0f),
            });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh ring(float inner_radius, float outer_radius, int segments, string name = "Ring")
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int index = 0; index <= segments; index++)
            {
                float angle = 2f * Mathf.PI * index / segments;
                var direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                vertices.Add(direction * inner_radius);
                vertices.Add(direction * outer_radius);
            }
            for (int index = 0; index < segments; index++)
            {
                int first = index * 2;
                triangles.AddRange(new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 });
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // An arrow pointing along +X, length 1, centred on the origin.
        public static Mesh arrow(string name = "Arrow")
        {
            var vertices = new List<Vector3>
            {
                new Vector3(-0.5f, -0.12f, 0f), new Vector3(-0.5f, 0.12f, 0f), new Vector3(0.1f, 0.12f, 0f), new Vector3(0.1f, -0.12f, 0f),
                new Vector3(0.1f, -0.32f, 0f), new Vector3(0.1f, 0.32f, 0f), new Vector3(0.5f, 0f, 0f),
            };
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

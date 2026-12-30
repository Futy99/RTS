using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RTS.Client
{
    /// <summary>Draws the blocked cells from the same map data the simulation uses.</summary>
    public sealed class MapView : MonoBehaviour
    {
        [SerializeField] Material _blockedMaterial;

        public void Build(MapDefinition map)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                if (!map.IsBlocked(x, y)) continue;
                var west = x - map.Width * 0.5f;
                var south = y - map.Height * 0.5f;
                var first = vertices.Count;
                vertices.Add(new Vector3(west, 0.05f, south));
                vertices.Add(new Vector3(west, 0.05f, south + 1));
                vertices.Add(new Vector3(west + 1, 0.05f, south + 1));
                vertices.Add(new Vector3(west + 1, 0.05f, south));
                triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }

            var mesh = new Mesh { name = "Blocked cells", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            var view = new GameObject("Blocked cells");
            view.transform.SetParent(transform, false);
            view.AddComponent<MeshFilter>().sharedMesh = mesh;
            view.AddComponent<MeshRenderer>().sharedMaterial = _blockedMaterial;
        }
    }
}

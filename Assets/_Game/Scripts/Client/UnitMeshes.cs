using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>A placeholder shape per unit type, built from primitives. Origin on the ground, +Z forward.</summary>
    public static class UnitMeshes
    {
        public static Mesh[] Build(Mesh capsule)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var body = Part(capsule, new Vector3(0f, 0.7f, 0f), new Vector3(0.6f, 0.7f, 0.6f));
            var nose = Part(cube, new Vector3(0f, 0.95f, 0.3f), new Vector3(0.2f, 0.2f, 0.25f));

            var meshes = new Mesh[5];
            meshes[(int)UnitType.Spearmen] = Combine("Spearman", body, nose,
                Part(cube, new Vector3(0.3f, 1.2f, 0.45f), new Vector3(0.08f, 0.08f, 2f), -20f));
            meshes[(int)UnitType.Swordsmen] = Combine("Swordsman", body, nose,
                Part(cube, new Vector3(0f, 0.75f, 0.4f), new Vector3(0.65f, 0.8f, 0.1f)));
            meshes[(int)UnitType.Archers] = Combine("Archer",
                Part(capsule, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.6f, 0.5f)),
                Part(cube, new Vector3(0f, 0.8f, 0.35f), new Vector3(0.07f, 1.3f, 0.07f)),
                Part(cube, new Vector3(0f, 0.8f, 0.25f), new Vector3(0.07f, 0.07f, 0.25f)));
            meshes[(int)UnitType.Cavalry] = Combine("Horseman",
                Part(cube, new Vector3(0f, 0.65f, 0f), new Vector3(0.55f, 0.55f, 1.4f)),
                Part(cube, new Vector3(0f, 1f, 0.8f), new Vector3(0.3f, 0.6f, 0.35f)),
                Part(cube, new Vector3(0f, 0.25f, -0.5f), new Vector3(0.4f, 0.5f, 0.15f)),
                Part(cube, new Vector3(0f, 0.25f, 0.5f), new Vector3(0.4f, 0.5f, 0.15f)),
                Part(capsule, new Vector3(0f, 1.45f, -0.1f), new Vector3(0.45f, 0.5f, 0.45f)));
            // A man beside a handcart.
            meshes[(int)UnitType.Builders] = Combine("Builder", body, nose,
                Part(cube, new Vector3(0.65f, 0.55f, 0.1f), new Vector3(0.5f, 0.35f, 0.8f)),
                Part(cube, new Vector3(0.65f, 0.22f, 0.1f), new Vector3(0.7f, 0.4f, 0.12f)));
            return meshes;
        }

        static CombineInstance Part(Mesh mesh, Vector3 position, Vector3 scale, float pitch = 0f) =>
            new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, Quaternion.Euler(pitch, 0f, 0f), scale) };

        static Mesh Combine(string name, params CombineInstance[] parts)
        {
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(parts);
            return mesh;
        }
    }
}

using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Draws every soldier with instancing, interpolating between the last two ticks.</summary>
    public sealed class SoldierRenderer : MonoBehaviour
    {
        const int BatchSize = 1023;
        static readonly Vector3 Scale = new Vector3(0.6f, 0.7f, 0.6f);

        [SerializeField] Mesh _mesh;
        [SerializeField] Material[] _playerMaterials;
        [SerializeField] Material _selectedMaterial;

        readonly Matrix4x4[] _batch = new Matrix4x4[BatchSize];
        Mesh _soldierMesh;
        Vector3[] _previous = new Vector3[256];
        int _previousCount;

        // A block in front of the capsule shows which way the soldier faces.
        void Awake()
        {
            var nose = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            _soldierMesh = new Mesh { name = "Soldier" };
            _soldierMesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = _mesh, transform = Matrix4x4.identity },
                new CombineInstance
                {
                    mesh = nose,
                    transform = Matrix4x4.TRS(new Vector3(0f, 0.3f, 0.55f), Quaternion.identity,
                        new Vector3(0.3f, 0.3f, 0.5f)),
                },
            });
        }

        /// <summary>Call before each simulation step.</summary>
        public void Capture(IWorldView world)
        {
            if (world.SoldierCount > _previous.Length)
                _previous = new Vector3[world.SoldierCount * 2];
            for (var i = 0; i < world.SoldierCount; i++)
                _previous[i] = ToWorld(world, i);
            _previousCount = world.SoldierCount;
        }

        public void Draw(IWorldView world, Selection selection, float alpha)
        {
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                var rotation = Quaternion.LookRotation(new Vector3(squad.Facing.X, 0f, squad.Facing.Y));
                var material = selection.Contains(squad.Id)
                    ? _selectedMaterial
                    : _playerMaterials[squad.Owner.Value % _playerMaterials.Length];
                var parameters = new RenderParams(material)
                {
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true,
                };

                var count = 0;
                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    var current = ToWorld(world, i);
                    var position = i < _previousCount ? Vector3.Lerp(_previous[i], current, alpha) : current;
                    _batch[count++] = Matrix4x4.TRS(position, rotation, Scale);
                    if (count < BatchSize) continue;
                    Graphics.RenderMeshInstanced(parameters, _soldierMesh, 0, _batch, count);
                    count = 0;
                }
                if (count > 0)
                    Graphics.RenderMeshInstanced(parameters, _soldierMesh, 0, _batch, count);
            }
        }

        static Vector3 ToWorld(IWorldView world, int index)
        {
            var position = world.SoldierPosition(index);
            return new Vector3(position.X, Scale.y, position.Y);
        }
    }
}

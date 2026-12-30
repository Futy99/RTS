using RTS.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace RTS.Client
{
    /// <summary>
    /// Draws every soldier with instancing, interpolating between the last two ticks. A strike shows as a short
    /// lunge, and the dead stay lying where they fell.
    /// </summary>
    public sealed class SoldierRenderer : MonoBehaviour
    {
        const int BatchSize = 1023;
        const int MaxCorpses = 1023; // per team; the oldest make way
        const float LungeSeconds = 0.25f;
        const float LungeMetres = 0.35f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Mesh _mesh;
        [SerializeField] Material[] _playerMaterials;
        [SerializeField] Material _selectedMaterial;

        readonly Matrix4x4[] _batch = new Matrix4x4[BatchSize];
        Matrix4x4[][] _corpses;
        int[] _corpseCounts;
        MaterialPropertyBlock[] _corpseColors;
        Mesh[] _unitMeshes;
        Vector3[] _previous = new Vector3[256];
        float[] _struck = new float[256];
        Vector3[] _strikeDirection = new Vector3[256];
        int _previousCount;
        float _time;

        void Awake()
        {
            _unitMeshes = UnitMeshes.Build(_mesh);
            _corpses = new Matrix4x4[_playerMaterials.Length][];
            _corpseCounts = new int[_playerMaterials.Length];
            _corpseColors = new MaterialPropertyBlock[_playerMaterials.Length];
            for (var i = 0; i < _playerMaterials.Length; i++)
            {
                _corpses[i] = new Matrix4x4[MaxCorpses];
                _corpseColors[i] = new MaterialPropertyBlock();
                var color = _playerMaterials[i].GetColor(BaseColor) * 0.4f;
                color.a = 1f;
                _corpseColors[i].SetColor(BaseColor, color);
            }
        }

        /// <summary>Call before each simulation step.</summary>
        public void Capture(IWorldView world)
        {
            Reserve(world.SoldierCount);
            for (var i = 0; i < world.SoldierCount; i++)
                _previous[i] = ToWorld(world.SoldierPosition(i));
            _previousCount = world.SoldierCount;
        }

        /// <summary>Call after each simulation step.</summary>
        public void Observe(IWorldView world)
        {
            Reserve(world.SoldierCount);
            var events = world.Events;
            for (var e = 0; e < events.Count; e++)
            {
                var happened = events[e];
                if (happened.Type == SimEventType.Strike)
                {
                    _struck[happened.Soldier] = _time;
                    _strikeDirection[happened.Soldier] = (ToWorld(happened.To) - ToWorld(happened.From)).normalized;
                }
                else if (happened.Type == SimEventType.Died)
                {
                    var squad = world.Squad(world.SquadOfSoldier(happened.Soldier));
                    var team = squad.Owner.Value % _playerMaterials.Length;
                    var turn = Quaternion.Euler(0f, happened.Soldier * 137f % 360f, 90f);
                    _corpses[team][_corpseCounts[team]++ % MaxCorpses] = Matrix4x4.TRS(
                        ToWorld(happened.From) + Vector3.up * 0.2f, turn, Vector3.one * 0.8f);
                }
            }
        }

        public void Draw(IWorldView world, Selection selection, float alpha, float seconds)
        {
            // A match can start with more soldiers than the arrays hold, before the first Observe.
            Reserve(world.SoldierCount);
            _time += seconds;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (squad.Alive == 0) continue;
                var facing = new Vector3(squad.Facing.X, 0f, squad.Facing.Y);
                var rotation = Quaternion.LookRotation(facing);
                var material = selection.Contains(squad.Id)
                    ? _selectedMaterial
                    : _playerMaterials[squad.Owner.Value % _playerMaterials.Length];
                var parameters = new RenderParams(material)
                {
                    shadowCastingMode = ShadowCastingMode.On,
                    receiveShadows = true,
                };
                var mesh = _unitMeshes[(int)squad.Type];

                var count = 0;
                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    if (!world.Alive(i)) continue;
                    var current = ToWorld(world.SoldierPosition(i));
                    var position = i < _previousCount ? Vector3.Lerp(_previous[i], current, alpha) : current;
                    var turned = rotation;
                    var since = _time - _struck[i];
                    if (_struck[i] > 0f && since < LungeSeconds)
                    {
                        turned = Quaternion.LookRotation(_strikeDirection[i]);
                        position += _strikeDirection[i] * (Mathf.Sin(since / LungeSeconds * Mathf.PI) * LungeMetres);
                    }
                    _batch[count++] = Matrix4x4.TRS(position, turned, Vector3.one);
                    if (count < BatchSize) continue;
                    Graphics.RenderMeshInstanced(parameters, mesh, 0, _batch, count);
                    count = 0;
                }
                if (count > 0)
                    Graphics.RenderMeshInstanced(parameters, mesh, 0, _batch, count);
            }

            for (var team = 0; team < _corpses.Length; team++)
            {
                var count = Mathf.Min(_corpseCounts[team], MaxCorpses);
                if (count == 0) continue;
                var parameters = new RenderParams(_playerMaterials[team])
                {
                    matProps = _corpseColors[team],
                    receiveShadows = true,
                };
                Graphics.RenderMeshInstanced(parameters, _mesh, 0, _corpses[team], count);
            }
        }

        void Reserve(int soldiers)
        {
            if (soldiers <= _previous.Length) return;
            var size = soldiers * 2;
            System.Array.Resize(ref _previous, size);
            System.Array.Resize(ref _struck, size);
            System.Array.Resize(ref _strikeDirection, size);
        }

        static Vector3 ToWorld(System.Numerics.Vector2 position) => new Vector3(position.X, 0f, position.Y);
    }
}

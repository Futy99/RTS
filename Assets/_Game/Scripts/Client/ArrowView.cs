using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Flies an arrow along an arc for every shot. Cosmetic: the simulation decides the hits.</summary>
    public sealed class ArrowView : MonoBehaviour
    {
        const int BatchSize = 1023;

        struct Arrow
        {
            public Vector3 From, To;
            public float Start, Seconds;
        }

        [SerializeField] Material _material;

        readonly List<Arrow> _arrows = new List<Arrow>();
        readonly Matrix4x4[] _batch = new Matrix4x4[BatchSize];
        Mesh _mesh;
        float _time;

        void Awake() => _mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        /// <summary>Call after each simulation step.</summary>
        public void Observe(IWorldView world)
        {
            var events = world.Events;
            for (var e = 0; e < events.Count; e++)
            {
                var shot = events[e];
                if (shot.Type != SimEventType.Arrow) continue;
                _arrows.Add(new Arrow
                {
                    From = new Vector3(shot.From.X, 1.2f, shot.From.Y),
                    To = new Vector3(shot.To.X, 0.6f, shot.To.Y),
                    Start = _time,
                    Seconds = Mathf.Max(shot.Seconds, 0.05f),
                });
            }
        }

        public void Draw(float seconds)
        {
            _time += seconds;
            var count = 0;
            for (var i = _arrows.Count - 1; i >= 0; i--)
            {
                var arrow = _arrows[i];
                var t = (_time - arrow.Start) / arrow.Seconds;
                if (t >= 1f)
                {
                    _arrows[i] = _arrows[_arrows.Count - 1];
                    _arrows.RemoveAt(_arrows.Count - 1);
                    continue;
                }
                var height = (arrow.To - arrow.From).magnitude * 0.2f;
                var position = Vector3.Lerp(arrow.From, arrow.To, t) + Vector3.up * (4f * height * t * (1f - t));
                var direction = arrow.To - arrow.From + Vector3.up * (4f * height * (1f - 2f * t));
                if (count < BatchSize)
                    _batch[count++] = Matrix4x4.TRS(position, Quaternion.LookRotation(direction),
                        new Vector3(0.06f, 0.06f, 0.8f));
            }
            if (count > 0) Graphics.RenderMeshInstanced(new RenderParams(_material), _mesh, 0, _batch, count);
        }
    }
}

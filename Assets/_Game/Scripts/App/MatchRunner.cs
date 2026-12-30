using System.Diagnostics;
using RTS.Client;
using RTS.Content;
using RTS.Sim;
using UnityEngine;

namespace RTS.App
{
    /// <summary>Composition root: owns the simulation, runs the fixed tick and connects the client.</summary>
    public sealed class MatchRunner : MonoBehaviour
    {
        const int MaxTicksPerFrame = 5;
        const int SquadsPerPlayer = 5;
        const int SoldiersPerSquad = 20;

        [SerializeField] SoldierRenderer _renderer;
        [SerializeField] MapView _mapView;
        [SerializeField] SelectionBox _selectionBox;
        [SerializeField] MapAsset _map;
        [SerializeField] Camera _camera;
        [SerializeField] uint _seed = 1;

        readonly PlayerId _localPlayer = new PlayerId(0);
        readonly Stopwatch _stopwatch = new Stopwatch();
        SquadOrders _orders;
        float _accumulator;

        public Simulation Simulation { get; private set; }

        /// <summary>Raised after each tick with its duration in milliseconds.</summary>
        public event System.Action<float> Ticked;

        void Awake()
        {
            var map = _map.ToDefinition();
            Simulation = new Simulation(_seed, map);
            _mapView.Build(map);
            _orders = new SquadOrders();
            for (var i = 0; i < SquadsPerPlayer; i++)
            {
                var x = (i - (SquadsPerPlayer - 1) * 0.5f) * 10f;
                Spawn(new PlayerId(0), x, -18f, 1f);
                Spawn(new PlayerId(1), x, 18f, -1f);
            }
            Simulation.Step();
        }

        void Update()
        {
            _orders.Poll(_camera, Simulation, _localPlayer, Simulation.Enqueue);
            _selectionBox.Rect = _orders.DragRect;

            _accumulator += Time.deltaTime;
            for (var i = 0; i < MaxTicksPerFrame && _accumulator >= Simulation.TickSeconds; i++)
            {
                _renderer.Capture(Simulation);
                _stopwatch.Restart();
                Simulation.Step();
                Ticked?.Invoke((float)_stopwatch.Elapsed.TotalMilliseconds);
                _accumulator -= Simulation.TickSeconds;
            }
            // After a long hitch, drop the backlog instead of spiralling.
            _accumulator = Mathf.Min(_accumulator, Simulation.TickSeconds);

            _renderer.Draw(Simulation, _orders.Selection, _accumulator / Simulation.TickSeconds);
        }

        void Spawn(PlayerId player, float x, float z, float facing) =>
            Simulation.Enqueue(new SpawnSquadCommand(player, new System.Numerics.Vector2(x, z),
                new System.Numerics.Vector2(0f, facing), SoldiersPerSquad));
    }
}

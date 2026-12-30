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
        [SerializeField] OrderPreviewView _orderPreview;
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
            _orders = new SquadOrders(new OrderPlanner(new NavGrid(map)));
            SpawnArmies();
            Simulation.Step();
        }

        // "-army N" starts with about N soldiers, for performance runs.
        void SpawnArmies()
        {
            var arguments = System.Environment.GetCommandLineArgs();
            var flag = System.Array.IndexOf(arguments, "-army");
            var large = flag >= 0 && flag + 1 < arguments.Length && int.TryParse(arguments[flag + 1], out var total);
            var size = SoldiersPerSquad;
            var squads = SquadsPerPlayer;
            if (large)
            {
                size = 40;
                squads = Mathf.Clamp(int.Parse(arguments[flag + 1]) / (2 * size), 1, 60);
            }

            var columns = large ? 10 : SquadsPerPlayer;
            for (var i = 0; i < squads; i++)
            {
                var x = (i % columns - (columns - 1) * 0.5f) * 11f;
                var z = 18f + i / columns * 8f;
                Spawn(new PlayerId(0), x, -z, 1f, size);
                Spawn(new PlayerId(1), x, z, -1f, size);
            }
        }

        void Update()
        {
            _orders.Poll(_camera, Simulation, _localPlayer, Simulation.Enqueue);
            _selectionBox.Rect = _orders.DragRect;
            _orderPreview.Draw(_orders.Ghosts, _orders.Arrows, _orders.PreviewAlpha);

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

        void Spawn(PlayerId player, float x, float z, float facing, int size) =>
            Simulation.Enqueue(new SpawnSquadCommand(player, new System.Numerics.Vector2(x, z),
                new System.Numerics.Vector2(0f, facing), size));
    }
}

using System.Collections.Generic;
using System.Diagnostics;
using RTS.AI;
using RTS.Client;
using RTS.Content;
using RTS.Sim;
using UnityEngine;

namespace RTS.App
{
    /// <summary>Composition root: owns the simulation, runs the fixed tick and connects the client.</summary>
    public sealed class MatchRunner : MonoBehaviour
    {
        const int MaxTicksPerFrame = 10;

        [SerializeField] SoldierRenderer _renderer;
        [SerializeField] ArrowView _arrows;
        [SerializeField] BattleHud _hud;
        [SerializeField] MapView _mapView;
        [SerializeField] SelectionBox _selectionBox;
        [SerializeField] OrderPreviewView _orderPreview;
        [SerializeField] BuildingView _buildingView;
        [SerializeField] CommandPanel _commandPanel;
        [SerializeField] MapAsset _map;
        [SerializeField] RulesAsset _rules;
        [SerializeField] Camera _camera;
        [SerializeField] uint _seed = 1;

        readonly PlayerId _localPlayer = new PlayerId(0);
        readonly Stopwatch _stopwatch = new Stopwatch();
        SquadOrders _orders;
        NavGrid _planningGrid;
        readonly List<bool> _planned = new List<bool>(); // per building: occupies the planning grid
        SkirmishOpponent _opponent;
        System.Action<Command> _issue;
        float _accumulator;

        public Simulation Simulation { get; private set; }
        public PlayerId LocalPlayer => _localPlayer;
        public CombatRules Rules => _rules.Rules;

        /// <summary>Game seconds per real second.</summary>
        public float Speed { get; set; } = 1f;
        public bool Paused { get; set; }
        public bool OpponentActive { get; set; } = true;

        /// <summary>Raised after each tick with its duration in milliseconds.</summary>
        public event System.Action<float> Ticked;

        void Awake()
        {
            var map = _map.ToDefinition();
            Simulation = new Simulation(_seed, map, _rules.Rules);
            _issue = Simulation.Enqueue;
            _mapView.Build(map);
            _planningGrid = new NavGrid(map);
            _orders = new SquadOrders(new OrderPlanner(_planningGrid));
            _opponent = new SkirmishOpponent(new PlayerId(1), _rules.Rules);
            _hud.Show(Simulation, _orders.Selection, _camera, _localPlayer);
            _commandPanel.Show(Simulation, _rules.Rules, _camera, _localPlayer);
            SetUpMatch();
            Simulation.Step();
        }

        // The skirmish opening. "-army N" adds about N soldiers, for performance runs.
        void SetUpMatch()
        {
            foreach (var command in MatchSetup.Opening(_rules.Rules))
                Simulation.Enqueue(command);

            var arguments = System.Environment.GetCommandLineArgs();
            var flag = System.Array.IndexOf(arguments, "-army");
            if (flag < 0 || flag + 1 >= arguments.Length || !int.TryParse(arguments[flag + 1], out var total))
                return;
            var squads = Mathf.Clamp(total / 80, 1, 60);
            for (var i = 0; i < squads; i++)
            {
                var x = (i % 10 - 4.5f) * 11f;
                var z = 18f + i / 10 * 8f;
                Spawn((UnitType)(i % 4), x, z, 40);
            }
        }

        // One squad for each side, facing each other across the middle.
        void Spawn(UnitType type, float x, float depth, int count)
        {
            Simulation.Enqueue(new SpawnSquadCommand(new PlayerId(0), new System.Numerics.Vector2(x, -depth),
                new System.Numerics.Vector2(0f, 1f), count, type));
            Simulation.Enqueue(new SpawnSquadCommand(new PlayerId(1), new System.Numerics.Vector2(x, depth),
                new System.Numerics.Vector2(0f, -1f), count, type));
        }

        // The order preview plans on its own grid, so it has to learn where the buildings are.
        void SyncPlanningGrid()
        {
            for (var i = 0; i < Simulation.BuildingCount; i++)
            {
                var building = Simulation.Building(i);
                if (i == _planned.Count) _planned.Add(false);
                var stands = building.Health > 0f;
                if (_planned[i] == stands) continue;
                _planned[i] = stands;
                var x = Mathf.RoundToInt(building.Position.X + (_planningGrid.Width - building.Size) * 0.5f);
                var y = Mathf.RoundToInt(building.Position.Y + (_planningGrid.Height - building.Size) * 0.5f);
                _planningGrid.SetOccupied(x, y, building.Size, stands);
            }
        }

        void Update()
        {
            SyncPlanningGrid();
            var mouseTaken = _commandPanel.Poll(_issue);
            _orders.Poll(_camera, Simulation, _localPlayer, _issue, mouseTaken);
            _selectionBox.Rect = _orders.DragRect;
            _orderPreview.Draw(_orders.Ghosts, _orders.Arrows, _orders.PreviewAlpha);

            var seconds = Paused ? 0f : Time.deltaTime * Speed;
            _accumulator += seconds;
            for (var i = 0; i < MaxTicksPerFrame && _accumulator >= Simulation.TickSeconds; i++)
            {
                _renderer.Capture(Simulation);
                if (OpponentActive) _opponent.Think(Simulation, _issue);
                _stopwatch.Restart();
                Simulation.Step();
                Ticked?.Invoke((float)_stopwatch.Elapsed.TotalMilliseconds);
                _renderer.Observe(Simulation);
                _arrows.Observe(Simulation);
                _accumulator -= Simulation.TickSeconds;
            }
            // After a long hitch, drop the backlog instead of spiralling.
            _accumulator = Mathf.Min(_accumulator, Simulation.TickSeconds);

            _renderer.Draw(Simulation, _orders.Selection, _accumulator / Simulation.TickSeconds, seconds);
            _arrows.Draw(seconds);
            _buildingView.Draw(Simulation, _accumulator / Simulation.TickSeconds);
        }
    }
}

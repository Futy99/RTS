using RTS.Client;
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
        [SerializeField] Camera _camera;
        [SerializeField] uint _seed = 1;

        readonly PlayerId _localPlayer = new PlayerId(0);
        SquadOrders _orders;
        float _accumulator;

        public Simulation Simulation { get; private set; }

        void Awake()
        {
            Simulation = new Simulation(_seed);
            _orders = new SquadOrders();
            for (var i = 0; i < SquadsPerPlayer; i++)
            {
                var x = (i - (SquadsPerPlayer - 1) * 0.5f) * 10f;
                Spawn(new PlayerId(0), x, -15f, 1f);
                Spawn(new PlayerId(1), x, 15f, -1f);
            }
            Simulation.Step();
        }

        void Update()
        {
            _orders.Poll(_camera, Simulation, _localPlayer, Simulation.Enqueue);

            _accumulator += Time.deltaTime;
            for (var i = 0; i < MaxTicksPerFrame && _accumulator >= Simulation.TickSeconds; i++)
            {
                _renderer.Capture(Simulation);
                Simulation.Step();
                _accumulator -= Simulation.TickSeconds;
            }
            // After a long hitch, drop the backlog instead of spiralling.
            _accumulator = Mathf.Min(_accumulator, Simulation.TickSeconds);

            _renderer.Draw(Simulation, _orders.Selected, _accumulator / Simulation.TickSeconds);
        }

        void Spawn(PlayerId player, float x, float z, float facing) =>
            Simulation.Enqueue(new SpawnSquadCommand(player, new System.Numerics.Vector2(x, z),
                new System.Numerics.Vector2(0f, facing), SoldiersPerSquad));
    }
}

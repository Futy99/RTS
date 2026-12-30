using System;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RTS.Client
{
    /// <summary>Preview controls: left-click selects a squad, right-click orders it to move.</summary>
    public sealed class SquadOrders
    {
        const float PickRadius = 8f;

        public SquadId? Selected { get; private set; }

        public void Poll(Camera camera, IWorldView world, PlayerId player, Action<Command> issue)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var select = mouse.leftButton.wasPressedThisFrame;
            var order = mouse.rightButton.wasPressedThisFrame;
            if (!select && !order) return;

            var ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance)) return;
            var point = ray.GetPoint(distance);
            var ground = new System.Numerics.Vector2(point.x, point.z);

            if (select)
                Selected = Pick(world, player, ground);
            else if (Selected.HasValue)
                issue(new MoveSquadCommand(player, Selected.Value, ground));
        }

        static SquadId? Pick(IWorldView world, PlayerId player, System.Numerics.Vector2 point)
        {
            SquadId? best = null;
            var bestDistance = PickRadius;
            for (var i = 0; i < world.SquadCount; i++)
            {
                var squad = world.Squad(i);
                var distance = System.Numerics.Vector2.Distance(squad.Position, point);
                if (!squad.Owner.Equals(player) || distance >= bestDistance) continue;
                best = squad.Id;
                bestDistance = distance;
            }
            return best;
        }
    }
}

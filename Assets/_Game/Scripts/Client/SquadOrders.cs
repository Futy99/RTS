using System;
using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Numerics = System.Numerics;

namespace RTS.Client
{
    /// <summary>
    /// Left click or drag selects, Shift adds. Right click moves, right drag also sets facing.
    /// Ctrl+1-9 assigns a group, 1-9 recalls it. Z, X, C, V: line, loose, wedge, square.
    /// </summary>
    public sealed class SquadOrders
    {
        const float DragPixels = 6f;
        const float PickPixels = 30f;

        readonly List<SquadId> _picked = new List<SquadId>();
        readonly List<float> _widths = new List<float>();
        readonly List<Numerics.Vector2> _destinations = new List<Numerics.Vector2>();
        Vector2 _selectStart;
        Vector2 _orderStart;
        bool _selecting;
        bool _ordering;

        public Selection Selection { get; } = new Selection();

        /// <summary>The selection rectangle being dragged, in screen pixels.</summary>
        public Rect? DragRect { get; private set; }

        public void Poll(Camera camera, IWorldView world, PlayerId player, Action<Command> issue)
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (keyboard != null) PollKeys(keyboard, player, issue);
            if (mouse == null) return;

            var pointer = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _selecting = true;
                _selectStart = pointer;
            }

            DragRect = null;
            if (_selecting)
            {
                var dragged = Vector2.Distance(_selectStart, pointer) >= DragPixels;
                var rect = Rect.MinMaxRect(
                    Mathf.Min(_selectStart.x, pointer.x), Mathf.Min(_selectStart.y, pointer.y),
                    Mathf.Max(_selectStart.x, pointer.x), Mathf.Max(_selectStart.y, pointer.y));
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    _selecting = false;
                    if (dragged) PickInside(camera, world, player, rect);
                    else PickNearest(camera, world, player, pointer);
                    Selection.Set(_picked, keyboard != null && keyboard.shiftKey.isPressed);
                }
                else if (dragged)
                {
                    DragRect = rect;
                }
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                _ordering = true;
                _orderStart = pointer;
            }
            if (_ordering && mouse.rightButton.wasReleasedThisFrame)
            {
                _ordering = false;
                Order(camera, world, player, pointer, issue);
            }
        }

        void PollKeys(Keyboard keyboard, PlayerId player, Action<Command> issue)
        {
            for (var group = 1; group < Selection.GroupCount; group++)
            {
                if (!keyboard[Key.Digit1 + (group - 1)].wasPressedThisFrame) continue;
                if (keyboard.ctrlKey.isPressed) Selection.Assign(group);
                else Selection.Recall(group);
            }

            FormationType? formation = null;
            if (keyboard.zKey.wasPressedThisFrame) formation = FormationType.Line;
            else if (keyboard.xKey.wasPressedThisFrame) formation = FormationType.Loose;
            else if (keyboard.cKey.wasPressedThisFrame) formation = FormationType.Wedge;
            else if (keyboard.vKey.wasPressedThisFrame) formation = FormationType.Square;
            if (formation == null) return;
            foreach (var squad in Selection.Current)
                issue(new SetFormationCommand(player, squad, formation.Value));
        }

        void Order(Camera camera, IWorldView world, PlayerId player, Vector2 release, Action<Command> issue)
        {
            var count = Selection.Current.Count;
            if (count == 0 || !GroundPoint(camera, _orderStart, out var target)) return;

            Numerics.Vector2? ordered = null;
            if (Vector2.Distance(_orderStart, release) >= DragPixels && GroundPoint(camera, release, out var toward)
                && Numerics.Vector2.DistanceSquared(target, toward) > 0.25f)
                ordered = Numerics.Vector2.Normalize(toward - target);

            var centre = Numerics.Vector2.Zero;
            foreach (var id in Selection.Current) centre += world.Squad(id.Value).Position;
            centre /= count;

            var travel = target - centre;
            var facing = ordered ?? (travel.LengthSquared() > 0.25f
                ? Numerics.Vector2.Normalize(travel)
                : world.Squad(Selection.Current[0].Value).Facing);

            // Keep the squads' current left-to-right order so their paths don't cross.
            var right = new Numerics.Vector2(facing.Y, -facing.X);
            _picked.Clear();
            _picked.AddRange(Selection.Current);
            _picked.Sort((a, b) => Numerics.Vector2.Dot(world.Squad(a.Value).Position, right)
                .CompareTo(Numerics.Vector2.Dot(world.Squad(b.Value).Position, right)));

            _widths.Clear();
            foreach (var id in _picked)
            {
                var squad = world.Squad(id.Value);
                _widths.Add(Formation.Width(squad.Formation, squad.SoldierCount, MovementSettings.Spacing));
            }
            OrderLayout.Destinations(target, facing, _widths, _destinations);

            for (var i = 0; i < _picked.Count; i++)
                issue(new MoveSquadCommand(player, _picked[i], _destinations[i], count > 1 ? facing : ordered));
        }

        static bool GroundPoint(Camera camera, Vector2 screen, out Numerics.Vector2 point)
        {
            var ray = camera.ScreenPointToRay(screen);
            var hit = new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance);
            var world = ray.GetPoint(distance);
            point = new Numerics.Vector2(world.x, world.z);
            return hit;
        }

        static Vector3 ScreenPoint(Camera camera, IWorldView world, int soldier)
        {
            var position = world.SoldierPosition(soldier);
            return camera.WorldToScreenPoint(new Vector3(position.X, 1f, position.Y));
        }

        void PickInside(Camera camera, IWorldView world, PlayerId player, Rect rect)
        {
            _picked.Clear();
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(player)) continue;
                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    var point = ScreenPoint(camera, world, i);
                    if (point.z <= 0f || !rect.Contains(point)) continue;
                    _picked.Add(squad.Id);
                    break;
                }
            }
        }

        void PickNearest(Camera camera, IWorldView world, PlayerId player, Vector2 pointer)
        {
            _picked.Clear();
            var best = PickPixels;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (!squad.Owner.Equals(player)) continue;
                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    var point = ScreenPoint(camera, world, i);
                    var distance = Vector2.Distance(point, pointer);
                    if (point.z <= 0f || distance >= best) continue;
                    best = distance;
                    _picked.Clear();
                    _picked.Add(squad.Id);
                }
            }
        }
    }
}

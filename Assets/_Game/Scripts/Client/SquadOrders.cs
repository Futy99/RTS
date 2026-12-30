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
        const float PreviewHold = 0.6f;
        const float PreviewFade = 0.6f;

        readonly List<SquadId> _picked = new List<SquadId>();
        readonly List<PlannedMove> _moves = new List<PlannedMove>();
        readonly List<Numerics.Vector2> _ghosts = new List<Numerics.Vector2>();
        readonly List<PreviewArrow> _arrows = new List<PreviewArrow>();
        readonly OrderPlanner _planner;
        Vector2 _selectStart;
        Vector2 _orderStart;
        bool _selecting;
        bool _ordering;
        float _previewAge = float.MaxValue;

        public SquadOrders(OrderPlanner planner) => _planner = planner;

        public Selection Selection { get; } = new Selection();

        /// <summary>Where the soldiers will stand, for the order being given or just given.</summary>
        public IReadOnlyList<Numerics.Vector2> Ghosts => _ghosts;
        public IReadOnlyList<PreviewArrow> Arrows => _arrows;

        /// <summary>1 while the button is held, then fades to 0.</summary>
        public float PreviewAlpha => Mathf.Clamp01((PreviewHold + PreviewFade - _previewAge) / PreviewFade);

        /// <summary>The selection rectangle being dragged, in screen pixels.</summary>
        public Rect? DragRect { get; private set; }

        public void Poll(Camera camera, IWorldView world, PlayerId player, Action<Command> issue)
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (!_ordering) _previewAge += Time.unscaledDeltaTime;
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
            if (!_ordering) return;

            var released = mouse.rightButton.wasReleasedThisFrame;
            Plan(camera, world, pointer);
            _planner.Preview(world, _moves, _ghosts, _arrows);
            _previewAge = 0f;
            if (!released) return;

            _ordering = false;
            foreach (var move in _moves)
                issue(new MoveSquadCommand(player, move.Squad, move.Destination, move.Facing));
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

        // Plans from where the right button went down to where the pointer is now.
        void Plan(Camera camera, IWorldView world, Vector2 pointer)
        {
            _moves.Clear();
            if (!GroundPoint(camera, _orderStart, out var target)) return;
            Numerics.Vector2? toward = null;
            if (Vector2.Distance(_orderStart, pointer) >= DragPixels && GroundPoint(camera, pointer, out var point))
                toward = point;
            _planner.Plan(world, Selection.Current, target, toward, _moves);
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

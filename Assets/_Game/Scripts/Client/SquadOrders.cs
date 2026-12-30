using System;
using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Numerics = System.Numerics;

namespace RTS.Client
{
    /// <summary>
    /// Left click or drag selects, Shift adds. Right click moves or attacks (squads, wagons, buildings), right drag
    /// also sets facing.
    /// Ctrl+1-9 assigns a group, 1-9 recalls it. Z, X, C, V: line, loose, wedge, square. B: shield or spear wall. F, G, H: aggressive, defend, hold.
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
        SquadId? _attack;
        int _razing = -1;
        int _raiding = -1;
        int _building = -1;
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

        public void Poll(Camera camera, IWorldView world, PlayerId player, Action<Command> issue,
            bool mouseTaken = false)
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (!_ordering) _previewAge += Time.unscaledDeltaTime;
            if (keyboard != null) PollKeys(keyboard, world, player, issue);
            if (mouse == null) return;

            var pointer = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !mouseTaken)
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

            if (mouse.rightButton.wasPressedThisFrame && !mouseTaken)
            {
                _ordering = true;
                _orderStart = pointer;
                _attack = EnemyAt(camera, world, player, pointer);
                _raiding = _attack.HasValue ? -1 : WagonAt(camera, world, player, pointer);
                _razing = _attack.HasValue || _raiding >= 0 ? -1
                    : BuildingAt(camera, world, pointer, b => !b.Owner.Equals(player));
                _building = _attack.HasValue || _raiding >= 0 || _razing >= 0 || !BuildersSelected(world) ? -1
                    : BuildingAt(camera, world, pointer, b => b.Owner.Equals(player) && !b.Built);
                if (_attack.HasValue || _raiding >= 0 || _razing >= 0 || _building >= 0) _previewAge = float.MaxValue;
            }
            if (!_ordering) return;

            var released = mouse.rightButton.wasReleasedThisFrame;
            // Only the builder crews answer an order on a foundation.
            if (_building >= 0)
            {
                if (!released) return;
                _ordering = false;
                foreach (var squad in Selection.Current)
                    if (world.Squad(squad.Value).Type == UnitType.Builders)
                        issue(new BuildCommand(player, squad, _building));
                return;
            }
            if (_raiding >= 0)
            {
                if (!released) return;
                _ordering = false;
                foreach (var squad in Selection.Current)
                    issue(new AttackWagonCommand(player, squad, _raiding));
                return;
            }
            if (_razing >= 0)
            {
                if (!released) return;
                _ordering = false;
                foreach (var squad in Selection.Current)
                    issue(new AttackBuildingCommand(player, squad, _razing));
                return;
            }
            if (_attack.HasValue)
            {
                if (!released) return;
                _ordering = false;
                foreach (var squad in Selection.Current)
                    issue(new AttackSquadCommand(player, squad, _attack.Value));
                return;
            }

            Plan(camera, world, pointer);
            _planner.Preview(world, _moves, _ghosts, _arrows);
            _previewAge = 0f;
            if (!released) return;

            _ordering = false;
            foreach (var move in _moves)
                issue(new MoveSquadCommand(player, move.Squad, move.Destination, move.Facing));
        }

        SquadId? EnemyAt(Camera camera, IWorldView world, PlayerId player, Vector2 pointer)
        {
            SquadId? found = null;
            var best = PickPixels;
            for (var s = 0; s < world.SquadCount; s++)
            {
                var squad = world.Squad(s);
                if (squad.Owner.Equals(player)) continue;
                for (var i = squad.FirstSoldier; i < squad.FirstSoldier + squad.SoldierCount; i++)
                {
                    if (!world.Alive(i)) continue;
                    var point = ScreenPoint(camera, world, i);
                    var distance = Vector2.Distance(point, pointer);
                    if (point.z <= 0f || distance >= best) continue;
                    best = distance;
                    found = squad.Id;
                }
            }
            return found;
        }

        // The enemy wagon nearest the pointer, or -1.
        static int WagonAt(Camera camera, IWorldView world, PlayerId player, Vector2 pointer)
        {
            var found = -1;
            var best = PickPixels;
            for (var w = 0; w < world.WagonCount; w++)
            {
                var wagon = world.Wagon(w);
                if (wagon.Owner.Equals(player) || wagon.Health <= 0f) continue;
                var point = camera.WorldToScreenPoint(new Vector3(wagon.Position.X, 0.8f, wagon.Position.Y));
                var distance = Vector2.Distance(point, pointer);
                if (point.z <= 0f || distance >= best) continue;
                best = distance;
                found = w;
            }
            return found;
        }

        bool BuildersSelected(IWorldView world)
        {
            foreach (var id in Selection.Current)
            {
                var squad = world.Squad(id.Value);
                if (squad.Type == UnitType.Builders && squad.Alive > 0) return true;
            }
            return false;
        }

        // The first standing building under the pointer that fits, or -1.
        static int BuildingAt(Camera camera, IWorldView world, Vector2 pointer, Func<BuildingState, bool> fits)
        {
            var ray = camera.ScreenPointToRay(pointer);
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (building.Health <= 0f || !fits(building)) continue;
                var height = BuildingView.Height(building.Type);
                var bounds = new Bounds(new Vector3(building.Position.X, height * 0.5f, building.Position.Y),
                    new Vector3(building.Size, height, building.Size));
                if (bounds.IntersectRay(ray)) return i;
            }
            return -1;
        }

        void PollKeys(Keyboard keyboard, IWorldView world, PlayerId player, Action<Command> issue)
        {
            for (var group = 1; group < Selection.GroupCount; group++)
            {
                if (!keyboard[Key.Digit1 + (group - 1)].wasPressedThisFrame) continue;
                if (keyboard.ctrlKey.isPressed) Selection.Assign(group);
                else Selection.Recall(group);
            }

            Stance? stance = null;
            if (keyboard.fKey.wasPressedThisFrame) stance = Stance.Aggressive;
            else if (keyboard.gKey.wasPressedThisFrame) stance = Stance.Defend;
            else if (keyboard.hKey.wasPressedThisFrame) stance = Stance.Hold;
            if (stance != null)
                foreach (var squad in Selection.Current)
                    issue(new SetStanceCommand(player, squad, stance.Value));

            FormationType? formation = null;
            if (keyboard.zKey.wasPressedThisFrame) formation = FormationType.Line;
            else if (keyboard.xKey.wasPressedThisFrame) formation = FormationType.Loose;
            else if (keyboard.cKey.wasPressedThisFrame) formation = FormationType.Wedge;
            else if (keyboard.vKey.wasPressedThisFrame) formation = FormationType.Square;
            if (formation != null)
                foreach (var squad in Selection.Current)
                    issue(new SetFormationCommand(player, squad, formation.Value));

            if (!keyboard.bKey.wasPressedThisFrame) return;
            foreach (var id in Selection.Current)
            {
                var type = world.Squad(id.Value).Type;
                if (type == UnitType.Swordsmen)
                    issue(new SetFormationCommand(player, id, FormationType.ShieldWall));
                else if (type == UnitType.Spearmen)
                    issue(new SetFormationCommand(player, id, FormationType.SpearWall));
            }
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
                    if (!world.Alive(i) || point.z <= 0f || !rect.Contains(point)) continue;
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
                    if (!world.Alive(i) || point.z <= 0f || distance >= best) continue;
                    best = distance;
                    _picked.Clear();
                    _picked.Add(squad.Id);
                }
            }
        }
    }
}

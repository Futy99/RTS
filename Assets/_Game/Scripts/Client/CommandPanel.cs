using System;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Numerics = System.Numerics;

namespace RTS.Client
{
    /// <summary>
    /// Supply, building and recruiting. Q places a barracks (left click places, right click or Esc cancels);
    /// R, T, Y, U recruit at the barracks with the shortest queue and O recruits builders at the main building. The buttons do the same.
    /// </summary>
    public sealed class CommandPanel : MonoBehaviour
    {
        const float Width = 230f;
        const float Row = 28f;
        const float Margin = 10f;
        const int Buttons = 6;

        static readonly string[] Names = { "Spearmen", "Swordsmen", "Archers", "Cavalry", "Builders" };
        static readonly string[] Keys = { "R", "T", "Y", "U", "O" };

        [SerializeField] BuildingView _buildings;

        IWorldView _world;
        CombatRules _rules;
        Camera _camera;
        PlayerId _player;
        bool _placing;

        public void Show(IWorldView world, CombatRules rules, Camera camera, PlayerId player)
        {
            _world = world;
            _rules = rules;
            _camera = camera;
            _player = player;
        }

        /// <summary>True when the mouse belongs to the panel this frame, so it shouldn't give orders.</summary>
        public bool Poll(Action<Command> issue)
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            var clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            var button = ButtonAt(pointer);

            if (keyboard != null)
            {
                if (keyboard.qKey.wasPressedThisFrame) _placing = !_placing;
                if (keyboard.escapeKey.wasPressedThisFrame) _placing = false;
                if (keyboard.rKey.wasPressedThisFrame) Recruit(UnitType.Spearmen, issue);
                if (keyboard.tKey.wasPressedThisFrame) Recruit(UnitType.Swordsmen, issue);
                if (keyboard.yKey.wasPressedThisFrame) Recruit(UnitType.Archers, issue);
                if (keyboard.uKey.wasPressedThisFrame) Recruit(UnitType.Cavalry, issue);
                if (keyboard.oKey.wasPressedThisFrame) Recruit(UnitType.Builders, issue);
            }
            if (clicked && button == 0) _placing = !_placing;
            else if (clicked && button > 0) Recruit((UnitType)(button - 1), issue);

            if (!_placing)
            {
                _buildings.Ghost(null, 0, false);
                return button >= 0;
            }

            var cancel = mouse != null && mouse.rightButton.wasPressedThisFrame;
            var ray = _camera.ScreenPointToRay(pointer);
            if (button < 0 && new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance))
            {
                var point = ray.GetPoint(distance);
                var spot = new Numerics.Vector2(point.x, point.z);
                var allowed = _world.CanPlace(_player, BuildingType.Barracks, spot);
                _buildings.Ghost(spot, _rules.Economy[BuildingType.Barracks].Size, allowed);
                if (clicked && allowed)
                {
                    issue(new PlaceBuildingCommand(_player, BuildingType.Barracks, spot));
                    _placing = false;
                }
            }
            else
            {
                _buildings.Ghost(null, 0, false);
            }
            if (cancel) _placing = false;
            return true;
        }

        /// <summary>Screen rectangle of a button, in GUI coordinates: 0 is the barracks, then the unit types.</summary>
        public static Rect ButtonRect(int index) => new Rect(Screen.width - Width - Margin,
            Screen.height - Margin - Row * (Buttons - index), Width, Row - 3f);

        static int ButtonAt(Vector2 pointer)
        {
            var point = new Vector2(pointer.x, Screen.height - pointer.y);
            for (var i = 0; i < Buttons; i++)
                if (ButtonRect(i).Contains(point)) return i;
            return -1;
        }

        int FreeTrainer(UnitType unit)
        {
            var best = -1;
            var shortest = int.MaxValue;
            for (var i = 0; i < _world.BuildingCount; i++)
            {
                var building = _world.Building(i);
                if (!building.Owner.Equals(_player) || building.Type != TrainedAt(unit) ||
                    building.Health <= 0f || !building.Built || building.Queued >= shortest) continue;
                best = i;
                shortest = building.Queued;
            }
            return best;
        }

        static BuildingType TrainedAt(UnitType type) =>
            type == UnitType.Builders ? BuildingType.Main : BuildingType.Barracks;

        void Recruit(UnitType type, Action<Command> issue)
        {
            var trainer = FreeTrainer(type);
            if (trainer >= 0) issue(new RecruitCommand(_player, trainer, type));
        }

        void OnGUI()
        {
            if (_world == null) return;
            var supply = _world.Supply(_player);

            var top = ButtonRect(0).y - Row;
            GUI.Label(new Rect(ButtonRect(0).x, top, Width, 20f), $"Supply {(int)supply}");
            var cost = _rules.Economy[BuildingType.Barracks].Cost;
            GUI.enabled = supply >= cost;
            GUI.Box(ButtonRect(0), _placing ? "Choose a spot near your main building" : $"Q  Barracks ({cost})");
            for (var type = 0; type < Names.Length; type++)
            {
                var unit = _rules.Units[type];
                var trainer = FreeTrainer((UnitType)type);
                GUI.enabled = trainer >= 0 && supply >= unit.Cost &&
                    _world.Building(trainer).Queued < _rules.Economy.MaxQueue;
                GUI.Box(ButtonRect(type + 1), $"{Keys[type]}  {Names[type]} ({unit.Cost})");
            }
            GUI.enabled = true;

            for (var i = 0; i < _world.BuildingCount; i++)
            {
                var building = _world.Building(i);
                if (!building.Owner.Equals(_player) || building.Health <= 0f || building.Queued == 0) continue;
                top -= 20f;
                GUI.Label(new Rect(ButtonRect(0).x, top, Width + Margin, 20f),
                    $"Training {Names[(int)building.Training]} {Mathf.CeilToInt(building.TrainSecondsLeft)} s" +
                    (building.Queued > 1 ? $"  (+{building.Queued - 1})" : ""));
            }
        }
    }
}

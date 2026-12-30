using System;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using Numerics = System.Numerics;

namespace RTS.Client
{
    /// <summary>
    /// Supply, building and recruiting. Q barracks, E outpost, I depot (left click places, right click or Esc
    /// cancels); O recruits builders at the main building, R, T, Y, U recruit at the barracks with the shortest
    /// queue; P buys a trade wagon where the fewest are. The buttons do the same.
    /// </summary>
    public sealed class CommandPanel : MonoBehaviour
    {
        const float Width = 230f;
        const float Row = 28f;
        const float Margin = 10f;

        // The buttons from top to bottom: what can be placed, then what can be recruited.
        static readonly BuildingType[] Buildable = { BuildingType.Barracks, BuildingType.Outpost, BuildingType.Depot };
        static readonly string[] BuildKeys = { "Q", "E", "I" };
        static readonly string[] BuildHints =
        {
            "Place inside your range", "Place clear of enemy range", "Place on a marked site",
        };
        static readonly UnitType[] Units =
            { UnitType.Builders, UnitType.Spearmen, UnitType.Swordsmen, UnitType.Archers, UnitType.Cavalry };
        static readonly string[] Names = { "Spearmen", "Swordsmen", "Archers", "Cavalry", "Builders" };
        static readonly string[] Keys = { "R", "T", "Y", "U", "O" }; // as Names, by unit type
        static readonly int WagonButton = Buildable.Length + Units.Length;
        static readonly int Buttons = WagonButton + 1;

        [SerializeField] BuildingView _buildings;

        IWorldView _world;
        CombatRules _rules;
        Camera _camera;
        PlayerId _player;
        BuildingType? _placing;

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
                if (keyboard.qKey.wasPressedThisFrame) Toggle(BuildingType.Barracks);
                if (keyboard.eKey.wasPressedThisFrame) Toggle(BuildingType.Outpost);
                if (keyboard.iKey.wasPressedThisFrame) Toggle(BuildingType.Depot);
                if (keyboard.escapeKey.wasPressedThisFrame) _placing = null;
                if (keyboard.rKey.wasPressedThisFrame) Recruit(UnitType.Spearmen, issue);
                if (keyboard.tKey.wasPressedThisFrame) Recruit(UnitType.Swordsmen, issue);
                if (keyboard.yKey.wasPressedThisFrame) Recruit(UnitType.Archers, issue);
                if (keyboard.uKey.wasPressedThisFrame) Recruit(UnitType.Cavalry, issue);
                if (keyboard.oKey.wasPressedThisFrame) Recruit(UnitType.Builders, issue);
                if (keyboard.pKey.wasPressedThisFrame) BuyWagon(issue);
            }
            if (clicked && button >= 0)
            {
                if (button < Buildable.Length) Toggle(Buildable[button]);
                else if (button < WagonButton) Recruit(Units[button - Buildable.Length], issue);
                else BuyWagon(issue);
            }

            _buildings.ClearRanges();
            if (_placing == null)
            {
                _buildings.Ghost(null, 0, false);
                return button >= 0;
            }

            ShowRanges();
            var type = _placing.Value;
            var cancel = mouse != null && mouse.rightButton.wasPressedThisFrame;
            var ray = _camera.ScreenPointToRay(pointer);
            if (button < 0 && new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance))
            {
                var point = ray.GetPoint(distance);
                var spot = new Numerics.Vector2(point.x, point.z);
                if (type == BuildingType.Depot) spot = NearbySite(spot);
                var allowed = _world.CanPlace(_player, type, spot);
                _buildings.Ghost(spot, _rules.Economy[type].Size, allowed);
                var radius = _rules.Economy.RadiusOf(type);
                if (radius > 0f) _buildings.Range(spot, radius, _player);
                if (clicked && allowed)
                {
                    issue(new PlaceBuildingCommand(_player, type, spot));
                    _placing = null;
                }
            }
            else
            {
                _buildings.Ghost(null, 0, false);
            }
            if (cancel) _placing = null;
            return true;
        }

        /// <summary>Screen rectangle of a button, in GUI coordinates, counted from the top.</summary>
        public static Rect ButtonRect(int index) => new Rect(Screen.width - Width - Margin,
            Screen.height - Margin - Row * (Buttons - index), Width, Row - 3f);

        static int ButtonAt(Vector2 pointer)
        {
            var point = new Vector2(pointer.x, Screen.height - pointer.y);
            for (var i = 0; i < Buttons; i++)
                if (ButtonRect(i).Contains(point)) return i;
            return -1;
        }

        void Toggle(BuildingType type) => _placing = _placing == type ? (BuildingType?)null : type;

        // Where the ground is taken and where it could be.
        void ShowRanges()
        {
            for (var i = 0; i < _world.BuildingCount; i++)
            {
                var building = _world.Building(i);
                var radius = _rules.Economy.RadiusOf(building.Type);
                if (radius > 0f && building.Health > 0f && building.Built)
                    _buildings.Range(building.Position, radius, building.Owner);
            }
        }

        Numerics.Vector2 NearbySite(Numerics.Vector2 spot)
        {
            for (var i = 0; i < _world.SiteCount; i++)
            {
                var site = _world.Site(i);
                if (Numerics.Vector2.Distance(site, spot) <= EconomyRules.SiteSnapMetres) return site;
            }
            return spot;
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

        // The main building or outpost with the fewest wagons that can take another, or -1.
        int WagonHome()
        {
            var best = -1;
            var fewest = int.MaxValue;
            for (var i = 0; i < _world.BuildingCount; i++)
            {
                if (!_world.CanBuyWagon(_player, i)) continue;
                var wagons = 0;
                for (var w = 0; w < _world.WagonCount; w++)
                {
                    var wagon = _world.Wagon(w);
                    if (wagon.Building == i && wagon.Health > 0f) wagons++;
                }
                if (wagons >= fewest) continue;
                best = i;
                fewest = wagons;
            }
            return best;
        }

        void BuyWagon(Action<Command> issue)
        {
            var home = WagonHome();
            if (home >= 0) issue(new BuyWagonCommand(_player, home));
        }

        void OnGUI()
        {
            if (_world == null) return;
            var supply = _world.Supply(_player);

            var top = ButtonRect(0).y - Row;
            GUI.Label(new Rect(ButtonRect(0).x, top, Width, 20f), $"Supply {(int)supply}");
            for (var i = 0; i < Buildable.Length; i++)
            {
                var type = Buildable[i];
                var cost = _rules.Economy[type].Cost;
                GUI.enabled = supply >= cost;
                GUI.Box(ButtonRect(i), _placing == type ? BuildHints[i] : $"{BuildKeys[i]}  {type} ({cost})");
            }
            for (var i = 0; i < Units.Length; i++)
            {
                var type = (int)Units[i];
                var unit = _rules.Units[type];
                var trainer = FreeTrainer(Units[i]);
                GUI.enabled = trainer >= 0 && supply >= unit.Cost &&
                    _world.Building(trainer).Queued < _rules.Economy.MaxQueue;
                GUI.Box(ButtonRect(Buildable.Length + i), $"{Keys[type]}  {Names[type]} ({unit.Cost})");
            }
            GUI.enabled = WagonHome() >= 0;
            GUI.Box(ButtonRect(WagonButton), $"P  Trade wagon ({_rules.Economy.WagonCost})");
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

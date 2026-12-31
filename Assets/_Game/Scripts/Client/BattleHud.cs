using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Squad and building labels, the selected squads, the controls and the result of the match.</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        static readonly string[] Names = { "Spearmen", "Swordsmen", "Archers", "Cavalry", "Builders" };
        static readonly string[] Formations = { "line", "loose", "wedge", "square", "shield wall", "spear wall" };
        static readonly string[] Buildings = { "Main building", "Barracks", "Outpost", "Depot" };

        IWorldView _world;
        Selection _selection;
        Camera _camera;
        PlayerId _player;
        GUIStyle _label;
        GUIStyle _banner;

        public void Show(IWorldView world, Selection selection, Camera camera, PlayerId player)
        {
            _world = world;
            _selection = selection;
            _camera = camera;
            _player = player;
        }

        void OnGUI()
        {
            if (_world == null) return;
            _label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _banner ??= new GUIStyle(_label) { fontSize = 40 };

            for (var s = 0; s < _world.SquadCount; s++)
            {
                var squad = _world.Squad(s);
                var own = squad.Owner.Equals(_player);
                if (squad.Alive == 0) continue;

                var point = _camera.WorldToScreenPoint(new Vector3(squad.Position.X, 3f, squad.Position.Y));
                if (point.z <= 0f) continue;
                GUI.color = own ? (_selection.Contains(squad.Id) ? Color.white : new Color(0.6f, 0.8f, 1f))
                    : new Color(1f, 0.6f, 0.55f);
                GUI.Label(new Rect(point.x - 80f, Screen.height - point.y - 24f, 160f, 20f),
                    $"{Names[(int)squad.Type]} {squad.Alive}", _label);
            }

            GUI.color = Color.white;
            var y = Screen.height - 28f;
            GUI.Label(new Rect(10f, y, 900f, 20f),
                "Right click: move / attack / raid / build. Z X C V B: formations. " +
                "F G H: stance. Space: pause  [ ]: speed  F5: restart");
            for (var i = _selection.Current.Count - 1; i >= 0; i--)
            {
                var squad = _world.Squad(_selection.Current[i].Value);
                if (squad.Alive == 0) continue;
                y -= 20f;
                GUI.Label(new Rect(10f, y, 600f, 20f),
                    $"{Names[(int)squad.Type]} {squad.Alive}/{squad.SoldierCount}  {squad.Stance}  " +
                    $"{Formations[(int)squad.Formation]}{(squad.Fighting ? "  fighting" : "")}");
            }

            DrawBuildings();
            DrawWagons();
            DrawZones();
            DrawPoints();

            if (_world.Winner < 0) return;
            GUI.color = Color.white;
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 60f),
                _world.Winner == _player.Value ? "Victory  -  F5 to restart" : "Defeat  -  F5 to restart", _banner);
        }

        // Only while something is happening there; the rings say who owns it.
        void DrawZones()
        {
            for (var z = 0; z < _world.ZoneCount; z++)
            {
                var zone = _world.Zone(z);
                if (!zone.Contested && zone.Progress <= 0f) continue;
                var point = _camera.WorldToScreenPoint(new Vector3(zone.Position.X, 1f, zone.Position.Y));
                if (point.z <= 0f) continue;
                var text = zone.Contested ? "Contested"
                    : $"{(zone.Owner < 0 ? "Capturing" : "Neutralising")} {(int)(zone.Progress * 100f)}%";
                GUI.color = zone.Contested ? Color.white
                    : zone.Capturer == _player.Value ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.6f, 0.55f);
                GUI.Label(new Rect(point.x - 80f, Screen.height - point.y - 10f, 160f, 20f), text, _label);
            }
            GUI.color = Color.white;
        }

        void DrawPoints()
        {
            if (_world.ZoneCount == 0) return;
            var enemy = new PlayerId((byte)(1 - _player.Value));
            int own = 0, theirs = 0;
            for (var z = 0; z < _world.ZoneCount; z++)
            {
                var owner = _world.Zone(z).Owner;
                if (owner == _player.Value) own++;
                else if (owner >= 0) theirs++;
            }
            GUI.Box(new Rect(Screen.width * 0.5f - 210f, 34f, 420f, 26f), GUIContent.none);
            GUI.color = new Color(0.6f, 0.8f, 1f);
            GUI.Label(new Rect(Screen.width * 0.5f - 205f, 37f, 200f, 20f),
                $"You {_world.VictoryPoints(_player)}  ({own} {(own == 1 ? "zone" : "zones")})", _label);
            GUI.color = new Color(1f, 0.6f, 0.55f);
            GUI.Label(new Rect(Screen.width * 0.5f + 5f, 37f, 200f, 20f),
                $"Enemy {_world.VictoryPoints(enemy)}  ({theirs} {(theirs == 1 ? "zone" : "zones")})", _label);
            GUI.color = Color.white;
        }

        // Only the damaged ones: a label on every wagon would be noise.
        void DrawWagons()
        {
            for (var w = 0; w < _world.WagonCount; w++)
            {
                var wagon = _world.Wagon(w);
                if (wagon.Health <= 0f || wagon.Health >= wagon.MaxHealth) continue;
                var point = _camera.WorldToScreenPoint(new Vector3(wagon.Position.X, 2.5f, wagon.Position.Y));
                if (point.z <= 0f) continue;
                GUI.color = wagon.Owner.Equals(_player) ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.6f, 0.55f);
                GUI.Label(new Rect(point.x - 80f, Screen.height - point.y - 20f, 160f, 20f),
                    $"Wagon {Mathf.CeilToInt(wagon.Health)}/{(int)wagon.MaxHealth}", _label);
            }
            GUI.color = Color.white;
        }

        int Wagons(int building)
        {
            var count = 0;
            for (var w = 0; w < _world.WagonCount; w++)
            {
                var wagon = _world.Wagon(w);
                if (wagon.Building == building && wagon.Health > 0f) count++;
            }
            return count;
        }

        void DrawBuildings()
        {
            for (var i = 0; i < _world.BuildingCount; i++)
            {
                var building = _world.Building(i);
                if (building.Health <= 0f) continue;
                var point = _camera.WorldToScreenPoint(new Vector3(building.Position.X,
                    BuildingView.Height(building.Type) + 1f, building.Position.Y));
                if (point.z <= 0f) continue;
                var name = Buildings[(int)building.Type];
                var state = !building.Built ? $"{(int)(building.BuildProgress * 100f)}% built"
                    : "";
                var health = $"{Mathf.CeilToInt(building.Health)}/{(int)building.MaxHealth}";
                if (building.Owner.Equals(_player) && _world.RoadLength(i) > 0) state += $"wagons {Wagons(i)}";
                GUI.color = building.Owner.Equals(_player) ? new Color(0.6f, 0.8f, 1f) : new Color(1f, 0.6f, 0.55f);
                GUI.Label(new Rect(point.x - 100f, Screen.height - point.y - 20f, 200f, 20f), $"{name}  {state}  {health}", _label);
            }
            GUI.color = Color.white;
        }
    }
}

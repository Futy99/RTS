using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Squad labels, the selected squads, the controls and the result of the battle.</summary>
    public sealed class BattleHud : MonoBehaviour
    {
        static readonly string[] Names = { "Spearmen", "Swordsmen", "Archers", "Cavalry" };
        static readonly string[] Formations = { "line", "loose", "wedge", "square", "shield wall", "spear wall" };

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

            var mine = 0;
            var theirs = 0;
            for (var s = 0; s < _world.SquadCount; s++)
            {
                var squad = _world.Squad(s);
                var own = squad.Owner.Equals(_player);
                if (own) mine += squad.Alive;
                else theirs += squad.Alive;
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
                "Right click: move / attack. Z X C V: line loose wedge square. B: shield or spear wall. " +
                "F: aggressive  G: defend  H: hold. Space: pause  [ ]: speed  F5: restart");
            for (var i = _selection.Current.Count - 1; i >= 0; i--)
            {
                var squad = _world.Squad(_selection.Current[i].Value);
                if (squad.Alive == 0) continue;
                y -= 20f;
                GUI.Label(new Rect(10f, y, 600f, 20f),
                    $"{Names[(int)squad.Type]} {squad.Alive}/{squad.SoldierCount}  {squad.Stance}  " +
                    $"{Formations[(int)squad.Formation]}{(squad.Fighting ? "  fighting" : "")}");
            }

            if (_world.SquadCount == 0 || mine > 0 && theirs > 0) return;
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 60f),
                mine > 0 ? "Victory  -  F5 to restart" : "Defeat  -  F5 to restart", _banner);
        }
    }
}

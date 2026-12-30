using RTS.App;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RTS.DevTools
{
    /// <summary>
    /// Space pauses, [ and ] change speed, F5 restarts. F4 turns the opponent off and on. F6 spawns your squad at
    /// the pointer, F7 an enemy one, F8 picks the unit type.
    /// </summary>
    public sealed class BattleControls : MonoBehaviour
    {
        static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 2f, 4f };

        [SerializeField] MatchRunner _runner;
        [SerializeField] Camera _camera;

        int _speed = 2;
        UnitType _spawnType;
        float _noticeUntil;

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.spaceKey.wasPressedThisFrame) _runner.Paused = !_runner.Paused;
            if (keyboard.leftBracketKey.wasPressedThisFrame) SetSpeed(_speed - 1);
            if (keyboard.rightBracketKey.wasPressedThisFrame) SetSpeed(_speed + 1);
            if (keyboard.f5Key.wasPressedThisFrame) SceneManager.LoadScene(gameObject.scene.path);
            if (keyboard.f4Key.wasPressedThisFrame) _runner.OpponentActive = !_runner.OpponentActive;
            if (keyboard.f8Key.wasPressedThisFrame)
            {
                _spawnType = (UnitType)(((int)_spawnType + 1) % 5);
                _noticeUntil = Time.unscaledTime + 2f;
            }
            if (keyboard.f6Key.wasPressedThisFrame) Spawn(_runner.LocalPlayer, 1f);
            if (keyboard.f7Key.wasPressedThisFrame) Spawn(new PlayerId(1), -1f);
        }

        void SetSpeed(int index)
        {
            _speed = Mathf.Clamp(index, 0, Speeds.Length - 1);
            _runner.Speed = Speeds[_speed];
        }

        void Spawn(PlayerId player, float facing)
        {
            if (Mouse.current == null) return;
            var ray = _camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance)) return;
            var point = ray.GetPoint(distance);
            _runner.Simulation.Enqueue(new SpawnSquadCommand(player, new System.Numerics.Vector2(point.x, point.z),
                new System.Numerics.Vector2(0f, facing), _runner.Rules[_spawnType].SquadSize, _spawnType));
        }

        void OnGUI()
        {
            var text = _runner.Paused ? "PAUSED" : _runner.Speed != 1f ? $"Speed x{_runner.Speed}" : "";
            if (!_runner.OpponentActive) text += "   Opponent off";
            if (Time.unscaledTime < _noticeUntil) text += $"   Spawn: {_spawnType}";
            GUI.Label(new Rect(Screen.width * 0.5f - 100f, 10f, 400f, 20f), text);
        }
    }
}

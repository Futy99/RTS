using System;
using System.Globalization;
using System.IO;
using RTS.App;
using RTS.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RTS.DevTools
{
    /// <summary>
    /// Shows frame and tick times; F3 draws paths and slots. Started with "-benchmark file", it orders both
    /// armies about for 60 s, writes the results and quits.
    /// </summary>
    public sealed class PerfOverlay : MonoBehaviour
    {
        const float WarmUp = 3f;
        const float Duration = 60f;
        const float OrderInterval = 12f;

        [SerializeField] MatchRunner _runner;
        [SerializeField] Mesh _markerMesh;
        [SerializeField] Material _markerMaterial;

        readonly SampleWindow _frames = new SampleWindow();
        readonly SampleWindow _ticks = new SampleWindow();
        readonly FrameTimes _work = new FrameTimes();
        readonly Matrix4x4[] _markers = new Matrix4x4[1023];
        int _markerCount;
        bool _drawMarkers;
        string _text = "";
        float _nextText;

        string _benchmarkFile;
        float _elapsed;
        float _nextOrder;
        int _orderRound;

        void Start()
        {
            var arguments = Environment.GetCommandLineArgs();
            var flag = Array.IndexOf(arguments, "-benchmark");
            if (flag >= 0 && flag + 1 < arguments.Length)
            {
                _benchmarkFile = arguments[flag + 1];
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Application.runInBackground = true;
            }
            _runner.Ticked += OnTicked;
        }

        void OnDestroy() => _runner.Ticked -= OnTicked;

        void OnTicked(float milliseconds) => _ticks.Add(Time.unscaledTime, milliseconds);

        void Update()
        {
            _frames.Add(Time.unscaledTime, Time.unscaledDeltaTime * 1000f);
            _work.Sample(Time.unscaledTime);
            if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame) _drawMarkers = !_drawMarkers;
            if (_drawMarkers) DrawMarkers();
            if (_benchmarkFile != null) Benchmark();

            if (Time.unscaledTime < _nextText) return;
            _nextText = Time.unscaledTime + 0.5f;
            _text = $"Soldiers {_runner.Simulation.SoldierCount}   Tick {_runner.Simulation.Tick}\n" +
                    $"Frame p95 {_frames.Percentile(0.95f):0.0} ms\nTick p95 {_ticks.Percentile(0.95f):0.00} ms\n" +
                    "F3: paths, slots and targets";
        }

        void OnGUI() => GUI.Label(new Rect(10, 10, 400, 100), _text);

        void Benchmark()
        {
            var before = _elapsed;
            _elapsed += Time.unscaledDeltaTime;
            if (before < WarmUp && _elapsed >= WarmUp)
            {
                _frames.Clear();
                _ticks.Clear();
                _work.Clear();
            }

            if (_elapsed >= _nextOrder)
            {
                _nextOrder += OrderInterval;
                OrderEveryone(_orderRound++);
            }

            if (_elapsed < WarmUp + Duration) return;
            var result = string.Format(CultureInfo.InvariantCulture,
                "soldiers={0}\nresolution={1}x{2}\nframes={3}\nframe_ms_median={4:0.000}\nframe_ms_p95={5:0.000}\n" +
                "frame_ms_max={6:0.000}\ncpu_ms_p95={10:0.000}\ngpu_ms_p95={11:0.000}\ntick_ms_median={7:0.000}\ntick_ms_p95={8:0.000}\ntick_ms_max={9:0.000}\n",
                _runner.Simulation.SoldierCount, Screen.width, Screen.height, _frames.Count,
                _frames.Percentile(0.5f), _frames.Percentile(0.95f), _frames.Percentile(1f),
                _ticks.Percentile(0.5f), _ticks.Percentile(0.95f), _ticks.Percentile(1f),
                _work.Cpu.Percentile(0.95f), _work.Gpu.Percentile(0.95f));
            File.WriteAllText(_benchmarkFile, result);
            _benchmarkFile = null;
            Application.Quit();
        }

        // Sends each army across the map and back, through the crossings and into each other.
        void OrderEveryone(int round)
        {
            var sim = _runner.Simulation;
            for (var s = 0; s < sim.SquadCount; s++)
            {
                var squad = sim.Squad(s);
                var side = squad.Owner.Value == 0 ? 1f : -1f;
                if (round % 2 == 1) side = -side;
                var x = (s / 2 % 10 - 4.5f) * 11f;
                var z = 20f + s / 20 * 7f;
                sim.Enqueue(new MoveSquadCommand(squad.Owner, squad.Id, new System.Numerics.Vector2(x, side * z)));
            }
        }

        void DrawMarkers()
        {
            var sim = _runner.Simulation;
            for (var i = 0; i < sim.SoldierCount; i++)
                if (sim.Alive(i)) AddMarker(sim.SlotPosition(i), 0.2f);
            for (var s = 0; s < sim.SquadCount; s++)
            {
                var squad = sim.Squad(s);
                if (squad.Target >= 0) AddLine(squad.Position, sim.Squad(squad.Target).Position, 0.15f);
                var from = squad.Position;
                for (var p = 0; p < sim.PathLength(s); p++)
                {
                    var to = sim.PathPoint(s, p);
                    AddLine(from, to, 0.4f);
                    from = to;
                }
            }
            Flush();
        }

        void AddLine(System.Numerics.Vector2 from, System.Numerics.Vector2 to, float size)
        {
            var steps = (int)System.Numerics.Vector2.Distance(from, to) + 1;
            for (var i = 1; i <= steps; i++)
                AddMarker(System.Numerics.Vector2.Lerp(from, to, i / (float)steps), size);
        }

        void AddMarker(System.Numerics.Vector2 position, float size)
        {
            _markers[_markerCount++] = Matrix4x4.TRS(new Vector3(position.X, 0.2f, position.Y), Quaternion.identity,
                Vector3.one * size);
            if (_markerCount == _markers.Length) Flush();
        }

        void Flush()
        {
            if (_markerCount == 0) return;
            Graphics.RenderMeshInstanced(new RenderParams(_markerMaterial), _markerMesh, 0, _markers, _markerCount);
            _markerCount = 0;
        }
    }
}

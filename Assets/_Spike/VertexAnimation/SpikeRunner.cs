using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Throwaway spike: draws 1,000 then 3,000 generated soldiers animated from textures and records frame times.
/// Start a player with "-spike file".
/// </summary>
public sealed class SpikeRunner : MonoBehaviour
{
    const int Frames = 32;
    const float WarmUp = 3f;
    const float Duration = 20f;
    static readonly int[] Counts = { 1000, 3000 };

    [SerializeField] Material _material;

    readonly Matrix4x4[] _batch = new Matrix4x4[1023];
    readonly List<float> _frame = new List<float>();
    readonly List<float> _cpu = new List<float>();
    readonly List<float> _gpu = new List<float>();
    readonly FrameTiming[] _timing = new FrameTiming[1];
    Mesh _mesh;
    Material _instance;
    string _file;
    string _result = "";
    float _elapsed;
    int _stage;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void LoadWhenAsked()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-spike") >= 0 &&
            SceneManager.GetActiveScene().name != "Spike")
            SceneManager.LoadScene("Spike");
    }

    struct Part
    {
        public Vector3 Centre, Size, Pivot;
        public float Swing;
    }

    static readonly Part[] Parts =
    {
        new Part { Centre = new Vector3(0, 1.05f, 0), Size = new Vector3(0.5f, 0.6f, 0.3f) },
        new Part { Centre = new Vector3(0, 1.55f, 0), Size = new Vector3(0.3f, 0.3f, 0.3f) },
        new Part { Centre = new Vector3(-0.14f, 0.4f, 0), Size = new Vector3(0.18f, 0.75f, 0.2f), Pivot = new Vector3(0, 0.75f, 0), Swing = 35 },
        new Part { Centre = new Vector3(0.14f, 0.4f, 0), Size = new Vector3(0.18f, 0.75f, 0.2f), Pivot = new Vector3(0, 0.75f, 0), Swing = -35 },
        new Part { Centre = new Vector3(-0.34f, 1.05f, 0), Size = new Vector3(0.14f, 0.6f, 0.16f), Pivot = new Vector3(0, 1.3f, 0), Swing = -25 },
        new Part { Centre = new Vector3(0.34f, 1.05f, 0), Size = new Vector3(0.14f, 0.6f, 0.16f), Pivot = new Vector3(0, 1.3f, 0), Swing = 25 },
        new Part { Centre = new Vector3(0.45f, 1.1f, 0.15f), Size = new Vector3(0.05f, 1.5f, 0.05f), Pivot = new Vector3(0, 1.3f, 0), Swing = 10 },
        new Part { Centre = new Vector3(-0.45f, 1.05f, 0.12f), Size = new Vector3(0.08f, 0.55f, 0.45f), Pivot = new Vector3(0, 1.3f, 0), Swing = -10 },
    };

    void Start()
    {
        var arguments = Environment.GetCommandLineArgs();
        var flag = Array.IndexOf(arguments, "-spike");
        if (flag >= 0 && flag + 1 < arguments.Length) _file = arguments[flag + 1];
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = _file == null ? 120 : -1;
        Application.runInBackground = true;
        Build();
    }

    // Boxes with each face cut in four (384 triangles), and a walk cycle baked per vertex and frame.
    void Build()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var parts = new List<int>();
        var triangles = new List<int>();
        for (var p = 0; p < Parts.Length; p++)
            foreach (var normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                var u = new Vector3(normal.y, normal.z, normal.x);
                var v = Vector3.Cross(normal, u);
                var first = vertices.Count;
                for (var j = 0; j <= 2; j++)
                for (var i = 0; i <= 2; i++)
                {
                    var corner = (normal + u * (i - 1) + v * (j - 1)) * 0.5f;
                    vertices.Add(Parts[p].Centre + Vector3.Scale(corner, Parts[p].Size));
                    normals.Add(normal);
                    parts.Add(p);
                }
                for (var j = 0; j < 2; j++)
                for (var i = 0; i < 2; i++)
                {
                    var a = first + j * 3 + i;
                    triangles.AddRange(new[] { a, a + 1, a + 4, a, a + 4, a + 3 });
                }
            }

        var positions = new Texture2D(vertices.Count, Frames, TextureFormat.RGBAFloat, false, true);
        var directions = new Texture2D(vertices.Count, Frames, TextureFormat.RGBAFloat, false, true);
        for (var f = 0; f < Frames; f++)
        {
            var wave = Mathf.Sin(f / (float)Frames * Mathf.PI * 2f);
            var bob = Vector3.up * (Mathf.Abs(wave) * 0.06f);
            for (var i = 0; i < vertices.Count; i++)
            {
                var part = Parts[parts[i]];
                var turn = Quaternion.Euler(part.Swing * wave, 0, 0);
                var position = part.Pivot + turn * (vertices[i] - part.Pivot) + bob;
                var normal = turn * normals[i];
                positions.SetPixel(i, f, new Color(position.x, position.y, position.z));
                directions.SetPixel(i, f, new Color(normal.x, normal.y, normal.z));
            }
        }
        positions.Apply(false);
        directions.Apply(false);

        _mesh = new Mesh { name = "Spike soldier" };
        _mesh.SetVertices(vertices);
        _mesh.SetNormals(normals);
        _mesh.SetTriangles(triangles, 0);
        _instance = new Material(_material);
        _instance.SetTexture("_Positions", positions);
        _instance.SetTexture("_Normals", directions);
        _instance.SetFloat("_FrameCount", Frames);
    }

    void Update()
    {
        var total = Counts[_stage];
        var columns = Mathf.CeilToInt(Mathf.Sqrt(total * 2));
        var parameters = new RenderParams(_instance)
        {
            shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
            receiveShadows = true,
        };
        var count = 0;
        for (var i = 0; i < total; i++)
        {
            var position = new Vector3((i % columns - columns * 0.5f) * 1.1f, 0, (i / columns - total / columns * 0.5f) * 1.4f);
            _batch[count++] = Matrix4x4.Translate(position);
            if (count < _batch.Length && i < total - 1) continue;
            Graphics.RenderMeshInstanced(parameters, _mesh, 0, _batch, count);
            count = 0;
        }
        if (_file != null) Measure(total);
    }

    void Measure(int total)
    {
        _elapsed += Time.unscaledDeltaTime;
        FrameTimingManager.CaptureFrameTimings();
        if (_elapsed < WarmUp) return;
        _frame.Add(Time.unscaledDeltaTime * 1000f);
        if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
        {
            _cpu.Add((float)_timing[0].cpuMainThreadFrameTime);
            _gpu.Add((float)_timing[0].gpuFrameTime);
        }
        if (_elapsed < WarmUp + Duration) return;

        _result += string.Format(CultureInfo.InvariantCulture,
            "instances={0} triangles_each={1} frame_ms_p95={2:0.000} cpu_ms_p95={3:0.000} gpu_ms_p95={4:0.000}\n",
            total, _mesh.triangles.Length / 3, P95(_frame), P95(_cpu), P95(_gpu));
        _frame.Clear();
        _cpu.Clear();
        _gpu.Clear();
        _elapsed = 0f;
        if (++_stage < Counts.Length) return;
        _stage = 0;
        File.WriteAllText(_file, _result);
        _file = null;
        Application.Quit();
    }

    static float P95(List<float> values)
    {
        if (values.Count == 0) return 0f;
        values.Sort();
        return values[Mathf.Clamp(Mathf.CeilToInt(values.Count * 0.95f) - 1, 0, values.Count - 1)];
    }
}

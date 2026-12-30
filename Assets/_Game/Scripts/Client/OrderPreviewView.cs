using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace RTS.Client
{
    /// <summary>Draws the order preview: a disc per soldier on the ground and an arrow per squad for facing.</summary>
    public sealed class OrderPreviewView : MonoBehaviour
    {
        const int BatchSize = 1023;
        const int DiscSegments = 12;
        const float DiscRadius = 0.35f;
        const float Height = 0.1f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [SerializeField] Material _material;

        readonly Matrix4x4[] _batch = new Matrix4x4[BatchSize];
        MaterialPropertyBlock _properties;
        Mesh _disc;
        Mesh _arrow;

        void Awake()
        {
            _properties = new MaterialPropertyBlock();

            var vertices = new Vector3[DiscSegments + 1];
            var triangles = new int[DiscSegments * 3];
            for (var i = 0; i < DiscSegments; i++)
            {
                var angle = i * Mathf.PI * 2f / DiscSegments;
                vertices[i + 1] = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * DiscRadius;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % DiscSegments + 1;
            }
            _disc = new Mesh { name = "Ghost marker", vertices = vertices, triangles = triangles };

            _arrow = new Mesh
            {
                name = "Facing arrow",
                vertices = new[]
                {
                    new Vector3(0f, 0f, 1.6f), new Vector3(1f, 0f, 0.2f), new Vector3(0.35f, 0f, 0.2f),
                    new Vector3(0.35f, 0f, -0.8f), new Vector3(-0.35f, 0f, -0.8f), new Vector3(-0.35f, 0f, 0.2f),
                    new Vector3(-1f, 0f, 0.2f),
                },
                triangles = new[] { 0, 1, 6, 2, 3, 4, 2, 4, 5 },
            };
        }

        public void Draw(IReadOnlyList<System.Numerics.Vector2> ghosts, IReadOnlyList<PreviewArrow> arrows,
            float alpha)
        {
            if (alpha <= 0f) return;
            var color = _material.GetColor(BaseColor);
            color.a *= alpha;
            _properties.SetColor(BaseColor, color);
            var parameters = new RenderParams(_material)
            {
                matProps = _properties,
                shadowCastingMode = ShadowCastingMode.Off,
            };

            var count = 0;
            for (var i = 0; i < ghosts.Count; i++)
            {
                _batch[count++] = Matrix4x4.Translate(new Vector3(ghosts[i].X, Height, ghosts[i].Y));
                if (count < BatchSize) continue;
                Graphics.RenderMeshInstanced(parameters, _disc, 0, _batch, count);
                count = 0;
            }
            if (count > 0) Graphics.RenderMeshInstanced(parameters, _disc, 0, _batch, count);

            count = 0;
            for (var i = 0; i < arrows.Count && count < BatchSize; i++)
                _batch[count++] = Matrix4x4.TRS(
                    new Vector3(arrows[i].Position.X, Height, arrows[i].Position.Y),
                    Quaternion.LookRotation(new Vector3(arrows[i].Direction.X, 0f, arrows[i].Direction.Y)),
                    Vector3.one);
            if (count > 0) Graphics.RenderMeshInstanced(parameters, _arrow, 0, _batch, count);
        }
    }
}

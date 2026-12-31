using RTS.Sim;
using UnityEngine;

namespace RTS.Content
{
    /// <summary>A hand-made map: a size and rectangles of blocked cells, counted from the south-west corner.</summary>
    [CreateAssetMenu(menuName = "RTS/Map")]
    public sealed class MapAsset : ScriptableObject
    {
        [System.Serializable]
        struct Zone
        {
            public Vector2 centre;
            public float radius;
        }

        [SerializeField] int _width = 128;
        [SerializeField] int _height = 128;
        [SerializeField] RectInt[] _blocked = System.Array.Empty<RectInt>();
        [Tooltip("Resource sites, in metres from the centre of the map.")]
        [SerializeField] Vector2[] _sites = System.Array.Empty<Vector2>();

        [Tooltip("Capturable zones: centre in metres from the centre of the map, and radius.")]
        [SerializeField] Zone[] _zones = System.Array.Empty<Zone>();

        public MapDefinition ToDefinition()
        {
            var cells = new bool[_width * _height];
            foreach (var rect in _blocked)
            {
                for (var y = Mathf.Max(0, rect.yMin); y < Mathf.Min(_height, rect.yMax); y++)
                for (var x = Mathf.Max(0, rect.xMin); x < Mathf.Min(_width, rect.xMax); x++)
                    cells[y * _width + x] = true;
            }
            return new MapDefinition(_width, _height, cells,
                System.Array.ConvertAll(_sites, site => new System.Numerics.Vector2(site.x, site.y)),
                System.Array.ConvertAll(_zones, zone => new ZoneDefinition(
                    new System.Numerics.Vector2(zone.centre.x, zone.centre.y), zone.radius)));
        }
    }
}

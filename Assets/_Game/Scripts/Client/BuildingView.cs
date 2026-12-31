using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>
    /// Buildings as blocks that rise while being built and fall to rubble when destroyed, the resource sites, the
    /// roads and wagons, the zones,
    /// and while something is being placed, the ghost and the range circles.
    /// </summary>
    public sealed class BuildingView : MonoBehaviour
    {
        const float RubbleHeight = 0.25f;
        const int CirclePoints = 64;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Allowed = new Color(0.3f, 0.85f, 0.35f);
        static readonly Color Refused = new Color(0.9f, 0.25f, 0.2f);

        [SerializeField] Material[] _playerMaterials;
        [SerializeField] Material _siteMaterial;

        readonly List<Transform> _blocks = new List<Transform>();
        readonly List<LineRenderer> _circles = new List<LineRenderer>();
        int _circlesUsed;
        bool _sitesDrawn;
        Transform _ghost;
        MaterialPropertyBlock _color;
        TradeView _trade;
        ZoneView _zones;

        public static float Height(BuildingType type) => type switch
        {
            BuildingType.Main => 5f,
            BuildingType.Outpost => 6f,
            BuildingType.Depot => 1.5f,
            _ => 3f,
        };

        /// <param name="alpha">How far the frame is from the last tick towards the next.</param>
        public void Draw(IWorldView world, float alpha)
        {
            if (!_sitesDrawn) DrawSites(world);
            _trade ??= new TradeView(transform, _playerMaterials, _siteMaterial);
            _trade.Draw(world, alpha);
            _zones ??= new ZoneView(transform, _playerMaterials, _siteMaterial);
            _zones.Draw(world);
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (i == _blocks.Count)
                    _blocks.Add(Block(_playerMaterials[building.Owner.Value % _playerMaterials.Length]));
                var height = building.Health > 0f
                    ? Mathf.Lerp(0.15f, 1f, building.BuildProgress) * Height(building.Type)
                    : RubbleHeight;
                // An outpost is a tower: narrower than its footprint.
                var width = building.Type == BuildingType.Outpost && building.Health > 0f
                    ? building.Size * 0.6f
                    : building.Size - 0.4f;
                Place(_blocks[i], building.Position, width, height);
            }
        }

        /// <summary>The footprint being placed; null hides it.</summary>
        public void Ghost(System.Numerics.Vector2? position, int size, bool allowed)
        {
            if (_ghost == null)
            {
                _ghost = Block(_playerMaterials[0]);
                _color = new MaterialPropertyBlock();
            }
            _ghost.gameObject.SetActive(position.HasValue);
            if (!position.HasValue) return;
            _color.SetColor(BaseColor, allowed ? Allowed : Refused);
            _ghost.GetComponent<Renderer>().SetPropertyBlock(_color);
            Place(_ghost, position.Value, size, 0.3f);
        }

        /// <summary>Hides all range circles; call <see cref="Range"/> again for those to show this frame.</summary>
        public void ClearRanges()
        {
            foreach (var circle in _circles) circle.gameObject.SetActive(false);
            _circlesUsed = 0;
        }

        public void Range(System.Numerics.Vector2 centre, float radius, PlayerId owner)
        {
            if (_circlesUsed == _circles.Count) _circles.Add(Line(transform, "Range", CirclePoints));
            var circle = _circles[_circlesUsed++];
            circle.gameObject.SetActive(true);
            circle.sharedMaterial = _playerMaterials[owner.Value % _playerMaterials.Length];
            Circle(circle, centre, radius, 0.1f);
        }

        internal static void Circle(LineRenderer line, System.Numerics.Vector2 centre, float radius, float height)
        {
            for (var i = 0; i < line.positionCount; i++)
            {
                var angle = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(centre.X + Mathf.Cos(angle) * radius, height,
                    centre.Y + Mathf.Sin(angle) * radius));
            }
        }

        // A square on the ground the size of a depot.
        void DrawSites(IWorldView world)
        {
            _sitesDrawn = true;
            for (var i = 0; i < world.SiteCount; i++)
            {
                var site = world.Site(i);
                var line = Line(transform, "Site", 4);
                line.sharedMaterial = _siteMaterial;
                for (var corner = 0; corner < 4; corner++)
                    line.SetPosition(corner, new Vector3(site.X + (corner is 1 or 2 ? 2f : -2f), 0.08f,
                        site.Y + (corner >= 2 ? 2f : -2f)));
            }
        }

        internal static LineRenderer Line(Transform parent, string name, int points)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            // The ribbon faces the holder's forward axis, so point that up to lay it on the ground.
            holder.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = holder.AddComponent<LineRenderer>();
            line.alignment = LineAlignment.TransformZ;
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = 0.35f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.positionCount = points;
            return line;
        }

        Transform Block(Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(block.GetComponent<Collider>());
            block.name = "Building";
            block.transform.SetParent(transform, false);
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block.transform;
        }

        static void Place(Transform block, System.Numerics.Vector2 position, float width, float height)
        {
            block.position = new Vector3(position.X, height * 0.5f, position.Y);
            block.localScale = new Vector3(width, height, width);
        }
    }
}

using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Buildings as blocks that rise while being built and fall to rubble when destroyed.</summary>
    public sealed class BuildingView : MonoBehaviour
    {
        const float RubbleHeight = 0.25f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color Allowed = new Color(0.3f, 0.85f, 0.35f);
        static readonly Color Refused = new Color(0.9f, 0.25f, 0.2f);

        [SerializeField] Material[] _playerMaterials;

        readonly List<Transform> _blocks = new List<Transform>();
        Transform _ghost;
        MaterialPropertyBlock _color;

        public static float Height(BuildingType type) => type == BuildingType.Main ? 5f : 3f;

        public void Draw(IWorldView world)
        {
            for (var i = 0; i < world.BuildingCount; i++)
            {
                var building = world.Building(i);
                if (i == _blocks.Count)
                    _blocks.Add(Block(_playerMaterials[building.Owner.Value % _playerMaterials.Length]));
                var height = building.Health > 0f
                    ? Mathf.Lerp(0.15f, 1f, building.BuildProgress) * Height(building.Type)
                    : RubbleHeight;
                Place(_blocks[i], building.Position, building.Size - 0.4f, height);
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

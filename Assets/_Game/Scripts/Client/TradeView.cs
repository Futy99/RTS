using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>Roads on the ground and the wagons on them, carrying a load on the way in.</summary>
    internal sealed class TradeView
    {
        const float RoadWidth = 1.5f;
        const float RoadHeight = 0.03f; // under site marks and range circles
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly Color RoadColour = new Color(0.42f, 0.32f, 0.2f);
        static readonly Color LoadColour = new Color(0.95f, 0.75f, 0.2f);

        sealed class Cart
        {
            public Transform Root;
            public GameObject Load;
            public Vector3 From, To;
        }

        readonly Transform _parent;
        readonly Material[] _playerMaterials;
        readonly Material _plain;
        readonly List<Cart> _carts = new List<Cart>();
        readonly List<bool> _paved = new List<bool>(); // per building: its road is drawn
        int _tick = -1;

        public TradeView(Transform parent, Material[] playerMaterials, Material plain)
        {
            _parent = parent;
            _playerMaterials = playerMaterials;
            _plain = plain;
        }

        /// <param name="alpha">How far the frame is from the last tick towards the next.</param>
        public void Draw(IWorldView world, float alpha)
        {
            for (var i = 0; i < world.BuildingCount; i++)
            {
                if (i == _paved.Count) _paved.Add(false);
                if (_paved[i] || world.RoadLength(i) < 2) continue;
                _paved[i] = true;
                Pave(world, i);
            }

            var ticked = world.Tick != _tick;
            _tick = world.Tick;
            for (var i = 0; i < world.WagonCount; i++)
            {
                var wagon = world.Wagon(i);
                var position = new Vector3(wagon.Position.X, 0f, wagon.Position.Y);
                if (i == _carts.Count) _carts.Add(Build(wagon.Owner, position));
                var cart = _carts[i];
                if (ticked)
                {
                    cart.From = cart.To;
                    cart.To = position;
                }
                cart.Root.gameObject.SetActive(wagon.Health > 0f);
                cart.Load.SetActive(!wagon.Returning);
                cart.Root.position = Vector3.Lerp(cart.From, cart.To, alpha);
                cart.Root.rotation = Quaternion.LookRotation(new Vector3(wagon.Facing.X, 0f, wagon.Facing.Y));
            }
        }

        void Pave(IWorldView world, int building)
        {
            var holder = new GameObject("Road");
            holder.transform.SetParent(_parent, false);
            // The ribbon faces the holder's forward axis, so point that up to lay it on the ground.
            holder.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var line = holder.AddComponent<LineRenderer>();
            line.alignment = LineAlignment.TransformZ;
            line.useWorldSpace = true;
            line.widthMultiplier = RoadWidth;
            line.numCornerVertices = 3;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.sharedMaterial = _plain;
            Tint(line, RoadColour);
            line.positionCount = world.RoadLength(building);
            for (var p = 0; p < line.positionCount; p++)
            {
                var point = world.RoadPoint(building, p);
                line.SetPosition(p, new Vector3(point.X, RoadHeight, point.Y));
            }
        }

        Cart Build(PlayerId owner, Vector3 position)
        {
            var root = new GameObject("Wagon").transform;
            root.SetParent(_parent, false);
            var material = _playerMaterials[owner.Value % _playerMaterials.Length];
            Block(root, material, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 0.7f, 2.2f));
            var load = Block(root, _plain, new Vector3(0f, 1.2f, -0.2f), new Vector3(1f, 0.55f, 1.3f));
            Tint(load.GetComponent<Renderer>(), LoadColour);
            return new Cart { Root = root, Load = load, From = position, To = position };
        }

        static GameObject Block(Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block;
        }

        static void Tint(Renderer renderer, Color colour)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, colour);
            renderer.SetPropertyBlock(block);
        }
    }
}

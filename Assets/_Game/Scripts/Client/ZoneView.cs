using System.Collections.Generic;
using RTS.Sim;
using UnityEngine;

namespace RTS.Client
{
    /// <summary>
    /// Zones as rings on the ground in their owner's colour, with an inner ring in the colour of whoever is
    /// capturing that grows to meet the edge.
    /// </summary>
    internal sealed class ZoneView
    {
        const int Points = 64;
        const float Height = 0.09f;

        sealed class Rings
        {
            public LineRenderer Edge, Progress;
        }

        readonly Transform _parent;
        readonly Material[] _playerMaterials;
        readonly Material _neutral;
        readonly List<Rings> _zones = new List<Rings>();

        public ZoneView(Transform parent, Material[] playerMaterials, Material neutral)
        {
            _parent = parent;
            _playerMaterials = playerMaterials;
            _neutral = neutral;
        }

        public void Draw(IWorldView world)
        {
            for (var i = 0; i < world.ZoneCount; i++)
            {
                var zone = world.Zone(i);
                if (i == _zones.Count)
                {
                    var rings = new Rings
                    {
                        Edge = BuildingView.Line(_parent, "Zone", Points),
                        Progress = BuildingView.Line(_parent, "Capture", Points),
                    };
                    rings.Edge.widthMultiplier = 0.7f;
                    BuildingView.Circle(rings.Edge, zone.Position, zone.Radius, Height);
                    _zones.Add(rings);
                }
                var view = _zones[i];
                view.Edge.sharedMaterial = zone.Owner < 0 ? _neutral : Of(zone.Owner);
                view.Progress.gameObject.SetActive(zone.Progress > 0f);
                if (zone.Progress <= 0f) continue;
                view.Progress.sharedMaterial = Of(zone.Capturer);
                BuildingView.Circle(view.Progress, zone.Position, zone.Radius * zone.Progress, Height);
            }
        }

        Material Of(int player) => _playerMaterials[player % _playerMaterials.Length];
    }
}

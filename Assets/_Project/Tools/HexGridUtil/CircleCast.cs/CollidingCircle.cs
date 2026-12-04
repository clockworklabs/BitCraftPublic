using UnityEngine;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft;

namespace HexGridUtil
{
    public class CollidingCircle : MonoBehaviour
    {
        [SerializeField]
        private FootprintMarker _footprintMarkerPrefab;

        [SerializeField]
        private GameObject _circleB;

        [SerializeField]
        bool _castToCircleB = true;

        private Dictionary<HexCoordinates, (FootprintMarker, bool)> Markers { get; set; } = new Dictionary<HexCoordinates, (FootprintMarker, bool)>();

        void Update()
        {
            var radius = transform.localScale.x / 2;

            var keys = new List<HexCoordinates>(Markers.Keys);
            foreach (var key in keys)
            {
                Markers[key] = (Markers[key].Item1, true /* mark as should delete */);
            }

            var collisions = _castToCircleB ? CircleCast.CalculateCastCollisions(transform.position, _circleB.transform.position, 0, radius) :
                CircleCast.CalculateCircleCollisions(transform.position, 0, radius);

            foreach (var coordinates in collisions)
            {
                if (Markers.ContainsKey(coordinates.Coordinates))
                {
                    Markers[coordinates.Coordinates] = (Markers[coordinates.Coordinates].Item1, false /* mark as should not delete */);
                }
                else
                {
                    var marker = Instantiate(_footprintMarkerPrefab);
                    marker.transform.position = coordinates.ToCenterPosition();
                    Markers[coordinates.Coordinates] = (marker, false /* mark as should not delete */);
                }
            }

            foreach (var key in keys)
            {
                // Delete all markers that are no longer in the collision
                if (Markers[key].Item2)
                {
                    Destroy(Markers[key].Item1.gameObject);
                    Markers.Remove(key);
                }
            }
        }

    }

}
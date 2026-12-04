using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

namespace HexGridUtil
{
    public class Grid : MonoBehaviour
    {
        public GameObject hexagon;
        public Plane plane;
        public static Grid Shared = null;

        void Awake()
        {
            Shared = this;
        }

        public virtual void Init(int width, int height)
        {
            for (var x = 0; x != width; ++x)
            {
                for (var z = 0; z != height; ++z)
                {
                    var coordinates = HexCoordinates.FromOffsetCoordinates(x, z, Dimensions.CurrentDimensionId);
                    var hexObject = Instantiate(hexagon);
                    var position = coordinates.ToCenterPosition(true);
                    position.y = -1f; // This is to ensure the footprint tiles are rendered on top of the grids. These will not affect the positions of 3D models of buildings, resources, etc.
                    hexObject.transform.position = position;
                    hexObject.transform.SetParent(transform, true);
                }
            }
            plane = new Plane(Vector3.up, Vector3.zero);
        }

        void Start()
        {
            Init(50, 50);
        }
    }

}
using Unity.Entities;
using UnityEngine;

namespace BitCraft
{
    public class DisableECSOnStart : MonoBehaviour
    {
        void Start()
        {
            var world = World.DefaultGameObjectInjectionWorld;
            if (world == null) return;

            //disable all systems
            foreach (var sys in world.Systems)
            {
                sys.Enabled = false;
            }

            //dispose world
            world.Dispose();
            World.DefaultGameObjectInjectionWorld = null;
        }
    }
}
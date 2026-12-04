using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    public class PointSourceEntity : MonoBehaviour
    {
        // This class currently exists as a marker for editor tools to find all entities with point source audio on them.

        /// <summary>Helps with organizing point source entities in the Audio Hub. E.g. "Trees" or "Trees/Saplings".</summary>
        public string Group;
    }
}
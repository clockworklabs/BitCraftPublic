using System;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public partial class ResourceClump
    {
        [Serializable]
        public struct Placement
        {
            [Required]
            public Resource resource;

            [HorizontalGroup, InlineProperty, HideLabel]
            public XZ xz;

            [HorizontalGroup]
            public int direction;

            public HexDirection hexDirection
            {
                get
                {
                    return (HexDirection) this.direction;
                }
                set
                {
                    this.direction = (int) value;
                }
            }

            public string GetListLabel()
            {
                return $"({xz.x},{xz.z}): {(resource != null ? resource.DisplayName : "NULL")}";
            }

            // Workaround for Error Cannot modify members of 'placement' because it is a 'foreach iteration variable'CS1654
            public void SetXZ(XZ newXZ)
            {
                this.xz = newXZ;
            }
        }
    }
}
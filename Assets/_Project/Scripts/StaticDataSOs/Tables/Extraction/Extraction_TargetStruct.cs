using System;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public partial class Extraction
    {
        [Serializable]
        public struct Target
#if ODIN_INSPECTOR
            : ISelfValidator
#endif
        {
            public enum Type
            {
                Resource,
                Cargo
            }

            [HorizontalGroup(width: 90), HideLabel]
            public Type type;

            [HorizontalGroup, ShowIf("type", Type.Resource), HideLabel]
            public Resource resource;

            [HorizontalGroup, ShowIf("type", Type.Cargo), HideLabel]
            public Cargo cargo;

            public override string ToString()
            {
                if (type == Type.Resource)
                {
                    return resource != null ? resource.DisplayName : "=== Null Resource ===";
                }
                if (type == Type.Cargo)
                {
                    return cargo != null ? cargo.DisplayName : "=== Null Cargo ===";
                }

                return "????";
            }

#if ODIN_INSPECTOR
            public void Validate(SelfValidationResult result)
            {
                if (type == Type.Resource && resource == null)
                {
                    result.AddError("Resource is required.");
                }

                if (type == Type.Cargo && cargo == null)
                {
                    result.AddError("Cargo is required.");
                }
            }
#endif
        }
    }
}
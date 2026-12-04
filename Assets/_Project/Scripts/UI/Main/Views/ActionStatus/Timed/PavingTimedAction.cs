using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class PavingTimedAction : RishElement<PavingTimedActionProps, PavingTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: "Paving",
                iconSpriteAddress: State.iconSpriteAddress,
                iconSize: IconSize.Square,
                tier: State.tier,
                startTimeMs: Props.startTimeMs,
                duration: Props.duration,
                skillId: State.skillId,
                targetEntityId: Props.targetEntityId);

            private void Setup()
            {
                string name, iconSpriteAddress;
                Tier tier;
                int skillId;

                if (PavingTileDesc.TryGet((int)Props.targetEntityId, out var pavingTileDesc))
                {
                    name = pavingTileDesc.Name;
                    iconSpriteAddress = pavingTileDesc.IconAddress;
                    tier = pavingTileDesc.Tier;
                    skillId = pavingTileDesc.ExperiencePerProgress.FirstOrDefault()?.SkillId ?? 0;
                }
                else
                {
                    throw new ArgumentException("PavingTileDesc not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetSkillId(skillId);
            }
        }

        [RishValueType]
        public struct PavingTimedActionProps
        {
            public ulong targetEntityId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct PavingTimedActionState
        {
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int skillId;
        }
    }
}
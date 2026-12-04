using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ActionStatus
    {
        public partial class PillarShapingTimedAction : RishElement<PillarShapingTimedActionProps, PillarShapingTimedActionState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TimedAction.Create(
                name: State.name,
                action: "Shaping",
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

                if (PillarShapingDesc.TryGet((int)Props.targetEntityId, out var pillarShapingDesc))
                {
                    name = pillarShapingDesc.Name;
                    iconSpriteAddress = pillarShapingDesc.IconAddress;
                    tier = pillarShapingDesc.Tier;
                    skillId = pillarShapingDesc.ExperiencePerProgress.FirstOrDefault()?.SkillId ?? 0;
                }
                else
                {
                    throw new ArgumentException("PillarShapingDesc not found");
                }

                SetName(name);
                SetIconSpriteAddress(iconSpriteAddress);
                SetTier(tier);
                SetSkillId(skillId);
            }
        }

        [RishValueType]
        public struct PillarShapingTimedActionProps
        {
            public ulong targetEntityId;
            public long startTimeMs;
            public float duration;
        }

        [RishValueType]
        public struct PillarShapingTimedActionState
        {
            public RishString name;
            public Tier tier;
            public RishString iconSpriteAddress;
            public int skillId;
        }
    }
}
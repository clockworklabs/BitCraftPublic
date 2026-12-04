using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class ProspectingTooltip : RishElement<ProspectingTooltipProps, ProspectingTooltipState>, IPropsListener<ProspectingTooltipProps>
    {
        void IPropsListener<ProspectingTooltipProps>.PropsDidChange(ProspectingTooltipProps? prev)
        {
            if (prev.HasValue && prev.Value.id == Props.id) return;

            SetupStaticData(SpacetimeService.conn.Db.ProspectingDesc.Id.Find(Props.id));
        }
        void IPropsListener<ProspectingTooltipProps>.PropsWillChange() { }

        protected override Element Render()
        {
            var biomes = new Children();
            foreach (var id in State.biomes)
            {
                var enumValue = (Biome)id;
                var biome = BiomeDesc.Get(enumValue);
                biomes.Add(P.Create(text: biome?.Name ?? enumValue.ToString()));
            }
            var levelRequirements = new RishList<EntityStat>();
            for (int i = 0, n = State.skillId.Count; i < n; i++)
            {
                var skillId = State.skillId[i];
                var level = State.skillLevelRequirement[i];
                if (skillId <= 0 || level <= 0) continue;
                levelRequirements.Add(EntityStat.LevelRequirement(skillId, level));
            }

            return EntityTooltip.Create(
                anchor: Props.anchor,
                content: Props.content,
                tooltip: Props.id > 0
                    ? VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H4.Create(className: "text-center", text: State.name),
                            VStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    State.description.IsEmpty
                                        ? Element.Null
                                        : P.Create(
                                            className: "text-center",
                                            text: State.description,
                                            enableRichText: true,
                                            parseEscapeSequences: true),
                                    levelRequirements.Count > 0 || biomes.Count > 0
                                        ? RTL.Create(size: RTL.Size.S400, details: RTLDetails.Complex())
                                        : Element.Null,
                                    levelRequirements.Count > 0
                                        ? EntityStats.Create(stats: levelRequirements)
                                        : Element.Null,
                                    biomes.Count > 0
                                        ? VStack.Create(
                                            gap: 1,
                                            children: new Children
                                            {
                                                HStack.Create(
                                                    className: "align-items-center",
                                                    gap: 1,
                                                    children: new Children
                                                    {
                                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                                        H6.Create(text: "Usable In"),
                                                        FlexibleRTL.Create(className: "flex-grow-1")
                                                    }),
                                                biomes
                                            })
                                        : Element.Null
                                })
                        })
                    : Element.Null);
        }

        private void SetupStaticData(ProspectingDesc desc)
        {
            if (desc == null)
            {
                ResetState();
                return;
            }

            SetName(desc.Name);
            SetDescription(desc.Description);

            var unlock = SpacetimeService.conn.Db.AbilityUnlockDesc.AbilityTypeEnum.Filter((int)AbilityTypeEnum.Prospecting).FirstOrDefault(unlock => unlock.AbilityData is AbilityType.Prospecting ability && ability.Prospecting_ == desc.Id);

            using (ManagedContext.New())
            {
                SetBiomes(desc.BiomeRequirements);
                var skillId = new RishList<int>();
                var levelRequirement = new RishList<int>();
                if (unlock != null)
                {
                    foreach (var requirement in unlock.LevelRequirements)
                    {
                        skillId.Add(requirement.SkillId);
                        levelRequirement.Add(requirement.Level);
                    }
                }
                SetSkillId(skillId);
                SetSkillLevelRequirement(levelRequirement);
            }
        }
    }

    [RishValueType]
    public struct ProspectingTooltipProps
    {
        public int id;
        public Element content;

        public TooltipAnchor? anchor;
    }

    [RishValueType]
    public struct ProspectingTooltipState
    {
        public RishString name;
        public RishString description;
        public RishList<int> skillId;
        public RishList<int> skillLevelRequirement;
        public RishList<int> biomes;
    }
}
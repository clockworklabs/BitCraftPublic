using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsSkillsTab : RishElement<AchievementsSkillsTabProps, AchievementsSkillsTabState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            if (Props.externalSkillId > 0)
            {
                Navigate(Props.externalSkillId);
            }
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (State.skillId == 0 || !SkillDesc.TryGet(State.skillId, out var skill))
            {
                var tiles = new Children();
                foreach (var tileSkill in SkillDesc.NonProfessionSkills)
                {
                    var tileSkillId = tileSkill.Id;
                    tiles.Add(SkillTile.Create(id: tileSkillId, action: Navigate));
                }

                return Grid.Create(
                    gap: 2,
                    alignment: Grid.Alignment.Left,
                    children: tiles);
            }

            var header = HStack.Create(
                className: "align-items-center",
                gap: 2,
                children: new Children
                {
                    SmallButton.Create(icon: BasicIcons.ChevronLeft, action: GoBack),
                    Icon.Create(size: 4, symbol: skill.IconAssetName),
                    H4.Create(className: "flex-grow-1", text: skill.Name)
                });

            return VStack.Create(
                className: "flex-grow-1",
                gap: 2,
                children: new Children
                {
                    header,
                    AchievementsList.Create(skillId: State.skillId)
                });
        }

        private void GoBack() => Navigate(0);

        private void Navigate(int id) => SetSkillId(id);
    }

    [RishValueType]
    public struct AchievementsSkillsTabProps
    {
        public int externalSkillId;
    }

    [RishValueType]
    public struct AchievementsSkillsTabState
    {
        public int skillId;
    }
}
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AchievementsModal
    {
        public partial class TotalPoints : RishElement<NoProps, TotalPointsState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate += OnAchievementsUpdate;

                Setup(KnowledgeAchievementState.Get(Player.LocalEntityId));
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeAchievementState.OnUpdate -= OnAchievementsUpdate;
            }

            protected override Element Render() => ComplexContainer.Create(
                className: new ClassName
                {
                    "achievements-total-points",
                    "position-absolute",
                    "bottom-0",
                    "left-0"
                },
                borderDetails: RTLDetails.Complex(),
                content: VStack.Create(
                    className: new ClassName
                    {
                        "p-5",
                        "text-center"
                    },
                    gap: 2,
                    children: new Children
                    {
                        H6.Create(text: "Achievement Points"),
                        HStack.Create(className: new ClassName {
                            "align-items-center",
                            "align-self-center"
                        }, gap: 2, children: new Children
                        {
                            Icon.Create(size: 3, symbol: BasicIcons.Chalice),
                            H3.Create(text: $"{State.points}")
                        })
                    }));



            private void OnAchievementsUpdate(EventContext dbEvent, KnowledgeAchievementState oldValue, KnowledgeAchievementState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                Setup(newValue);
            }

            private void Setup(KnowledgeAchievementState achievementsState)
            {
                var totalPoints = achievementsState != null ? achievementsState.GetTotalAchievementPoints() : 0;
                SetPoints(totalPoints);
            }
        }
        [RishValueType]
        public struct TotalPointsState
        {
            public int points;
        }
    }
}
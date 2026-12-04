using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesGeneralTab
    {
        public partial class MovementGroup : RishElement
        {
            protected override Element Render() => AbilitiesModal.Group.Create(
                title: "Movement",
                children: new Children
                {
                    //                    AbilitiesModal.AbilityItem.Create(),
                    //                    AbilitiesModal.AbilityItem.Create()
                });
        }
    }
}
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        private partial class ClaimBordersToggleButton : RishElement<NoProps, ToggleClaimBordersButtonState>
        {
            protected override Element Render() => Button.Create(
                tooltip: "Toggle Claim Borders",
                action: Sappy.ToggleClaimsBorders,
                icon: BasicIcons.Borders,
                active: State.showingBorders,
                tooltipAnchor: TooltipAnchor.RightMiddle);

            [SapTarget]
            private void ToggleClaimsBorders()
            {
                if (State.showingBorders)
                {
                    BorderRenderer.DecrementAllBordersVisibilityCounter();
                    UIState.ShowBannerNotification("Claim Border Visual: OFF", NotificationSeverity.Info);
                }
                else
                {
                    BorderRenderer.IncrementAllBordersVisibilityCounter();
                    UIState.ShowBannerNotification("Claim Border Visual: ON", NotificationSeverity.Info);
                }

                SetShowingBorders(!State.showingBorders);
                UserPrefs.ShowingClaimsBorders = State.showingBorders;
            }
        }

        [RishValueType]
        public struct ToggleClaimBordersButtonState
        {
            public bool showingBorders;

            [Default]
            private static ToggleClaimBordersButtonState Default => new()
            {
                showingBorders = UserPrefs.ShowingClaimsBorders
            };
        }
    }
}
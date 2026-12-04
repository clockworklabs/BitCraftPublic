using Motion;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HealthProgressBar : RishElement<HealthProgressBarProps, HealthProgressBarState>, IPropsListener
    {
        private TweenAnimationId<float> _timerId;

        public void PropsDidChange()
        {
            _timerId.Stop();
            SetImmunityTimeLeft(0f);
            SetOverrideColor(null);
            if (Props.entityId != 0)
            {
                SetupCombatImmunityTimer();
            }
        }

        public void PropsWillChange()
        {
            _timerId.Stop();
        }

        protected override Element Render() => EffortProgressBar.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            context: Props.context,
            value: Props.value,
            total: Props.total,
            invertedFill: Props.invertedFill,
            color: State.overrideColor ?? ProgressBar.Color.Green,
            hideLabel: Props.hideLabel);

        private void SetupCombatImmunityTimer()
        {
            var immunity = SpacetimeService.conn.Db.CombatImmunityState.EntityId.Find(Props.entityId);
            if (immunity != null)
            {
                if (immunity.CrumbTrailEntityId.HasValue)
                {
                    if (immunity.CrumbTrailEntityId.Value !=
                        SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId)?.CrumbTrailEntityId)
                    {
                        SetOverrideColor(ProgressBar.Color.Gray);
                        return;
                    }
                }

                var immunityTimeLeft = (immunity.ImmunityEndTimestamp.MicrosecondsSinceUnixEpoch / 1000 - ServerTime.CurrentTime) / 1000f;
                if (immunityTimeLeft > 0f)
                {
                    SetImmunityTimeLeft(immunityTimeLeft);
                    SetOverrideColor(ProgressBar.Color.Gray);
                    _timerId = DoMotion.Tween(
                        () => State.immunityTimeLeft,
                        SetImmunityTimeLeft,
                        0f,
                        immunityTimeLeft,
                        Ease.Linear).OnComplete(() => SetOverrideColor(null));
                }
            }
        }
    }

    [RishValueType]
    public struct HealthProgressBarState
    {
        public ProgressBar.Color? overrideColor;
        public float immunityTimeLeft;
    }

    [RishValueType]
    public struct HealthProgressBarProps
    {
        /// <summary>
        /// ProgressBar is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public int value;
        public int total;

        public bool invertedFill;
        public ulong entityId;
        public bool hideLabel;
    }
}
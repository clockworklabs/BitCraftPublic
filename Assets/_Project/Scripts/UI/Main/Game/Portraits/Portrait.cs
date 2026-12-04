using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Portrait : RishElement<PortraitProps, PortraitState>, IMountingListener
    {
        public enum Type
        {
            Self,
            ClaimMember,
            NonClaimMember,
            Pvp,
            Traveler
        }

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.UITheme.ValueChanged += SappyState.SetTheme;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.UITheme.ValueChanged -= SappyState.SetTheme;
        }

        protected override Element Render()
        {
            var isTraveler = Props.type is Type.Traveler;

            var portraitClassName = new ClassName { "portrait", "position-absolute" };

            return Image.Create(
                attributes: Props.attributes + new ClassName
                {
                    "portrait-container",
                    "justify-content-center",
                    "align-items-center",
                    "overflow-hidden"
                },
                spriteAddress: Props.type switch
                {
                    Type.Self => State.isInDarkMode ? "UI/portraits-player-frame-self-dark" : "UI/portraits-player-frame-self-light",
                    Type.ClaimMember => State.isInDarkMode ? "UI/portraits-player-frame-claimmember-dark" : "UI/portraits-player-frame-claimmember-light",
                    Type.NonClaimMember => State.isInDarkMode ? "UI/portraits-player-frame-nonclaimmember-dark" : "UI/portraits-player-frame-nonclaimmember-light",
                    Type.Pvp => State.isInDarkMode ? "UI/portraits-player-frame-pvp-dark" : "UI/portraits-player-frame-pvp-light",
                    Type.Traveler => State.isInDarkMode ? "UI/portraits-traveler-frame-dark" : "UI/portraits-traveler-frame-light"
                },
                children: new Children
                {
                    Image.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            Props.type switch
                            {
                                Type.Self => new ClassName { "tint-sand--2", "dm-tint-gold--2" },
                                Type.ClaimMember => new ClassName { "tint-green--2", "dm-tint-mint--2" },
                                Type.NonClaimMember => new ClassName { "tint-sea--2", "dm-tint-azure--2" },
                                Type.Pvp => new ClassName { "tint-red--2", "dm-tint-maroon--2" },
                                Type.Traveler => new ClassName { "tint-epic--2", "dm-tint-epic--2" }
                            }
                        },
                        spriteAddress: isTraveler ? "UI/portraits-traveler-fill" : "UI/portraits-player-fill"),
                    isTraveler
                        ? Image.Create(
                            className: portraitClassName,
                            spriteAddress: NpcDesc.TryGet(Props.npcType, out _) ? $"GeneratedIcons/Other/Travelers/{Props.npcType}" : null)
                        : PortraitImage.Create(
                            className: portraitClassName,
                            entityId: Props.playerEntityId)
                });
        }
    }

    [RishValueType]
    public struct PortraitProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Portrait.Type type;
        public ulong playerEntityId;
        public NpcType npcType;
    }

    [RishValueType]
    public struct PortraitState
    {
        [DefaultCode("BitCraft.UserPrefs.UITheme.Value")]
        public UserPrefs.UIThemeOption theme;
        
        public bool isInDarkMode => theme == UserPrefs.UIThemeOption.Dark;
    }
}
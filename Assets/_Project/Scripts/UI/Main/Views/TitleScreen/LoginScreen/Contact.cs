using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class Contact : RishElement
        {
            private readonly string discordJoinLink = "https://discord.gg/bitcraft";
            private readonly string email = "support@bitcraftonline.com";
            private readonly string channelName = "#closed-alpha-help";

            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children
                {
                    H4.Create(
                        className: "text-sand",
                        text: "Contact"),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/announcements-divider"),
                    VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            P.Create(
                                className: "text-paper",
                                text: $"If you run into any problems please create a support ticket on the account page of <b>bitcraftonline.com</b> or send an email to <b>{{0}}</b>.|~{email}",
                                enableRichText: true),
                            SmallButton.Create(
                                type: SmallButton.Type.Primary,
                                label: "Join Our Discord",
                                action: OnJoinDiscordButtonClicked)
                        })
                });

            private void OnJoinDiscordButtonClicked() => UnityEngine.Application.OpenURL(discordJoinLink);
        }
    }
}
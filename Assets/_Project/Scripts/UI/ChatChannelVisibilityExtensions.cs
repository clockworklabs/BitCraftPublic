using BitCraft.Global;

namespace BitCraft.UI.Randy
{
    public static class ChatChannelVisibilityExtensions
    {
        public static string GetName(this ChatChannelVisibility permission) => permission switch
        {
            ChatChannelVisibility.Unlisted => "Unlisted",
            ChatChannelVisibility.Controlled => "Controlled",
            ChatChannelVisibility.Public => "Public"
        };
    }
}
using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ChatLanguageContext : RishElement<ChatLanguageContextProps, ChatLanguageContextState>, IMountingListener
    {

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.ChatLanguage.ValueSaved += Sappy.Language_OnValueSaved;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.ChatLanguage.ValueSaved -= Sappy.Language_OnValueSaved;
        }

        protected override Element Render() => LanguageContext.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            skipChatOnly: false,
            languageHashCode: State.languageHashCode,
            children: Props.children);

        [SapTarget]
        private void Language_OnValueSaved(Language value) => SetLanguageHashCode(value.HashCode);
    }

    [RishValueType]
    public struct ChatLanguageContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }

    [RishValueType]
    public struct ChatLanguageContextState
    {
        public int languageHashCode;

        [Default]
        private static ChatLanguageContextState Default => new()
        {
            languageHashCode = UserPrefs.ChatLanguage.Value.HashCode
        };
    }
}
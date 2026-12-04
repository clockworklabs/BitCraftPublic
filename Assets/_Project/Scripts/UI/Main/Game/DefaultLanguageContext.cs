using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class DefaultLanguageContext : RishElement<DefaultLanguageContextProps, DefaultLanguageContextState>, IMountingListener
    {

        void IMountingListener.ElementDidMount()
        {
            UserPrefs.Language.ValueSaved += Sappy.Language_OnValueSaved;
        }
        void IMountingListener.ElementWillUnmount()
        {
            UserPrefs.Language.ValueSaved -= Sappy.Language_OnValueSaved;
        }

        protected override Element Render() => LanguageContext.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            skipChatOnly: true,
            languageHashCode: State.languageHashCode,
            children: Props.children);

        [SapTarget]
        private void Language_OnValueSaved(Language value) => SetLanguageHashCode(value.HashCode);
    }

    [RishValueType]
    public struct DefaultLanguageContextProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Children children;
    }

    [RishValueType]
    public struct DefaultLanguageContextState
    {
        public int languageHashCode;

        [Default]
        private static DefaultLanguageContextState Default => new()
        {
            languageHashCode = UserPrefs.Language.Value.HashCode
        };
    }
}
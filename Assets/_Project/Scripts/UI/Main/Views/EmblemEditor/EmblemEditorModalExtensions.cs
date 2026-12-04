using System;

namespace BitCraft.UI.Randy
{
    public static class EmblemEditorModalExtensions
    {
        public static string GetTitle(this EmblemEditorModal.Tab tab) => tab switch
        {
            EmblemEditorModal.Tab.Icon => "Icon",
            EmblemEditorModal.Tab.Shape => "Shape",
            EmblemEditorModal.Tab.Color1 => "Color 1",
            EmblemEditorModal.Tab.Color2 => "Color 2",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
    }
}
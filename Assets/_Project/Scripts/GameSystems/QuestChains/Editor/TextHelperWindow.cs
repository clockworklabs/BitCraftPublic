#if ODIN_INSPECTOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.StaticData;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class TextHelperWindow : OdinEditorWindow
    {
        [SerializeField, ListElementInlineButton(nameof(CopyWildcard), "", Icon = SdfIconType.Clipboard),
         ListDrawerSettings(IsReadOnly = true)]
        private List<string> wildcards;

        [SerializeField, InlineButton(nameof(CopyItemNameWildcard), "", Icon = SdfIconType.Clipboard),
         FoldoutGroup("Wildcard Functions"), InlineButton(nameof(CopyItemHyperlink), "", Icon = SdfIconType.Link)]
        private Item itemName;

        [SerializeField, InlineButton(nameof(CopyBuildingNameWildcard), "", Icon = SdfIconType.Clipboard),
         FoldoutGroup("Wildcard Functions"), InlineButton(nameof(CopyBuildingHyperlink), "", Icon = SdfIconType.Link)]
        private Building buildingName;

        [SerializeField, InlineButton(nameof(CopyCargoNameWildcard), "", Icon = SdfIconType.Clipboard),
         FoldoutGroup("Wildcard Functions"), InlineButton(nameof(CopyCargoHyperlink), "", Icon = SdfIconType.Link)]
        private Cargo cargoName;

        [SerializeField, InlineButton(nameof(CopyResourceNameWildcard), "", Icon = SdfIconType.Clipboard),
         FoldoutGroup("Wildcard Functions"), InlineButton(nameof(CopyResourceHyperlink), "", Icon = SdfIconType.Link)]
        private Resource resourceName;

        [SerializeField, InlineButton(nameof(CopyTextHighlight), SdfIconType.Clipboard, "")]
        private string textHighlight = "Highlight this text!";

        [SerializeField, ValueDropdown(nameof(GetAllTextSpriteNames)),
         InlineButton(nameof(CopySprite), SdfIconType.Clipboard, "")]
        private string textSprite;

        public static void Open()
        {
            GetWindow<TextHelperWindow>().Show();
        }

        protected override void Initialize()
        {
            base.Initialize();
            TextWildcards.Init();
            wildcards = TextWildcards.Wildcards.Keys.ToList();
        }

        private void CopyWildcard(string element)
        {
            GUIUtility.systemCopyBuffer = element;
        }

        private void CopyItemNameWildcard(Item element)
        {
            GUIUtility.systemCopyBuffer = $"{{ItemName({element.id})}}";
        }

        private void CopyItemHyperlink(Item element)
        {
            GUIUtility.systemCopyBuffer = $"<style=highlight>(item={element.id})</style>";
        }

        private void CopyBuildingNameWildcard(Building element)
        {
            GUIUtility.systemCopyBuffer = $"{{BuildingName({element.id})}}";
        }

        private void CopyBuildingHyperlink(Building element)
        {
            GUIUtility.systemCopyBuffer = $"<style=highlight>(build={element.id})</style>";
        }

        private void CopyCargoNameWildcard(Cargo element)
        {
            GUIUtility.systemCopyBuffer = $"{{CargoName({element.id})}}";
        }

        private void CopyCargoHyperlink(Cargo element)
        {
            GUIUtility.systemCopyBuffer = $"<style=highlight>(cargo={element.id})</style>";
        }

        private void CopyResourceNameWildcard(Resource element)
        {
            GUIUtility.systemCopyBuffer = $"{{ResourceName({element.id})}}";
        }

        private void CopyResourceHyperlink(Resource element)
        {
            GUIUtility.systemCopyBuffer = $"<style=highlight>(res={element.id})</style>";
        }

        private void CopyTextHighlight()
        {
            GUIUtility.systemCopyBuffer = $"<style=highlight>{textHighlight}</style>";
        }

        private IEnumerable GetAllTextSpriteNames()
        {
            var iconConsts = new[] { typeof(BasicIcons), typeof(SimplifiedIcons) };

            return iconConsts.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(fi =>
                {
                    if (!fi.IsLiteral || fi.IsInitOnly) return false;
                    var value = fi.GetValue(null);
                    if (value == null) return false;
                    var stringValue = (string)value;
                    return !string.IsNullOrWhiteSpace(stringValue);
                })
                .Select(f =>
                {
                    var value = f.GetValue(null);
                    return new ValueDropdownItem($"[{value}] {f.Name}", value);
                }));
        }

        private void CopySprite()
        {
            GUIUtility.systemCopyBuffer = $"<style=inline-icon-2>{textSprite}</style>";
        }
    }
}
#endif
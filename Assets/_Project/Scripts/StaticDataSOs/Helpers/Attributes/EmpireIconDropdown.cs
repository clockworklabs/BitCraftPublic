using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.StaticData
{
    /// <summary>
    /// Makes a char field into a dropdown for an icon in BitCraft's icon font.
    /// </summary>
    [IncludeMyAttributes]
    [ValueDropdown("@BitCraft.StaticData.EmpireIconDropdown.GetIcons()")]
    public class EmpireIconDropdown : Attribute
    {
#if UNITY_EDITOR
        // TODO: Investigate whether we can use a OdinAttributeDrawer to draw the textmeshpro glyph next to this dropdown.
        private static IEnumerable<ValueDropdownItem> GetIcons()
        {
            var iconConsts = new[] { typeof(EmpireIcons)};
            
            return iconConsts.SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
            .Where(fi => fi.IsLiteral && !fi.IsInitOnly)
            .Select(f => new ValueDropdownItem(f.Name, f.GetValue(null).ToString().ElementAtOrDefault(0))));
        }
#endif
    }
}
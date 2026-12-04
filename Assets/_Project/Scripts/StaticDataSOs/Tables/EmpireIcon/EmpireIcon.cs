using System;
using System.Collections.Generic;
using System.Reflection;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;

namespace BitCraft.StaticData
{
    public class EmpireIcon : StaticDataScriptableObject<EmpireIconDesc>
    {
        public enum Type { Icon, Shape }

        [StaticDataFilterable]
        public Type type;

        [EmpireIconDropdown, Required]
        public char icon;

        public override string DisplayName => GetIconNameFromChar(icon);

        protected override EmpireIconDesc ToSats()
        {
            return new EmpireIconDesc
            {
                Id = id,
                IconUnicode = icon != default ? StaticDataHelper.CharToUnicode(icon) : "",
                IsShape = type == Type.Shape
            };
        }

        public override Action<List<EmpireIconDesc>> GetUploadReducer()
        {
            return SpacetimeService.conn.Reducers.ImportEmpireIconDesc;
        }

        public override string GetStageReducer()
        {
            return "stage_empire_icon_desc";
        }

        public override object GetPrimaryKey(EmpireIconDesc sat)
        {
            return sat.Id;
        }

        private static string GetIconNameFromChar(char iconChar)
        {
            foreach (var field in typeof(EmpireIcons).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
            {
                if (!field.IsLiteral || field.IsInitOnly)
                {
                    continue;
                }

                var value = field.GetValue(null)?.ToString();
                if (!string.IsNullOrEmpty(value) && value[0] == iconChar)
                {
                    return field.Name;
                }
            }

            return string.Empty;
        }

    }
}
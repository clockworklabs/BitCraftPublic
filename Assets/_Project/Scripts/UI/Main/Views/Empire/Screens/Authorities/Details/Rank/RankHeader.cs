using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RankHeader : RishElement<RankHeaderProps>
        {
            protected override Element Render() => Div.Create(
                children: new Children
                {
                    RankBadge.Create(Props.rank),
                    Props.isEditable
                        ? TextInput.Create(
                            className: new ClassName
                            {
                                "empire-authorities-editable-rank",
                                "align-self-center"
                            },
                            value: Props.title,
                            alignment: TextAlignment.Center,
                            onChange: OnTextInputChanged
                        )
                        : H3.Create(
                            className: new ClassName
                            {
                                "align-self-center",
                                "text-middle-center"
                            },
                            text: Props.title, skipI18N: true)
                });

            private void OnTextInputChanged(string value) => Props.changeAction?.Invoke(value);
        }

        [RishValueType]
        public struct RankHeaderProps
        {
            public byte rank;
            public RishString title;
            public bool isEditable;

            [IgnoreComparison]
            public Action<string> changeAction;
        }
    }
}
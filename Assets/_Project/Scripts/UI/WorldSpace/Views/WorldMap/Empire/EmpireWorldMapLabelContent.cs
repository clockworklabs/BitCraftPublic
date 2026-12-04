using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.InputSystem;
using StyleRotate = RishUI.StyleRotate;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Content : RishElement<ContentProps>
    {
        protected override Element Render()
        {
            var primaryColor = EmpireColorDesc.Get(Props.primaryColorId).Color1;
            var secondaryColor = EmpireColorDesc.Get(Props.secondaryColorId).Color1;

            var label = Div.Create(
                style: new Style
                {
                    opacity = Props.opacity,
                    rotate = new StyleRotate(-Props.rotation),
                    scale = new StyleScale(new Vector3(Props.fontSize * Props.scale, Props.fontSize * Props.scale, 1))
                },
                children: new Children
                {
                    H1.Create(
                        className: new ClassName { "pointer-detection", "position-absolute", "translate-middle" },
                        text: Props.empireName,
                        style: new Style { color = primaryColor, },
                        showOutline: true,
                        outlineStyle: new Style { color = secondaryColor })
                });

            return AbstractButton.Create(
                normal: label,
                buttons: AbstractButton.AllowedButtons.Right,
                action: Sappy.DoAction);
        }

        [SapTarget]
        private void DoAction()
        {
            var mousePosition = Mouse.current.position.ReadValue();
            var contextPosition = new Vector3(mousePosition.x, Screen.height - mousePosition.y, 0);
            UIState.ShowWorldContextMenu(contextPosition, new List<ContextualEntry>()
            {
                new()
                {
                    label = "Report Empire Name",
                    action = () =>
                    {
                        using (ManagedContext.New())
                        {
                            CameraController.Instance.ToggleMap();
                            UIState.ShowTakeover(new PlayerReport.Takeover
                            {
                                entityId = Props.empireEntityId,
                                message = Props.empireName,
                                reportContextTypeCode = ReportContextTypeCode.EmpireName
                            });
                        }
                    }
                }
            }, null);
        }
    }

    [RishValueType]
    public struct ContentProps
    {
        public RishString empireName;
        public ulong empireEntityId;
        public int primaryColorId;
        public int secondaryColorId;
        public float rotation;
        public float scale;
        public float opacity;

        public float textStrokeWidth;
        public float fontSize;
        public float fontSpacing;
    }

}
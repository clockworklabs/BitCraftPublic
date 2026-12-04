using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ServerPicker : RishElement<ServerPickerProps, ServerPickerState>, IMountingListener
        {
            private const float OptionHeight = 140; // Keep in sync with .server-picker-menu in title-screen.uss

            void IMountingListener.ElementDidMount()
            {
                Config.OnActiveServerChanged += OnActiveServerChanged;
                SetupOptions();
            }

            void IMountingListener.ElementWillUnmount()
            {
                Config.OnActiveServerChanged -= OnActiveServerChanged;
            }

            protected override Element Render() => State.options.Count > 1
                ? VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(
                            className: "text-sand",
                            text: "World"),
                        Div.Create(
                            className: "px-4",
                            children: Dropdown.Create(
                                className: "server-picker-dropdown",
                                menuClassName: "server-picker-menu",
                                optionHeight: OptionHeight,
                                options: State.options,
                                index: State.index,
                                action: OnIndexChanged))
                    })
                : Element.Null;

            private void SetupOptions()
            {
                using (ManagedContext.New())
                {
                    var options = new RishList<DropdownOption>();
                    foreach (var server in Config.Servers)
                    {
                        options.Add(new DropdownOption
                        {
                            label = server.DisplayName,
                            skipI18n = true,
                            description = server.Subtitle,
                            tag = server.IsNew ? "New" : null
                        });
                    }

                    SetOptions(options);
                }

                SetIndex(Config.ActiveServerIndex);
            }

            private void OnActiveServerChanged() => SetIndex(Config.ActiveServerIndex);

            private void OnIndexChanged(int index)
            {
                if (index == Config.ActiveServerIndex)
                {
                    return;
                }

                if (!Config.Servers[index].IsLegacy || Props.overlayAction == null)
                {
                    Config.SelectServer(index);
                    return;
                }

                var newWorldIndex = -1;
                for (var i = 0; i < Config.Servers.Count; i++)
                {
                    if (Config.Servers[i].IsNew)
                    {
                        newWorldIndex = i;
                        break;
                    }
                }

                using (ManagedContext.New())
                {
                    Props.overlayAction(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = LegacyWorldOverlay.Create(
                            confirmAction: () => SelectAndHideOverlay(index),
                            newWorldAction: newWorldIndex >= 0 ? () => SelectAndHideOverlay(newWorldIndex) : null)
                    });
                }
            }

            private void SelectAndHideOverlay(int index)
            {
                Config.SelectServer(index);
                Props.overlayAction?.Invoke(default);
            }
        }

        [RishValueType]
        public struct ServerPickerProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct ServerPickerState
        {
            public RishList<DropdownOption> options;
            public int index;
        }
    }
}
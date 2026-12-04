using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab : RishElement<CharacterEquipmentTabProps, CharacterEquipmentTabState>, IMountingListener, IPropsListener
    {
        private static bool Mounted { get; set; }
        private static int _inspectingPresetIndex;
        public static int InspectingPresetIndex
        {
            get => Mounted ? _inspectingPresetIndex : -1;
            set => _inspectingPresetIndex = value;
        }

        void IMountingListener.ElementDidMount()
        {
            Mounted = true;
            SpacetimeService.conn.Db.EquipmentPresetState.OnInsert += EquipmentPresetState_OnInsert;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            Mounted = false;
            SpacetimeService.conn.Db.EquipmentPresetState.OnInsert -= EquipmentPresetState_OnInsert;
            SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            InitialSetup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => RTLSquare.Create(
            className: new ClassName
            {
                "flex-grow-1",
                "themed",
                "tint-wine--10",
                "px-4",
                "pb-4",
                "overflow-hidden"
            },
            details: 1,
            children: VStack.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            Image.Create(
                                className: new ClassName
                                {
                                    "equipment-top-rtls",
                                    "position-absolute",
                                    "themed",
                                    "tint-wine--10"
                                },
                                spriteAddress: "UI/character-equipment-top-rtls"),
                            PresetPreviews.Create(
                                entityId: Props.entityId,
                                index: State.presetIndex,
                                count: State.presetsCount,
                                equippedIndex: State.equippedPresetIndex),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "equipment-weapon-and-power-source",
                                    "position-absolute",
                                    "justify-content-between",
                                    "pointer-ignore"
                                },
                                children: new Children
                                {
                                    WeaponPocket.Create(entityId: Props.entityId),
                                    EquipmentPocket.Create(key: 1, entityId: Props.entityId, presetIndex: 0, slot: EquipmentSlotType.HeadArtifact)
                                }),
                        }),
                    HStack.Create(
                        className: new ClassName
                        {
                            "align-items-end",
                            State.presetsCount > 0
                                ? "justify-content-between"
                                : "justify-content-end"
                        },
                        children: new Children
                        {
                            State.presetsCount > 0
                                ? new Children
                                {
                                    SmallButton.Create(
                                        action: Sappy.ActivatePreset,
                                        label: "Equip Preset",
                                        disabled: State.equippedPresetIndex == State.presetIndex),
                                    PresetButtons.Create(
                                        equippedIndex: State.equippedPresetIndex,
                                        count: State.presetsCount,
                                        index: State.presetIndex,
                                        onToggle: Sappy.SetPresetIndex),
                                }
                                : Element.Null,
                            SmallButton.Create(
                                action: SappyGroup.ViewCloset,
                                label: "View Closet",
                                type: SmallButton.Type.Secondary),
                        })
                }));

        [SapTarget]
        private void ActivatePreset() => SpacetimeService.conn.Reducers.EquipmentPresetActivate(State.presetIndex);

        [SapTarget]
        private static void ViewCloset() => UIState.Open(ModalType.Vault, new VaultModalProps { initialTab = VaultModal.Tab.Closet });

        private void EquipmentPresetState_OnInsert(EventContext context, EquipmentPresetState row)
        {
            if (row.PlayerEntityId != Props.entityId) return;

            SetPresetsCount(State.presetsCount + 1);
        }
        private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
        {
            if (newRow.PlayerEntityId != Props.entityId || oldRow.Active == newRow.Active) return;

            if (newRow.Active)
            {
                SetEquippedPresetIndex(newRow.Index);
            }
            else if (State.equippedPresetIndex == oldRow.Index)
            {
                SetEquippedPresetIndex(0);
            }
        }

        private void InitialSetup()
        {
            var presetStates = SpacetimeService.conn.Db.EquipmentPresetState.PlayerEntityId.Filter(Props.entityId).ToArray();
            SetPresetsCount(presetStates.Length);
            var equippedIndex = presetStates.FirstOrDefault(p => p.Active)?.Index ?? 0;
            SetPresetIndex(equippedIndex);
            SetEquippedPresetIndex(equippedIndex);
        }

        [SapTarget]
        private void SetPresetIndex(int value)
        {
            RishSetPresetIndex(value);
            InspectingPresetIndex = value;
        }
    }

    [RishValueType]
    public struct CharacterEquipmentTabProps
    {
        public ulong entityId;
    }

    [RishValueType]
    public struct CharacterEquipmentTabState
    {
        public int equippedPresetIndex;
        public int presetIndex;
        public int presetsCount;
    }
}
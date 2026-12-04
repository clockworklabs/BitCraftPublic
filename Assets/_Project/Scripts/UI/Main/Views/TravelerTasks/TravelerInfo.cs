using System;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TravelerTasksModal
    {
        public partial class TravelerInfo : RishElement<TravelerInfoProps, TravelerInfoState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                TrackingState.OnTracking.Add(Sappy.OnTracking);
            }

            void IMountingListener.ElementWillUnmount()
            {
                TrackingState.OnTracking.Remove(Sappy.OnTracking);
            }

            void IPropsListener.PropsDidChange()
            {
                SetupStaticData();
                OnTracking(TrackingState.EntityId);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Div.Create(
                children: new Children
                {
                    ComplexContainer.Create(
                        className: new ClassName
                        {
                            "align-items-end",
                            "mt-n4",
                            "p-6"
                        },
                        borderDetails: RTLDetails.Complex(),
                        content: VStack.Create(
                            className: new ClassName
                            {
                                "traveler-info",
                                "justify-content-center"
                            },
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        H3.Create(text: State.name),
                                        FlexibleRTL.Create(className: "flex-grow-1"),
                                    }),
                                VStack.Create(
                                    gap: 1,
                                    children: new Children
                                    {
                                        SecondaryProfession.Create(id: State.skillId),
                                        SmallButton.Create(
                                            action: Track,
                                            icon: BasicIcons.Track,
                                            type: SmallButton.Type.Secondary,
                                            label: "Locate on map",
                                            defaultVisualState: State.tracking ? SmallButton.VisualState.Pressed : SmallButton.VisualState.Normal),
                                    })
                            })),
                    Image.Create(
                        className: new ClassName
                        {
                            "traveler-tasks-portrait",
                            "position-absolute",
                            "bottom-0",
                            "left-0",
                            "ml-5"
                        },
                        spriteAddress: State.portraitSpriteAddress)
                });

            private void Track() => TrackingState.Toggle(Props.closestTravelerEntityId);
            private void OnTraveler(NpcType value) => Props.onTraveler?.Invoke(value);

            private void SetupStaticData()
            {
                var desc = NpcDesc.Get(Props.travelerType);
                SetName(desc?.Name);
                SetSkillId(desc?.TaskSkillCheck.FirstOrDefault() ?? 0);
                // SetDescription(desc?.Description); // TODO
                // SetPortraitSpriteAddress(desc?.IconAddress); // TODO

                SetPortraitSpriteAddress($"UI/TravelerTasks{Props.travelerType}Portrait");
            }

            [SapTarget]
            private void OnTracking(ulong entityId) => SetTracking(entityId == Props.closestTravelerEntityId);
        }

        [RishValueType]
        public struct TravelerInfoProps
        {
            public NpcType travelerType;
            public ulong closestTravelerEntityId;

            [IgnoreComparison]
            public Action<NpcType> onTraveler;
        }

        [RishValueType]
        public struct TravelerInfoState
        {
            public RishString name;
            public int skillId;
            public RishString description;
            public RishString portraitSpriteAddress;
            public bool tracking;
        }
    }
}
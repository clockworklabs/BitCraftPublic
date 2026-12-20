using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class QuestItem : RishElement<QuestItemProps, QuestItemState>, IMountingListener, IPropsListener
        {
            public QuestItem()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
                QuestChainManager.OnQuestChainManagerUpdate += SetupHeader;
                QuestChainManager.OnQuestChainManagerUpdate += SetupTrackedLocation;
                QuestTrackedEntities.OnEntityTrackStart.Add(Sappy.OnQuestTrackingChanged);
                QuestTrackedEntities.OnEntityTrackEnd.Add(Sappy.OnQuestTrackingChanged);
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
                QuestChainManager.OnQuestChainManagerUpdate -= SetupHeader;
                QuestChainManager.OnQuestChainManagerUpdate -= SetupTrackedLocation;
                QuestTrackedEntities.OnEntityTrackStart.Remove(Sappy.OnQuestTrackingChanged);
                QuestTrackedEntities.OnEntityTrackEnd.Remove(Sappy.OnQuestTrackingChanged);
            }

            void IPropsListener.PropsDidChange()
            {
                SetOpacity(UserPrefs.TrackingBackgroundOpacity);
                SetupHeader();
                SetupTrackedLocation();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: "m-3",
                gap: 3,
                children: new Children
                {
                    Square.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-n3",
                            $"tint-wine--{Mathf.RoundToInt(State.opacity * 100)}"
                        },
                        radius: 3,
                        children: Image.Create(
                            className: "h-100",
                            spriteAddress: "UI/tracking-container-complex-rtl")),
                    State.name.IsEmpty
                        ? Element.Null
                        : HStack.Create(
                            className: new ClassName
                            {
                                "quest-item-header",
                                "justify-content-between"
                            },
                            children: new Children
                            {
                                HStack.Create(
                                    className: new ClassName
                                    {
                                        "text-white",
                                        "align-items-center"
                                    },
                                    gap: 2,
                                    children: new Children
                                    {
                                        TrackingMarkerIcon.Create(questTracking: true),
                                        H6.Create(text: State.name)
                                    }),
                                HStack.Create(
                                    className: State.showUntrackButton ? string.Empty : "hidden",
                                    gap: 1,
                                    children: new Children
                                    {
                                        SmallButton.Create(
                                            context: UIContext.HUD,
                                            icon: BasicIcons.Pin,
                                            disabled: !State.trackedLocation.HasValue,
                                            action: Sappy.OnPinButtonClicked),
                                        SmallButton.Create(
                                            context: UIContext.HUD,
                                            icon: BasicIcons.Minus,
                                            action: Sappy.OnUntrackButtonClicked)
                                    })
                            }),
                    QuestItemContent.Create(entityId: Props.entityId, context: UIContext.HUD)
                });

            private void SetupHeader()
            {
                var questChainState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(Props.entityId);
                var questChains = QuestChainManager.Instance != null ? QuestChainManager.Registry?.QuestChains : null;
                SetName(questChainState != null && questChains != null &&
                    questChains.TryGetValue(questChainState.QuestChainDescId, out var questChain)
                    ? questChain.QuestChainName
                    : default);
            }

            private void OnHoverStart(HoverStartEvent evt) => SetShowUntrackButton(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetShowUntrackButton(false);

            [SapTarget]
            private void OnPinButtonClicked() => CameraController.Instance.GoToMap(State.trackedLocation.Value);

            [SapTarget]
            private void OnQuestTrackingChanged(QuestTrackTarget target) => SetupTrackedLocation();

            private void SetupTrackedLocation() => SetTrackedLocation(GetTrackedLocation());

            private SmallHexTile? GetTrackedLocation()
            {
                var questChainState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(Props.entityId);
                if (questChainState == null || QuestChainManager.Instance == null) return null;

                QuestRunner questRunner = null;
                foreach (var chainRunner in QuestChainManager.Instance.ActiveChains)
                {
                    if (chainRunner.Chain.id != questChainState.QuestChainDescId) continue;

                    questRunner = chainRunner.CurrentStageRunner as QuestRunner;
                    break;
                }

                var target = questRunner?.Quest.tracker?.TrackedTarget;
                if (target == null) return null;

                // Mirror the world-space quest Tracker: prefer the entity's live location, fall back to the expected one.
                var locationState = SpacetimeService.conn.Db.LocationState.EntityId.Find(target.Value.EntityId);
                return (locationState?.SmallHexTileCoordinates ?? target.Value.CenterLocation) + target.Value.LocationOffset;
            }

            [SapTarget]
            private void OnUntrackButtonClicked()
            {
                var questChainState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(Props.entityId);
                if (questChainState != null)
                {
                    SpacetimeService.conn.Reducers.SetQuestTracked(questChainState.QuestChainDescId, false);
                }
            }
        }

        [RishValueType]
        public struct QuestItemProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct QuestItemState
        {
            public RishString name;
            public float opacity;
            public bool showUntrackButton;
            public SmallHexTile? trackedLocation;
        }
    }
}
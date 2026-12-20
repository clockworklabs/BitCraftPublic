using System;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using RishUI;
using RishUI.Events;
using RishUI.MemoryManagement;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        public partial class ProspectingItem : RishElement<ProspectingItemProps, ProspectingItemState>, IMountingListener, IPropsListener
        {
            public ProspectingItem()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.TrackingBackgroundOpacity.ValueChanged += SappyState.SetOpacity;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate += PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.ProspectingParticipants.OnInsert += ProspectingParticipants_OnInsert;
                SpacetimeService.conn.Db.ProspectingParticipants.OnDelete += ProspectingParticipants_OnDelete;
                SpacetimeService.conn.Db.ProspectingParticipants.OnUpdate += ProspectingParticipants_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                Setup(null);
                UserPrefs.TrackingBackgroundOpacity.ValueChanged -= SappyState.SetOpacity;
                SpacetimeService.conn.Db.PlayerUsernameState.OnUpdate -= PlayerUsernameState_OnUpdate;
                SpacetimeService.conn.Db.ProspectingParticipants.OnInsert -= ProspectingParticipants_OnInsert;
                SpacetimeService.conn.Db.ProspectingParticipants.OnDelete -= ProspectingParticipants_OnDelete;
                SpacetimeService.conn.Db.ProspectingParticipants.OnUpdate -= ProspectingParticipants_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                SetOpacity(UserPrefs.TrackingBackgroundOpacity);
                Setup(null, PlayerUsernameState.Get(Player.LocalEntityId));
                Setup(SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Props.entityId));
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                const int MAX_PARTICIPANTS = 4;

                var children = new Children();
                foreach (var participant in State.participants)
                {
                    children.Add(HStack.Create(
                                     className: "justify-content-between",
                                     gap: 3,
                                     children: new Children
                                     {
                                         P.Create(
                                             className: children.Count == 0 ? "text-mustard" : "text-white",
                                             text: participant.name,
                                             skipI18N: true),
                                         P.Create(
                                             className: children.Count == 0 ? "text-mustard" : "text-white",
                                             text: State.totalSteps > 0 ? $"{{0}} / {{1}}|~{participant.node}|~{State.totalSteps}" : "Resource")
                                     }));

                    if (children.Count >= MAX_PARTICIPANTS)
                    {
                        children.Add(HStack.Create(
                                         gap: 3,
                                         children: new Children
                                         {
                                             FlexibleRTL.Create(
                                                 className: new ClassName
                                                 {
                                                     "flex-grow-1",
                                                     "tint-white--1"
                                                 },
                                                 customColor: true),
                                             P.Create(
                                                 className: "text-white--7",
                                                 text: $"{{0}}+ more players|~{State.participants.Count - MAX_PARTICIPANTS}"),
                                             FlexibleRTL.Create(
                                                 className: new ClassName
                                                 {
                                                     "flex-grow-1",
                                                     "tint-white--1"
                                                 },
                                                 customColor: true),
                                         }));
                        break;
                    }
                }

                return VStack.Create(
                    className: "m-3",
                    gap: 2,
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
                            children: Roots.Image.Create(
                                className: "h-100",
                                spriteAddress: "UI/tracking-container-complex-rtl")),
                        HStack.Create(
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
                                        TrackingMarkerIcon.Create(symbol: SimplifiedIcons.Exploration),
                                        H6.Create(text: State.name),
                                    }),
                                Roots.Div.Create(
                                    className: State.showUntrackButton ? string.Empty : "hidden",
                                    children: SmallButton.Create(
                                        context: UIContext.HUD,
                                        icon: BasicIcons.Minus,
                                        action: Sappy.OnCancelButtonClicked))
                            }),
                        VStack.Create(className: "p-2", gap: 2, children: children)
                    });
            }

            private void OnHoverStart(HoverStartEvent evt) => SetShowUntrackButton(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetShowUntrackButton(false);

            private void PlayerUsernameState_OnUpdate(EventContext context, PlayerUsernameState oldRow, PlayerUsernameState newRow)
            {
                Setup(oldRow, newRow);
            }

            private void ProspectingParticipants_OnInsert(EventContext context, ProspectingParticipant row) => AddParticipant(row);
            private void ProspectingParticipants_OnDelete(EventContext context, ProspectingParticipant row) => RemoveParticipant(row);

            private void ProspectingParticipants_OnUpdate(EventContext context, ProspectingParticipant oldRow, ProspectingParticipant newRow)
            {
                RemoveParticipant(oldRow);
                AddParticipant(newRow);
            }

            private void Setup(PlayerUsernameState oldValue, PlayerUsernameState newValue)
            {
                if (newValue == null)
                {
                    return;
                }

                if (newValue.EntityId == Player.LocalEntityId)
                {
                    SetLocalPlayerName(newValue.Username);
                }

                if (oldValue == null)
                {
                    return;
                }

                using (ManagedContext.New())
                {
                    var participants = new RishList<ParticipantData>();
                    var dirty = false;
                    foreach (var participant in State.participants)
                    {
                        if (participant.name == oldValue.Username || participant.name == oldValue.CensoredUsername)
                        {
                            participants.Add(new ParticipantData
                            {
                                name = newValue.CensoredUsername,
                                node = participant.node
                            });
                            dirty = true;
                        }
                        else
                        {
                            participants.Add(participant);
                        }
                    }

                    if (dirty)
                    {
                        SetParticipants(participants, true);
                    }
                }
            }

            private void Setup(ProspectingState state)
            {
                if (state == null || !ProspectingDesc.TryGet(state.ProspectingId, out var desc))
                {
                    return;
                }

                SetName(desc.Name);
                SetIcon(desc.IconAssetPath);

                using (ManagedContext.New())
                {
                    var participants = new RishList<ParticipantData>();
                    foreach (var participant in SpacetimeService.conn.Db.ProspectingParticipants.Iter())
                    {
                        participants.Add(participant);
                    }

                    SetParticipants(participants, true);
                }

                SetTotalSteps(state.TotalSteps - 1);
            }

            private void AddParticipant(ParticipantData data)
            {
                using (ManagedContext.New())
                {
                    foreach (var participant in State.participants)
                    {
                        if (participant.name == data.name && participant.node == data.node)
                        {
                            return;
                        }
                    }

                    SetParticipants(new RishList<ParticipantData>
                    {
                        State.participants,
                        data
                    }, true);
                }
            }

            private void RemoveParticipant(ParticipantData data)
            {
                using (ManagedContext.New())
                {
                    var participants = new RishList<ParticipantData>();
                    foreach (var participant in State.participants)
                    {
                        if (participant.name != data.name || participant.node != data.node)
                        {
                            participants.Add(participant);
                        }
                    }

                    if (participants.Count != State.participants.Count)
                    {
                        SetParticipants(participants);
                    }
                }
            }

            [RequiresManagedContext]
            private void SetParticipants(RishList<ParticipantData> participants, bool mustSort)
            {
                if (mustSort)
                {
                    participants.Sort(Sappy.SortParticipants.Callback);
                }

                SetParticipants(participants);
            }

            [SapTarget(typeof(Comparison<ParticipantData>))]
            private int SortParticipants(ParticipantData a, ParticipantData b)
            {
                if (a.name == State.localPlayerName)
                {
                    return -1;
                }

                return a.node == b.node ? string.Compare(a.name, b.name) : a.node.CompareTo(b.node);
            }

            [SapTarget]
            private void OnCancelButtonClicked()
            {
                using (ManagedContext.New())
                {
                    UIState.ShowTakeover(new SimpleTakeover
                    {
                        title = "Warning",
                        message = "This will end you current prospecting. Are you sure?",
                        submitText = "Yes",
                        submitAction = SpacetimeService.conn.Reducers.ProspectCancel,
                        showCancel = true,
                        cancelText = "No",
                    });
                }
            }

            [RishValueType]
            public struct ParticipantData
            {
                public RishString name;
                public int node;

                public static implicit operator ParticipantData(ProspectingParticipant state) => new()
                {
                    name = state.PlayerName,
                    node = state.Node,
                };
            }
        }

        [RishValueType]
        public struct ProspectingItemProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct ProspectingItemState
        {
            public RishString name;
            public RishString icon;
            public int totalSteps;
            public RishList<ProspectingItem.ParticipantData> participants;
            public float opacity;
            public bool showUntrackButton;

            [IgnoreComparison]
            public RishString localPlayerName;

            [Default]
            private static ProspectingItemState Default => new() { opacity = UserPrefs.TrackingBackgroundOpacity };
        }
    }
}
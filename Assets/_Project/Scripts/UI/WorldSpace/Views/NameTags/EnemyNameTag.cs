using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class NameTags
    {
        public partial class EnemyNameTag : RishElement<EnemyNameTagProps, EnemyNameTagState>, IMountingListener, IPropsListener
        {
            private EnemyEntity _enemy;
            private EnemyEntity Enemy
            {
                get => _enemy;
                set
                {
                    _enemy = value;
                    AnchorElement = value != null ? value.GetComponentInChildren<NameTagAnchor>() : null;
                }
            }

            private NameTagAnchor _anchor;
            private NameTagAnchor AnchorElement
            {
                get => _anchor;
                set
                {
                    if (_anchor != null)
                    {
                        _anchor.OnMoved.Remove(Sappy.SetWorldPosition);
                    }

                    _anchor = value;

                    if (value != null)
                    {
                        value.OnMoved.Add(Sappy.SetWorldPosition);
                        SetWorldPosition(value.Position);
                    }
                }
            }

            void IMountingListener.ElementDidMount()
            {
                UserPrefs.OnUserPrefsChanged += Sappy.OnUserPrefs;
                SpacetimeService.conn.Db.TargetState.OnInsert += Sappy.TargetState_OnInsert;
                SpacetimeService.conn.Db.TargetState.OnUpdate += Sappy.TargetState_OnUpdate;
                SpacetimeService.conn.Db.TargetState.OnDelete += Sappy.TargetState_OnDelete;
                SpacetimeService.conn.Db.ThreatState.OnInsert += Sappy.ThreatState_OnInsert;
                SpacetimeService.conn.Db.ThreatState.OnUpdate += Sappy.ThreatState_OnUpdate;
                SpacetimeService.conn.Db.ThreatState.OnDelete += Sappy.ThreatState_OnDelete;
                UIState.OnPlayerTargetChanged += Sappy.UIState_OnPlayerTargetChanged;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.OnUserPrefsChanged -= Sappy.OnUserPrefs;
                SpacetimeService.conn.Db.TargetState.OnInsert -= Sappy.TargetState_OnInsert;
                SpacetimeService.conn.Db.TargetState.OnUpdate -= Sappy.TargetState_OnUpdate;
                SpacetimeService.conn.Db.TargetState.OnDelete -= Sappy.TargetState_OnDelete;
                SpacetimeService.conn.Db.ThreatState.OnInsert -= Sappy.ThreatState_OnInsert;
                SpacetimeService.conn.Db.ThreatState.OnUpdate -= Sappy.ThreatState_OnUpdate;
                SpacetimeService.conn.Db.ThreatState.OnDelete -= Sappy.ThreatState_OnDelete;
                UIState.OnPlayerTargetChanged -= Sappy.UIState_OnPlayerTargetChanged;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(EnemyState.Get(Props.entityId));
                SetupAwareness();
                Enemy = MainSceneController.Shared.VisibleEntityManager.Enemies.GetValueOrDefault(Props.entityId);
            }

            void IPropsListener.PropsWillChange()
            {
                Enemy = null;
            }

            protected override Element Render() => WorldSpaceElement.Create(
                depthDistance: State.maxDistance,
                depthPower: State.depthPower,
                offset: State.worldPosition,
                inScreen: new AnchoredElement
                {
                    anchor = Anchor.Bottom,
                    element = Content.Create(
                        entityId: Props.entityId,
                        enemyType: State.enemyType,
                        awareness: State.awareness,
                        targetedByLocalPlayer: State.targetedByLocalPlayer)
                });

            [SapTarget]
            private void SetWorldPosition(Vector3 value) => RishSetWorldPosition(value);

            [SapTarget(typeof(EmptyDelegate))]
            private void OnUserPrefs()
            {
                SetMaxDistance(UserPrefs.NameTagsMaxDistance);
                SetDepthPower(UserPrefs.NameTagsDepth);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, TargetState>.RowEventHandler))]
            private void TargetState_OnInsert(EventContext ctx, TargetState insertedValue)
            {
                if (State.awareness == Content.Awareness.Unaware && insertedValue.EntityId == Props.entityId && insertedValue.TargetEntityId == Player.LocalEntityId)
                {
                    SetAwareness(Content.Awareness.Aware);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, TargetState>.UpdateEventHandler))]
            private void TargetState_OnUpdate(EventContext context, TargetState oldRow, TargetState newRow)
            {
                if (State.awareness == Content.Awareness.Aware && oldRow.EntityId == Props.entityId && oldRow.TargetEntityId == Player.LocalEntityId)
                {
                    SetAwareness(Content.Awareness.Unaware);
                }
                else if (State.awareness == Content.Awareness.Unaware && newRow.EntityId == Props.entityId && newRow.TargetEntityId == Player.LocalEntityId)
                {
                    SetAwareness(Content.Awareness.Aware);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, TargetState>.RowEventHandler))]
            private void TargetState_OnDelete(EventContext ctx, TargetState deletedValue)
            {
                if (State.awareness == Content.Awareness.Aware && deletedValue.EntityId == Props.entityId && deletedValue.TargetEntityId == Player.LocalEntityId)
                {
                    SetAwareness(Content.Awareness.Unaware);
                }
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, ThreatState>.RowEventHandler))]
            private void ThreatState_OnInsert(EventContext context, ThreatState row) => SetupAwareness();

            [SapTarget(typeof(RemoteTableHandle<EventContext, ThreatState>.UpdateEventHandler))]
            private void ThreatState_OnUpdate(EventContext context, ThreatState oldRow, ThreatState newRow) => SetupAwareness();

            [SapTarget(typeof(RemoteTableHandle<EventContext, ThreatState>.RowEventHandler))]
            private void ThreatState_OnDelete(EventContext context, ThreatState row) => SetupAwareness();

            private void Setup(EnemyState state) => SetEnemyType(state?.EnemyType ?? EnemyType.None);

            private void SetupAwareness()
            {
                ThreatState highestThreatState = null;
                var isLocalPlayerOnTheThreatTable = false;

                foreach (var threatState in SpacetimeService.conn.Db.ThreatState.OwnerEntityId.Filter(Props.entityId))
                {
                    if (highestThreatState == null || threatState.Threat > highestThreatState.Threat)
                    {
                        highestThreatState = threatState;
                    }

                    if (threatState.TargetEntityId == Player.LocalEntityId)
                    {
                        isLocalPlayerOnTheThreatTable = true;
                    }
                }

                if (highestThreatState != null && isLocalPlayerOnTheThreatTable)
                {
                    SetAwareness(highestThreatState.TargetEntityId == Player.LocalEntityId ? Content.Awareness.AttackingLocalPlayer : Content.Awareness.Attacking);
                    return;
                }

                if (TargetState.Get(Props.entityId)?.TargetEntityId == Player.LocalEntityId)
                {
                    SetAwareness(Content.Awareness.Aware);
                    return;
                }

                SetAwareness(Content.Awareness.Unaware);
            }

            [SapTarget]
            private void UIState_OnPlayerTargetChanged()
            {
                SetTargetedByLocalPlayer(UIState.PlayerTarget == Props.entityId);
            }

            public partial class Content : RishElement<ContentProps>
            {
                public enum Awareness { Unaware, Aware, Attacking, AttackingLocalPlayer }

                protected override Element Render()
                {
                    if (!EnemyDesc.TryGet(Props.enemyType, out var enemyDesc))
                    {
                        return Element.Null;
                    }

                    return VStack.Create(
                       className: "align-items-center",
                       reversed: true,
                       children: new Children
                       {
                            HealthBar.Create(
                                entityId: Props.entityId,
                                color: enemyDesc.Behavior == EnemyDesc.BehaviorType.Aggressive
                                    ? ProgressBar.Color.Red
                                    : ProgressBar.Color.Yellow,
                                borderColor: Props.targetedByLocalPlayer ? ProgressBar.BorderColor.White : ProgressBar.BorderColor.Black,
                                steps: Props.targetedByLocalPlayer ? 4 : 0
                                ),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "align-items-center",
                                    "text-drop-shadow"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    Icon.Create(
                                        className: enemyDesc.Behavior == EnemyDesc.BehaviorType.Aggressive
                                            ? "text-red"
                                            : "text-yellow",
                                        size: 1,
                                        symbol: enemyDesc.Behavior == EnemyDesc.BehaviorType.Aggressive
                                            ? BasicIcons.HostileCreature
                                            : BasicIcons.NeutralCreature,
                                        showOutline: true,
                                        outlineClassName: "text-white"),
                                    H6.Create(
                                        className: enemyDesc.Behavior == EnemyDesc.BehaviorType.Aggressive
                                            ? Props.awareness switch
                                            {
                                                Awareness.Unaware => "text-white",
                                                Awareness.Aware => "text-yellow",
                                                Awareness.Attacking => "text-pink",
                                                Awareness.AttackingLocalPlayer => "text-red",
                                            }
                                            : "text-white",
                                        text: enemyDesc.Name)
                                })
                       });
                }
            }

            [RishValueType]
            public struct ContentProps
            {
                public ulong entityId;
                public EnemyType enemyType;
                public Content.Awareness awareness;
                public bool targetedByLocalPlayer;
            }
        }

        [RishValueType]
        public struct EnemyNameTagProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct EnemyNameTagState
        {
            public EnemyType enemyType;
            public Vector3 worldPosition;
            public float maxDistance;
            public float depthPower;
            public EnemyNameTag.Content.Awareness awareness;
            public bool targetedByLocalPlayer;

            [Default]
            private static EnemyNameTagState Default => new()
            {
                maxDistance = UserPrefs.NameTagsMaxDistance,
                depthPower = UserPrefs.NameTagsDepth,
            };
        }
    }
}
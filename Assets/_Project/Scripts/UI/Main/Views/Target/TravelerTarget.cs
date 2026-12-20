using System.Linq;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class TravelerTarget : RishElement<TravelerTargetProps, TravelerTargetState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<int> TimerId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnInsert += OnTravelerTaskLoopInsert;
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnDelete += OnTravelerTaskLoopDelete;
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnUpdate += OnTravelerTaskLoopUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnInsert -= OnTravelerTaskLoopInsert;
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnDelete -= OnTravelerTaskLoopDelete;
                SpacetimeService.conn.Db.TravelerTaskLoopTimer.OnUpdate -= OnTravelerTaskLoopUpdate;

                TimerId.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupStaticData(NpcState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => AbstractTarget.Create(
                entityId: Props.entityId,
                portrait: Div.Create(
                    className: "p-1",
                    children: new Children
                    {
                        Image.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                "tint-paper"
                            },
                            spriteAddress: "UI/target-portrait-traveler-container"),
                        Portrait.Create(type: Portrait.Type.Traveler, npcType: State.npcType)
                    }),
                name: State.name,
                primaryInfo: State.skillName,
                secondaryInfo1: State.secondsLeft > 0f ? new PropertyProps { text = $"Tasks Refresh in {{0}}|~{TimeFormat.Numeric(State.secondsLeft)}" } : default);

            private void SetupStaticData(NpcState state)
            {
                var npcType = state?.NpcType ?? NpcType.None;
                SetNpcType(npcType);
                if (NpcDesc.TryGet(npcType, out var desc))
                {
                    SetName(desc.Name);
                    Setup(desc.TaskSkillCheck.Count > 0 ? TravelerTaskState.SecondsLeft() : 0f);
                }

                var tasks = SpacetimeService.conn.Db.TravelerTaskState.PerPlayerAndTravelerId.Filter((Player.LocalEntityId, (int)npcType)).ToArray();
                var skillId = TravelerTaskDesc.Get(tasks.FirstOrDefault()?.TaskId ?? 0)?.RewardedExperience.SkillId ?? 0;
                SetSkillName(SkillDesc.Get(skillId)?.Name);
            }

            private void OnTravelerTaskLoopInsert(EventContext ctx, TravelerTaskLoopTimer insertedValue) => Setup(insertedValue.ScheduledAt.SecondsLeft());
            private void OnTravelerTaskLoopDelete(EventContext ctx, TravelerTaskLoopTimer deletedValue) => Setup(0);
            private void OnTravelerTaskLoopUpdate(EventContext ctx, TravelerTaskLoopTimer oldValue, TravelerTaskLoopTimer newValue) => Setup(newValue.ScheduledAt.SecondsLeft());

            private void Setup(float secondsLeft)
            {
                SetSecondsLeft(Mathf.FloorToInt(secondsLeft));

                TimerId.Stop();
                if (secondsLeft > 0)
                {
                    TimerId = DoMotion.Tween(GetSecondsLeft, SetSecondsLeft, 0, secondsLeft).SetEase(Ease.Linear);
                }
            }

            private int GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct TravelerTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct TravelerTargetState
        {
            public NpcType npcType; // For portrait
            public RishString name;
            public RishString skillName;
            public int secondsLeft;
        }
    }
}
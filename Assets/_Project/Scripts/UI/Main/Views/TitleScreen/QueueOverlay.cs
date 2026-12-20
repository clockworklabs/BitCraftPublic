using System;
using System.Collections;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class QueueOverlay : RishElement<QueueOverlayProps, QueueOverlayState>, IMountingListener
        {
            private uint _timerId;
            private float _mountedTime;

            void IMountingListener.ElementDidMount()
            {
                _timerId = Timer.SetInterval(Interval.HundredMs, OnTimerTick);
                _mountedTime = Time.time;

                SetupQueuePosition();
                SetIsTransfer(GameInitializer.Shared.PreviousRegionId != 0);
                SpacetimeService.conn.Db.PlayerQueueState.OnDelete += PlayerQueueState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                Timer.ClearInterval(_timerId);
                _timerId = 0;
                _mountedTime = 0;

                if (SpacetimeService.conn != null)
                {
                    SpacetimeService.conn.Db.PlayerQueueState.OnDelete -= PlayerQueueState_OnDelete;
                }
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "text-center",
                    "text-white",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(text: "Server is full"),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    VStack.Create(
                        gap: 3,
                        children: new Children
                        {
                            H1.Create(
                                className: "text-sand",
                                text: State.position.ToString()),
                            H5.Create(text: "Position in queue")
                        }),
                    Image.Create(
                        className: "tint-white--2",
                        spriteAddress: "UI/title-overlay-divider"),
                    P.Create(
                        text: $"Elapsed Time of <style=highlight>{{0}}</style>|~{TimeFormat.Long(State.elapsedSeconds)}",
                        enableRichText: true),
                    SmallButton.Create(
                        label: State.isTransfer ? "Cancel Transfer" : "Leave",
                        irreversible: true,
                        action: OnLeaveButtonClicked),
                }
            );

            private void SetupQueuePosition()
            {
                var orderedQueue = SpacetimeService.conn.Db.PlayerQueueState.Iter().OrderBy(x => x.Index).ToArray();
                if (orderedQueue.Length == 0)
                {
                    SetPosition(0);
                    return;
                }

                var containsPlayer = false;
                var queuePosition = 1;

                foreach (var playerQueueState in orderedQueue)
                {
                    if (playerQueueState.EntityId == GameInitializer.LocalEntityId)
                    {
                        containsPlayer = true;
                        break;
                    }

                    queuePosition++;
                }

                queuePosition = containsPlayer ? queuePosition : 0;

                SetPosition(queuePosition);
            }

            private void OnTimerTick() => SetElapsedSeconds(Time.time - _mountedTime);

            private void PlayerQueueState_OnDelete(EventContext eventContext, PlayerQueueState deletedValue)
            {
                if (deletedValue.EntityId == GameInitializer.LocalEntityId)
                {
                    Props.loadingAction?.Invoke();
                    return;
                }

                SetupQueuePosition();
            }

            private void OnLeaveButtonClicked() => Props.leaveAction?.Invoke();
        }

        [RishValueType]
        public struct QueueOverlayProps
        {
            [IgnoreComparison]
            public Action loadingAction;

            [IgnoreComparison]
            public Action leaveAction;
        }

        [RishValueType]
        public struct QueueOverlayState
        {
            public int position;
            public float elapsedSeconds;
            public bool isTransfer;
        }
    }
}
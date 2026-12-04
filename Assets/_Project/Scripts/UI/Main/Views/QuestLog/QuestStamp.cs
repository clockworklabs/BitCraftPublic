using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class QuestStamp : RishElement<QuestStampProps>
        {
            protected override Element Render()
            {
                (string spriteAddress, string tint) = Props.questState switch
                {
                    QuestStatus.Locked => ("UI/quest-stamp-locked", "tint-red"),
                    QuestStatus.NotStarted => (null, null),
                    QuestStatus.Untracked => (null, null),
                    QuestStatus.Tracked => ("UI/quest-stamp-active", "tint-yellow"),
                    QuestStatus.TurnIn => ("UI/quest-stamp-turnin", "tint-green"),
                    QuestStatus.Completed => ("UI/quest-stamp-complete", "tint-green"),
                    _ => throw new ArgumentOutOfRangeException()
                };

                if (string.IsNullOrEmpty(spriteAddress))
                {
                    return Element.Null;
                }

                return Image.Create(
                    className: new ClassName
                    {
                        "questlog-stamp",
                        "position-absolute",
                        tint
                    },
                    spriteAddress: spriteAddress);
            }
        }

        [RishValueType]
        public struct QuestStampProps
        {
            public QuestStatus questState;
        }
    }
}
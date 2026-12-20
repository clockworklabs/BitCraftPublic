using BitCraft.Spacetime;
using RishUI;
using Roots;

using System.Linq;
using RishUI.MemoryManagement;
using UnityEngine;
using Global = BitCraft.Global;
using BitCraft.Internationalization;

namespace BitCraft.UI.Randy
{
    // TODO: Virtual classes for each vote specialization
    public partial class PlayerVoteWindow : RishElement<PlayerVoteWindowProps, PlayerVoteWindowState>, IMountingListener
    {
        private static PlayerVoteType Type { get; set; }

        private static string Username { get; set; } = "";

        public static string GetTitle()
        {
            switch (Type)
            {
                default: return "Unknown Vote Type";
            }
        }

        protected override Element Render()
        {
            // TODO: If we start having player votes with persisted windows, we might want to use this instead of
            // the ui dialog (that is fitting better for simple queries)
            return Element.Null;
        }

        private void Vote(bool vote)
        {
            RequestManager.Shared.Vote(vote, State.voteEntityId, State.IsGlobal);
        }

        private void OnRequestOutcome() => SetVoteEntityId(0);

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.PlayerVoteState.OnInsert += PlayerVotesTable_OnInsert;
            SpacetimeService.conn.Db.PlayerVoteState.OnUpdate += PlayerVotesTable_OnUpdate;
            SpacetimeService.conn.Db.PlayerVoteState.OnDelete += PlayerVotesTable_OnDelete;
            SpacetimeService.global.Db.PlayerVoteState.OnInsert += PlayerVotesTable_OnInsert;
            SpacetimeService.global.Db.PlayerVoteState.OnUpdate += PlayerVotesTable_OnUpdate;
            SpacetimeService.global.Db.PlayerVoteState.OnDelete += PlayerVotesTable_OnDelete;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.PlayerVoteState.OnInsert -= PlayerVotesTable_OnInsert;
            SpacetimeService.conn.Db.PlayerVoteState.OnUpdate -= PlayerVotesTable_OnUpdate;
            SpacetimeService.conn.Db.PlayerVoteState.OnDelete -= PlayerVotesTable_OnDelete;
            SpacetimeService.global.Db.PlayerVoteState.OnInsert -= PlayerVotesTable_OnInsert;
            SpacetimeService.global.Db.PlayerVoteState.OnUpdate -= PlayerVotesTable_OnUpdate;
            SpacetimeService.global.Db.PlayerVoteState.OnDelete -= PlayerVotesTable_OnDelete;
        }

        private void PlayerVotesTable_OnDelete(Global.EventContext dbEvent, Global.PlayerVoteState deletedValue)
        {
            // This shouldn't be necessary, but just in case.
            if (State.voteEntityId == deletedValue.EntityId)
            {
                SetVoteEntityId(0);
                UIState.Close(ModalType.PlayerVote);
            }
        }

        private void PlayerVotesTable_OnDelete(EventContext dbEvent, PlayerVoteState deletedValue)
        {
            // This shouldn't be necessary, but just in case.
            if (State.voteEntityId == deletedValue.EntityId)
            {
                SetVoteEntityId(0);
                UIState.Close(ModalType.PlayerVote);
            }
        }

        private void PlayerVotesTable_OnUpdate(Global.EventContext dbEvent, Global.PlayerVoteState oldValue, Global.PlayerVoteState newValue)
        {
            if (State.voteEntityId == newValue.EntityId)
            {
                using (ManagedContext.New())
                {
                    SetAnswers(newValue.Answers.Select(a => (PlayerVoteAnswer)a).ToList());
                }

                // ToDo: Inherited class would be better.
                if (newValue.Outcome != (int)PlayerVoteAnswer.None)
                {
                    OnRequestOutcome();
                }
            }
        }

        private void PlayerVotesTable_OnUpdate(EventContext dbEvent, PlayerVoteState oldValue, PlayerVoteState newValue)
        {
            if (State.voteEntityId == newValue.EntityId)
            {
                using (ManagedContext.New())
                {
                    SetAnswers(newValue.Answers.ToList());
                }

                // ToDo: Inherited class would be better.
                if (newValue.Outcome != (int)PlayerVoteAnswer.None)
                {
                    OnRequestOutcome();
                }
            }
        }

        private void PlayerVotesTable_OnInsert(Global.EventContext dbEvent, Global.PlayerVoteState insertedValue)
        {
            if (State.voteEntityId == 0)
            {
                if (insertedValue.ParticipantsEntityId.Contains(Player.LocalEntityId))
                {
                    SetVoteEntityId(insertedValue.EntityId);
                    SetInitiatorName(insertedValue.InitiatorName);
                    SetInitiatorEntityId(insertedValue.InitiatorEntityId);
                    SetVoteType((PlayerVoteType)insertedValue.VoteType);
                    using (ManagedContext.New())
                    {
                        SetAnswers(insertedValue.Answers.Select(a => (PlayerVoteAnswer)a).ToArray());
                    }
                    SetArgument1(insertedValue.Argument1);
                    SetArgument2(insertedValue.Argument2);
                    SetIsGlobal(true);

                    Type = State.voteType;

                    // TODO: Inherited class would be better.
                    if (State.initiatorEntityId != Player.LocalEntityId)
                    {
                        switch (insertedValue.VoteType)
                        {
                            case Global.PlayerVoteType.JoinEmpire:
                                RenderJoinEmpireOffer();
                                break;
                            case Global.PlayerVoteType.SubmitEmpire:
                                RenderSubmitEmpireOffer();
                                break;
                            case Global.PlayerVoteType.SubmitWatchtower:
                                RenderSubmitWatchtowerOffer();
                                break;
                        }
                    }
                    UIState.Open(ModalType.PlayerVote);
                }
            }
        }

        private void PlayerVotesTable_OnInsert(EventContext dbEvent, PlayerVoteState insertedValue)
        {
            if (State.voteEntityId == 0)
            {
                if (insertedValue.ParticipantsEntityId.Contains(Player.LocalEntityId))
                {
                    if (insertedValue.VoteType == PlayerVoteType.Duel)
                    {
                        // Ignore duel from blocked players
                        if (SpacetimeService.global.Db.BlockedPlayerState.OwnerBlockedEntityId.Filter((Player.LocalEntityId, insertedValue.InitiatorEntityId)).FirstOrDefault() != null)
                        {
                            RequestManager.Shared.Vote(false, insertedValue.EntityId, false);
                            return;
                        }
                    }

                    SetVoteEntityId(insertedValue.EntityId);
                    SetInitiatorName(insertedValue.InitiatorName);
                    SetInitiatorEntityId(insertedValue.InitiatorEntityId);
                    SetVoteType(insertedValue.VoteType);
                    using (ManagedContext.New())
                    {
                        SetAnswers(insertedValue.Answers.ToArray());
                    }
                    SetArgument1(insertedValue.Argument1);
                    SetArgument2(insertedValue.Argument2);
                    SetIsGlobal(false);

                    Type = State.voteType;

                    // TODO: Inherited class would be better.
                    if (State.initiatorEntityId != Player.LocalEntityId)
                    {
                        switch (insertedValue.VoteType)
                        {
                            case PlayerVoteType.Duel:
                                RenderDuelOffer();
                                break;
                        }
                    }
                    UIState.Open(ModalType.PlayerVote);
                }
            }
        }

        void RenderJoinEmpireOffer()
        {
            var message = $"<style=p><style=yellow>{{0}}</style> offers you to join their empire.</style>|~{I18N.DontLocalize(State.initiatorName)}";
            var settlement = SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(State.argument1);
            var empire = SpacetimeService.global.Db.EmpireState.EntityId.Find(settlement.EmpireEntityId);
            if (empire != null)
            {
                if (empire.CapitalBuildingEntityId == State.argument1)
                {
                    message = $"{{0}}<style=p> All your aligned claims will be passed over to the new empire and will lose all your current titles and privileges.</style>|~{message}";
                }
                else
                {
                    message = $"{{0}}<style=p> You will leave your current empire and lose your current privileges and titles.</style>|~{message}";
                }
            }
            var initiatorPlayerData = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(State.initiatorEntityId);
            var empireName = SpacetimeService.global.Db.EmpireState.EntityId.Find(initiatorPlayerData.EmpireEntityId).CensoredName;

            // This is for the receiving player. Allow to conclude the vote either way.
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = $"Join {{0}}|~{I18N.DontLocalize(empireName)}",
                    message = message,
                    submitText = "Accept",
                    submitAction = () => Vote(true),
                    cancelAction = () => Vote(false),
                    showCancel = true,
                });
            }
        }

        void RenderSubmitEmpireOffer()
        {
            var message = $"<style=p><style=yellow>{{0}}</style> wants to submit their empire.</style>|~{I18N.DontLocalize(State.initiatorName)}";
            var empireSettlement = SpacetimeService.global.Db.EmpireSettlementState.BuildingEntityId.Find(State.argument1);
            var empire = SpacetimeService.global.Db.EmpireState.EntityId.Find(empireSettlement.EmpireEntityId);

            // This is for the receiving player. Allow to conclude the vote either way.
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = $"Annex {{0}}|~{I18N.DontLocalize(empire.CensoredName)}",
                    message = message,
                    submitText = "Accept",
                    submitAction = () => Vote(true),
                    cancelAction = () => Vote(false),
                    showCancel = true,
                });
            }
        }

        void RenderSubmitWatchtowerOffer()
        {
            var node = SpacetimeService.global.Db.EmpireNodeState.EntityId.Find(State.argument1);
            var chunkCoordinates = node.Location.Coordinates.ChunkCoordinates;
            var region = chunkCoordinates.Region.ToRegionIndex();
            var message = $"<style=p><style=yellow>{{0}}</style> wants to offer you ownership of a watchtower located in Chunk {{1}}, {{2}} in Region {{3}}.</style>|~{I18N.DontLocalize(State.initiatorName)}|~{chunkCoordinates.X}|~{chunkCoordinates.Z}|~{region}";

            // This is for the receiving player. Allow to conclude the vote either way.
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Watchtower Ownership Transfer",
                    message = message,
                    submitText = "Accept",
                    submitAction = () => Vote(true),
                    cancelAction = () => Vote(false),
                    showCancel = true,
                });
            }
        }

        void RenderDuelOffer()
        {
            var message = $"<style=p><style=yellow>{{0}}</style> wants to duel you.</style>|~{I18N.DontLocalize(State.initiatorName)}";

            // This is for the receiving player. Allow to conclude the vote either way.
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = $"Duel {{0}}|~{I18N.DontLocalize(State.initiatorName)}",
                    message = message,
                    submitText = "Accept",
                    submitAction = () => Vote(true),
                    cancelAction = () => Vote(false),
                    showCancel = true,
                });
            }
        }
    }

    [RishValueType]
    public struct PlayerVoteWindowState
    {
        public ulong voteEntityId;
        public PlayerVoteType voteType;
        public RishList<PlayerVoteAnswer> answers;
        public RishString initiatorName;
        public ulong initiatorEntityId;
        public ulong argument1;
        public ulong argument2;
        public bool IsGlobal;
    }

    [RishValueType]
    public struct PlayerVoteWindowProps
    {
        public int pocketIndex;
    }

}
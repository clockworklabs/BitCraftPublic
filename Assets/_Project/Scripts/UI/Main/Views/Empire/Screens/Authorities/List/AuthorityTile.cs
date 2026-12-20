using System;
using System.Linq;
using BitCraft.Internationalization;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AuthorityTile : RishElement<AuthorityTileProps, AuthorityTileState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate += EmpireRankState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= EmpirePlayerDataState_OnInsert;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= EmpirePlayerDataState_OnUpdate;
                SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= EmpirePlayerDataState_OnDelete;
                SpacetimeService.global.Db.EmpireRankState.OnUpdate -= EmpireRankState_OnUpdate;
            }
            
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => MediumTile.Create(
                selected: Props.isSelected,
                icon: Props.icon,
                title: State.title,
                body: $"{{0}} {{1}}|~{State.count}|~{I18N.DontLocalize(State.title)}",
                action: Sappy.OnTileClicked);

            private void InitState()
            {
                if (!Global.EmpireRankState.TryGet(Props.empireRankStateEntityId, out var empireRankState))
                {
                    return;
                }

                SetCount(SpacetimeService.global.Db.EmpirePlayerDataState.EmpireEntityId.Filter(Props.empireEntityId).Count(x => x.Rank == Props.rank));
                SetTitle(empireRankState.CensoredTitle);
            }

            private void EmpirePlayerDataState_OnInsert(Global.EventContext dbEvent, Global.EmpirePlayerDataState insertedValue)
            {
                if (insertedValue.EmpireEntityId == Props.empireEntityId && insertedValue.Rank == Props.rank)
                {
                    SetCount(State.count + 1);
                }
            }

            private void EmpirePlayerDataState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerDataState oldValue, Global.EmpirePlayerDataState newValue)
            {
                var hadRank = oldValue.Rank == Props.rank;
                var hasRank = newValue.Rank == Props.rank;

                if (!hadRank && hasRank)
                {
                    SetCount(State.count + 1);
                }
                else if (hadRank && !hasRank)
                {
                    SetCount(State.count - 1);
                }
            }

            private void EmpirePlayerDataState_OnDelete(Global.EventContext dbEvent, Global.EmpirePlayerDataState deletedValue)
            {
                if (deletedValue.EmpireEntityId == Props.empireEntityId && deletedValue.Rank == Props.rank)
                {
                    SetCount(State.count - 1);
                }
            }

            private void EmpireRankState_OnUpdate(Global.EventContext dbEvent, Global.EmpireRankState oldValue,
                Global.EmpireRankState newValue)
            {
                if (newValue.EntityId == Props.empireRankStateEntityId)
                {
                    SetTitle(newValue.CensoredTitle);
                }
            }

            [SapTarget]
            private void OnTileClicked() => RankSelectedAction(Props.empireRankStateEntityId);
        }

        [RishValueType]
        public struct AuthorityTileProps
        {
            public ulong empireEntityId;
            public ulong empireRankStateEntityId;
            public byte rank;
            public RishString icon;
            public bool isSelected;

            [IgnoreComparison]
            public Action<ulong> rankSelectedAction;
        }

        [RishValueType]
        public struct AuthorityTileState
        {
            public int count;
            public RishString title;
        }
    }
}
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ActionBarState
    {
        public static ActionBarState Get(int actionBarIndex, int abilityLocalIndex) =>
            SpacetimeService.conn.Db.ActionBarState.ByPlayerSlot.Filter((Player.LocalEntityId, (byte)actionBarIndex, (byte)abilityLocalIndex)).FirstOrDefault();

        public AbilityType Ability => AbilityState.Get(AbilityEntityId)?.Ability;
        public ActionCooldown Cooldown => AbilityState.Get(AbilityEntityId)?.Cooldown;
    }
}
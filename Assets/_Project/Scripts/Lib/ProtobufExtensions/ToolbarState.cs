using BitCraft.UI.Randy;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class ToolbarState
    {
        public static ToolbarState GetActiveToolbar()
        {
            var toolbarIndex = 0;
            if (IAttackableEntity.TryGet(UIState.PlayerTarget, out var attackable))
            {
                toolbarIndex = attackable.ToolbarIndex;
            }
            var toolbar = SpacetimeService.conn.Db.ToolbarState.OwnerEntityId.Filter(Player.LocalEntityId).Where(t => t.Index == toolbarIndex).First();
            return toolbar;
        }

    }
}
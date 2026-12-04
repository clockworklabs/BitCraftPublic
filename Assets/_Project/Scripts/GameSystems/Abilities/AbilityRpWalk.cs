using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityRpWalk : AbilityCustom
{
    public AbilityRpWalk() : base(0)
    {
        //AbilityCustomId = SpacetimeService.conn.Db.AbilityCustomDesc.Iter().FirstOrDefault(a => a.AbilityName == "RpWalk").Id;
    }

    public override bool IsEnabled()
    {
        return true;
    }

    protected override void Execute()
    {
        //var hasBuff = ActiveBuffState.Get(Player.LocalEntityId).BuffRemainingTimeByType((int)BuffCategory.Sprint) != 0f;
        //if (hasBuff != Player.Local.IsRunning)
        //{
        //    // Only send for the buff swapping if the state is different
        //    base.Execute();
        //}
        Player.Local.IsRpWalking = !Player.Local.IsRpWalking;
    }

    // No contextual for custom abilities actions, they can only live in the action bar

    #region ActionBar

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.Custom(AbilityCustomId);
        spriteAsset = string.Empty;
        iconAsset = "\uFFDA";
        actionIconAsset = string.Empty;
        quantity = 0;
    }

    #endregion
}
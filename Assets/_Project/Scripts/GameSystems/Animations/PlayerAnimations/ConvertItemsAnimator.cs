
using System.Collections;
using BitCraft.Spacetime;
using SpacetimeDB;

public class ConvertItemsAnimator : AbstractPlayerActionAnimator
{
    public override bool IsLoopingAnimator => true;

    public override bool Animates(PlayerActionType playerActionType)
    {
        return playerActionType == PlayerActionType.ConvertItems;
    }

    public override bool Animates(Reducer reducer)
    {
        return reducer is Reducer.ItemConvertStart;
    }

    protected override PlayerActionLayer GetLayer()
    {
        return PlayerActionType.ConvertItems.GetLayer();
    }

    public override bool LocalPlayerOutcomeWasCancelled(Reducer reducer)
    {
        if (!Animates(reducer))
        {
            return false;
        }
        return !RequestManager.Shared.IsQueued(PlayerActionType.ConvertItems);
    }

    public override ProgressBarInfo? ProgressBar(Reducer reducer, Player player)
    {
        var request = ((Reducer.ItemConvertStart)reducer).Request;
        var recipe = SpacetimeService.conn.Db.ItemConversionRecipeDesc.Id.Find((int)request.ConversionRecipeId);
        return new ProgressBarInfo
        {
            seconds = (float)(recipe?.TimeCost ?? 0) * request.Count,
            description = recipe?.StringContext ?? "None",
        };
    }
}
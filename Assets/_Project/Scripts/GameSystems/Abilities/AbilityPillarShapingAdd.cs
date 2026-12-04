using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityPillarShapingAdd : AbilityBase
{
    public override string Title => $"Add Pillar Shaping";  // Not showing this

    private FloatHexTile _target;
    protected override FloatHexTile Target => _target;

    protected override float ActivationRange => Cheat ? float.MaxValue : 2f;

    private int PillarShapingId { get; set; }
    private bool Cheat { get; set; }

    public AbilityPillarShapingAdd(FloatHexTile target, int pillarShapingId, bool cheat = false)
    {
        _target = target;
        PillarShapingId = pillarShapingId;
#if !BITCRAFT_PRODUCTION
        Cheat = cheat;
#endif
    }

    public override bool Evaluate(out string errorMessage)
    {
        // Exceptionally, all the error messages need to return an error message since this is created from
        // the build window and the pavement options are always visible (therefore IsEnable always return true)

        if (!Cheat)
        {
            if (Player.Local.Deployable != null)
            {
                // No pillarshaping in a deployable
                errorMessage = "You cannot add pillar decoration from a deployable";
                return false;
            }

            if (Player.Local.InCombat)
            {
                errorMessage = "Cannot add pillar decoration when fighting";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
#if !BITCRAFT_PRODUCTION
        if (Cheat)
        {
            RequestManager.Shared.CheatPillarShapingPlace(Target.ParentLargeTile, PillarShapingId);
            return;
        }
#endif
        RequestManager.Shared.PlacePillarShaping(Target.ParentLargeTile, PillarShapingId);
    }

    public override ContextualEntry ToContextual()
    {
        return CreateContextual(interruptMove: true, showErrorBanner: true, priority: -300);
    }
}
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System;
using System.Linq;

public class AbilityBuildingReportName : AbilityBase
{
    public override string Title
    {
        get
        {
            var desc = BuildingState.Description;
            if (desc.HasCategory(BuildingCategory.ClaimTotem))
            {
                return "Report Claim Name";
            }
            if (PlayerNoteState.TryGet(BuildingEntityId, out var playerNoteState))
            {
                return "Report Sign Text";
            }
            return "Report Building Name";
        }
    }

    private ulong BuildingEntityId { get; set; }

    private BuildingState BuildingState => BuildingState.Get(BuildingEntityId);

    public AbilityBuildingReportName(ulong buildingEntityId)
    {
        BuildingEntityId = buildingEntityId;
    }

    public override bool IsEnabled()
    {
        if (BuildingState == null)
        {
            // Not a building
            return false;
        }

        return true;
    }


    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        var building = BuildingState;
        var reportContextType = ReportContextTypeCode.BuildingName;
        var entityName = building.Description.Name;
        var entityId = building.EntityId;
        if (building.Description.HasCategory(BuildingCategory.ClaimTotem))
        {
            reportContextType = ReportContextTypeCode.ClaimName;
            var reportedClaim = ClaimState.Get(building.ClaimEntityId);
            entityName = reportedClaim.Name;
            entityId = reportedClaim.EntityId;
        }
        else if (PlayerNoteState.TryGet(building.EntityId, out var playerNoteState))
        {
            reportContextType = ReportContextTypeCode.SignText;
            entityName = playerNoteState.Text;
            entityId = playerNoteState.EntityId;
        }
        else if (BuildingNicknameState.TryGet(building.EntityId, out var buildingNameState))
        {
            if (!string.IsNullOrEmpty(buildingNameState.Nickname))
            {
                entityName = buildingNameState.Nickname;
            }
        }

        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new PlayerReport.Takeover
            {
                entityId = entityId,
                message = entityName,
                reportContextTypeCode = reportContextType
            });
        }
    }

    public override ContextualEntry ToContextual()
    {
        // Not defaultable, but above all debug and cheat options
        return CreateContextual(priority: -2);
    }

}
using BitCraft;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI.MemoryManagement;
using System.Collections.Generic;
using System.Linq;

public class AbilityPlayerReport : AbilityBase
{
    public override string Title => $"Report {{0}} ({{1}})|~{I18N.DontLocalize(PlayerUsernameState.CensoredUsername)}|~{PlayerState.Level}";

    private ulong PlayerEntityId { get; set; }

    private PlayerUsernameState PlayerUsernameState => PlayerUsernameState.Get(PlayerEntityId);

    private PlayerState PlayerState => PlayerState.Get(PlayerEntityId);

    public AbilityPlayerReport(ulong playerEntityId)
    {
        PlayerEntityId = playerEntityId;
    }

    public override bool IsEnabled()
    {
        if (PlayerEntityId == Player.LocalEntityId || PlayerState == null)
        {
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
        using (ManagedContext.New())
        {
            UIState.ShowTakeover(new PlayerReport.Takeover
            {
                entityId = PlayerEntityId,
                reportContextTypeCode = ReportContextTypeCode.Player
            });
        }
    }
    public override ContextualEntry ToContextual()
    {
        return CreateContextual(priority: -400);
    }
}
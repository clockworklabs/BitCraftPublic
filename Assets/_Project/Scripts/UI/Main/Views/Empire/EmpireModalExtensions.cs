using System;

namespace BitCraft.UI.Randy
{
    public static class EmpireModalExtensions
    {
        public static string GetTitle(this EmpireModal.Tab tab) => tab switch
        {
            EmpireModal.Tab.Summary => "Summary",
            EmpireModal.Tab.Authorities => "Authorities",
            EmpireModal.Tab.Contributions => "Contributions",
            EmpireModal.Tab.Nodes => "Nodes",
            EmpireModal.Tab.Blacklist => "Blocklist",
            _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, null)
        };
    }
}
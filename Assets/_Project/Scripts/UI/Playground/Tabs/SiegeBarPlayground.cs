using RishUI;
using RishUI.MemoryManagement;
using SiegeBar = BitCraft.UI.Randy.WatchtowerModal.SiegeBar;

namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab SiegeBarTab => new Tab { title = "Progress Bar", modalContent = SiegeBarPlayground.Create() };

        public partial class SiegeBarPlayground : RishElement
        {
            protected override Element Render() => VStack.Create(
                gap: 4,
                children: new Children
                {
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Defender, attackCharge: 6000, towerEnergy: 9000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Attacker, attackCharge: 6000, towerEnergy: 9000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Defender, attackCharge: 6000, towerEnergy: 14000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Attacker, attackCharge: 6000, towerEnergy: 14000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Defender, attackCharge: 16000, towerEnergy: 9000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Attacker, attackCharge: 16000, towerEnergy: 9000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Defender, attackCharge: 16000, towerEnergy: 14000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Attacker, attackCharge: 16000, towerEnergy: 14000, nextBattleEnergy: 3000),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Defender, attackCharge: 5967, towerEnergy: 6237, nextBattleEnergy: 326),
                    SiegeBar.Create(side: WatchtowerModal.SiegeSide.Attacker, attackCharge: 5967, towerEnergy: 6237, nextBattleEnergy: 326)
                });
        }
    }
}
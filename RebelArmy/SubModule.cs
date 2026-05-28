using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace RebelArmy;

public class SubModule : MBSubModuleBase
{
    protected override void OnGameStart(Game game, IGameStarter gameStarter)
    {
        if (game.GameType is Campaign && gameStarter is CampaignGameStarter starter)
        {
            starter.AddBehavior(new RebelArmyBehavior());
            starter.AddBehavior(new RebelArmyAiBehavior());
        }
    }
}

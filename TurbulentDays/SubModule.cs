using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace TurbulentDays;

public class SubModule : MBSubModuleBase
{
    protected override void OnGameStart(Game game, IGameStarter gameStarter)
    {
        if (game.GameType is Campaign && gameStarter is CampaignGameStarter starter)
        {
            starter.AddBehavior(new TurbulentDaysBehavior());
        }
    }
}

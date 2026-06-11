using SandBox;

using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace BannerlordPlayerSettlement.Behaviours
{
    public class PlayerCultureSwitchBehaviour : CampaignBehaviorBase
    {
        private bool _switched;

        public override void RegisterEvents()
        {
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(
                this, new System.Action<CampaignGameStarter>(OnNewGameCreated));
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(
                this, new System.Action<CampaignGameStarter>(OnSessionLaunched));
        }

        public override void SyncData(IDataStore dataStore)
        {
            dataStore.SyncData("_liuminCultureSwitched", ref _switched);
        }

        private void OnNewGameCreated(CampaignGameStarter starter)
        {
            SwitchCulture();
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            SwitchCulture();
        }

        private void SwitchCulture()
        {
            if (_switched) return;

            var liumin = MBObjectManager.Instance.GetObject<CultureObject>("liumin");
            if (liumin == null) return;

            if (Clan.PlayerClan != null)
            {
                Clan.PlayerClan.Culture = liumin;
            }

            _switched = true;
        }
    }
}

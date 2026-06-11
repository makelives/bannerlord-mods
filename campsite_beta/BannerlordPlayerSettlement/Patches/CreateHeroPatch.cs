using BannerlordPlayerSettlement.Utils;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace BannerlordPlayerSettlement.Patches
{
    [HarmonyPatch]
    public static class CreateHeroPatch
    {
        [HarmonyTargetMethod]
        public static System.Reflection.MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(HeroCreator), "CreateHero");
        }

        [HarmonyPrefix]
        public static bool Prefix(CharacterObject character, bool useCharacterAsTemplate, CampaignTime birthDay, CampaignTime deathDay)
        {
            if (character == null)
            {
                LogManager.EventTracer.Trace("[CreateHero] character 为 null!");
                return false;
            }

            LogManager.EventTracer.Trace($"[CreateHero] character={character.StringId} culture={character.Culture?.StringId} occupation={character.Occupation} isTemplate={character.IsTemplate}");
            return true;
        }
    }
}

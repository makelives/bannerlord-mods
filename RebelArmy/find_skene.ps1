Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.Core.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.Library.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.ObjectSystem.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.CampaignSystem.dll"

$all = [TaleWorlds.CampaignSystem.CharacterObject]::All
Write-Host "Total troops: $($all.Count)"

# Search with broader match
foreach ($c in $all) {
    $name = $c.Name.ToString()
    $sid = $c.StringId
    if ($sid -match 'skene' -or $name -match 'ske' -or $sid -match 'ske') {
        Write-Host "StringId: $sid | Name: $name | Tier: $($c.Tier) | IsBasic: $($c.IsBasicTroop) | Culture: $($c.Culture.StringId)"
    }
}
Write-Host "Done searching for 'ske' pattern"

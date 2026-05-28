Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.Core.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.Library.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.ObjectSystem.dll"
Add-Type -Path "E:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord\bin\Win64_Shipping_Client\TaleWorlds.CampaignSystem.dll"

$all = [TaleWorlds.CampaignSystem.CharacterObject]::All
Write-Host "Total troops: $($all.Count)"

# Search for "guardian" in StringId
foreach ($c in $all) {
    $sid = $c.StringId.ToLower()
    $name = $c.Name.ToString().ToLower()
    if ($sid.Contains("guardian") -or $name.Contains("guardian")) {
        Write-Host "StringId: $($c.StringId)"
        Write-Host "Name: $($c.Name)"
        Write-Host "Occupation: $($c.Occupation)"
        Write-Host "IsBasicTroop: $($c.IsBasicTroop)"
        Write-Host "IsTemplate: $($c.IsTemplate)"
        Write-Host "IsRegular: $($c.IsRegular)"
        Write-Host "Culture: $($c.Culture.StringId)"
        Write-Host "Tier: $($c.Tier)"
        Write-Host "---"
    }
}
Write-Host "Done"

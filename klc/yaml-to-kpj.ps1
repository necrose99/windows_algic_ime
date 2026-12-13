## yaml-to-kpj.ps1
# Core mapping loop inside yaml-to-kpj.ps1
param([string]$YamlPath = (Join-Path $PSScriptRoot "..\algic.yaml"), [string]$OutDir = ".\keyman_out")
Import-Module powershell-yaml
$doc = Get-Content -Raw $YamlPath -Encoding UTF8 | ConvertFrom-Yaml

$vkMap = @{ "'" = "K_QUOTE"; "." = "K_PERIOD"; "8" = "K_8"; "`" = "K_BKQUOTE" }
foreach ($pair in $mergedRules.GetEnumerator()) {
    $k = $pair.Key.Trim(); $v = $pair.Value.Trim()
    if ($k.Length -eq 2) {
        $kmnRules += "`"$($k[0])`" + '$($k[1])' > '$v'"
    } elseif ($k -cmatch '^[A-Z]$') {
        $kmnRules += "+ [SHIFT RALT K_$k] > '$v'"
    } elseif ($k -cmatch '^[a-z]$') {
        $kmnRules += "+ [RALT K_$($k.ToUpper())] > '$v'"
    } elseif ($vkMap.ContainsKey($k)) {
        $kmnRules += "+ [RALT $($vkMap[$k])] > '$v'"
    }
}

## split-algic.ps1
<#
.SYNOPSIS
  Slices algic.yaml by dialect group or ISO code and generates a Windows .klc keyboard definition.
.EXAMPLE
  .\split-algic.ps1 -Group central -OutDir .\dist
  .\split-algic.ps1 -Iso mia -EmitKlc -OutDir .\dist
#>
param(
    [string]$YamlPath = ".\algic.yaml",
    [string]$Group = "",      # e.g. plains, central, eastern, western_algic, proto_language
    [string]$Iso = "",        # e.g. mia, pot, sac, sjw
    [switch]$EmitKlc,
    [string]$OutDir = ".\out"
)

if (-not (Get-Module -ListAvailable -Name powershell-yaml)) {
    Install-Module -Name powershell-yaml -Scope CurrentUser -Force
}
Import-Module powershell-yaml

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$data = Get-Content -Raw -Path $YamlPath -Encoding UTF8 | ConvertFrom-Yaml

# 1. Determine target ISO codes from -Group or -Iso
$targetIsos = @()
if ($Group -and $data.ime_dialect_settings.ContainsKey($Group)) {
    $targetIsos += $data.ime_dialect_settings[$Group].Keys
}
if ($Iso) {
    $targetIsos += $Iso
}
if ($targetIsos.Count -eq 0) {
    foreach ($g in $data.ime_dialect_settings.Keys) {
        $targetIsos += $data.ime_dialect_settings[$g].Keys
    }
}

# 2. Export subset algic.yaml
$subset = [ordered]@{
    ime_dialect_settings = [ordered]@{}
    key_mappings         = [ordered]@{}
}
foreach ($g in $data.ime_dialect_settings.Keys) {
    if (-not $Group -or $g -eq $Group) {
        $subset.ime_dialect_settings[$g] = $data.ime_dialect_settings[$g]
    }
}
foreach ($code in ($targetIsos | Select-Object -Unique)) {
    if ($data.key_mappings.ContainsKey($code)) {
        $subset.key_mappings[$code] = $data.key_mappings[$code]
    }
}

$tag = if ($Iso) { $Iso } elseif ($Group) { $Group } else { "all" }
$subYamlPath = Join-Path $OutDir "algic_$tag.yaml"
ConvertTo-Yaml $subset | Set-Content -Path $subYamlPath -Encoding UTF8
Write-Host "[+] Wrote subset YAML: $subYamlPath"

# 3. Optional: Emit Windows .klc definition (for MSKLC / kbdutool.exe + Windows OSK)
if ($EmitKlc -and $Iso -and $data.key_mappings.ContainsKey($Iso)) {
    $map = $data.key_mappings[$Iso]
    $klcPath = Join-Path $OutDir "algic_$Iso.klc"

    # Base US-QWERTY scan codes with AltGr (State 6) & Shift+AltGr (State 7) slots
    $rows = @(
        @{ sc="1e"; vk="A"; cap=1; lo="a"; hi="A" },
        @{ sc="2e"; vk="C"; cap=1; lo="c"; hi="C" },
        @{ sc="12"; vk="E"; cap=1; lo="e"; hi="E" },
        @{ sc="17"; vk="I"; cap=1; lo="i"; hi="I" },
        @{ sc="18"; vk="O"; cap=1; lo="o"; hi="O" },
        @{ sc="1f"; vk="S"; cap=1; lo="s"; hi="S" },
        @{ sc="14"; vk="T"; cap=1; lo="t"; hi="T" },
        @{ sc="16"; vk="U"; cap=1; lo="u"; hi="U" },
        @{ sc="2c"; vk="Z"; cap=1; lo="z"; hi="Z" }
    )

    $klcLines = @(
        "KBD`talgic$Iso`t`"Algic ($Iso) - Custom Layout`"",
        "COPYRIGHT`t`"(c) 2026 necrose99`"",
        "COMPANY`t`"algic_ibus`"",
        "LOCALENAME`t`"en-US`"",
        "LOCALEID`t`"00000409`"",
        "VERSION`t1.0",
        "",
        "SHIFTSTATE",
        "0`t//Column 4 : Unshifted",
        "1`t//Column 5 : Shifted",
        "2`t//Column 6 : Ctrl",
        "6`t//Column 7 : AltGr (Right Alt)",
        "7`t//Column 8 : Shift + AltGr",
        "",
        "LAYOUT`t`t;an extra '@' at the end is a dead key"
    )

    foreach ($r in $rows) {
        $altLo = if ($map.ContainsKey($r.lo)) { "{0:x4}" -f [int][char]$map[$r.lo].Trim() } else { "-1" }
        $altHi = if ($map.ContainsKey($r.hi)) { "{0:x4}" -f [int][char]$map[$r.hi].Trim() } else { "-1" }
        $klcLines += "$($r.sc)`t$($r.vk)`t$($r.cap)`t$($r.lo)`t$($r.hi)`t-1`t$altLo`t$altHi"
    }
    $klcLines += "ENDKBD"

    $klcLines -join "`r`n" | Set-Content -Path $klcPath -Encoding Unicode
    Write-Host "[+] Wrote Windows .klc definition: $klcPath"
}

#### fix me patch... 
[string]$YamlPath = (Join-Path $PSScriptRoot "..\algic.yaml")
# Inside the -EmitKlc block, iterate over ($targetIsos | Select-Object -Unique):
foreach ($code in ($targetIsos | Select-Object -Unique)) {
    if ($EmitKlc -and $data.key_mappings.ContainsKey($code)) { ... }
}

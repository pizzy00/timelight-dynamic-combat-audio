# Writes TimeLightDynamicCombatAudio.mod: an empty Kenshi FCS data file (format 16, no records).
param([string]$Out = "TimeLightDynamicCombatAudio.mod")
$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
function Put([string]$s) { $b = [System.Text.Encoding]::UTF8.GetBytes($s); $bw.Write([int]$b.Length); $bw.Write($b) }
$bw.Write([int]16)
$bw.Write([int]2)
Put "TimeLight"
Put "TimeLight Dynamic Combat Audio [MeitouClient Only] $((Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'meitou.json') | ConvertFrom-Json).version) (Beta / WIP): Real-time procedural sword swings, warm forged-steel clashes, arrow/bolt/harpoon acoustics, sex/race battle voices, creature combat foley, game-speed varispeed slow-mo, TTS voice ducking, and Wwise town hammer/lockpick mute firewall. Settings > Mods or console: combataudio. GPL-3.0-or-later."
Put ""
Put ""
$bw.Write([int]0)
$bw.Write([int]0)
$bw.Flush()
[System.IO.File]::WriteAllBytes($Out, $ms.ToArray())
Write-Output ("wrote " + $Out + " (" + $ms.Length + " bytes)")

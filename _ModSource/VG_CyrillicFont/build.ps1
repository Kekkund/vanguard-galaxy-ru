# Сборка плагина VG_CyrillicFont через встроенный csc.exe (.NET Framework).
# Запуск:  pwsh -File build.ps1   (или правой кнопкой → Run with PowerShell)
$game = "D:\SteamLibrary\steamapps\common\Vanguard Galaxy"
$m    = "$game\VanguardGalaxy_Data\Managed"
$core = "$game\BepInEx\core"
$src  = "$PSScriptRoot\Plugin.cs"
$out  = "$game\BepInEx\plugins\VG_CyrillicFont.dll"
$csc  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

$refs = @(
  "$m\mscorlib.dll","$m\netstandard.dll","$m\System.dll","$m\System.Core.dll","$m\System.Runtime.dll",
  "$core\BepInEx.dll",
  "$m\UnityEngine.CoreModule.dll","$m\UnityEngine.dll","$m\UnityEngine.TextRenderingModule.dll",
  "$m\UnityEngine.TextCoreTextEngineModule.dll","$m\UnityEngine.TextCoreFontEngineModule.dll",
  "$m\UnityEngine.UI.dll","$m\UnityEngine.UIModule.dll",
  "$m\UnityEngine.InputLegacyModule.dll",
  "$m\Unity.TextMeshPro.dll"
)
$argList = @("/nostdlib+","/noconfig","/target:library","/out:$out")
foreach ($r in $refs) { $argList += "/r:$r" }
$argList += $src

& $csc $argList
if (Test-Path $out) { Write-Host "OK: $out" } else { Write-Host "BUILD FAILED" }

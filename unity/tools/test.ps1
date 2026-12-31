# Runs every test: Edit Mode by default, or -Mode PlayMode for the played round (about 40 seconds). Close the Unity editor first: only one copy can open the project.
param([string]$Mode = "EditMode")
$project = Split-Path $PSScriptRoot; $out = Join-Path $env:TEMP "sand-tilt-tests-$PID.xml"
$unity = "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe"
$run = Start-Process $unity -ArgumentList "-batchmode -projectPath `"$project`" -runTests -testPlatform $Mode -testResults `"$out`" -logFile `"$out.log`"" -PassThru -Wait
if (-not (Test-Path $out)) { "No result, see $out.log"; exit 1 }
[xml]$xml = Get-Content $out
$xml.SelectNodes("//test-case") | ForEach-Object { "$($_.result)  $($_.name)"; if ($_.failure) { $_.failure.message.InnerText } }
Select-String -Path "$out.log" -Pattern "^SOUND|error CS" | Select-Object -ExpandProperty Line -Unique
exit $run.ExitCode

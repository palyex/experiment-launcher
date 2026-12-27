$k = Get-ItemProperty HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*, HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\* -ErrorAction SilentlyContinue | Where-Object DisplayName -like 'VYRA*' | Select-Object -First 1
$dir = ($k.UninstallString -replace '^"?(.*)\\[^\\]*\.exe.*$', '$1')
$exe = if ($dir -and (Test-Path "$dir\VYRA.exe")) { "$dir\VYRA.exe" }
Write-Host "=== DIAGNOSTIC VYRA 2 ===" -ForegroundColor Red
"Version : $($k.DisplayVersion)   Dossier : $dir   VYRA.exe présent : $([bool]$exe)"
"Fichiers : $((Get-ChildItem $dir -ErrorAction SilentlyContinue).Name -join ', ')"
"Windows : $((Get-CimInstance Win32_OperatingSystem).Caption) $((Get-CimInstance Win32_OperatingSystem).BuildNumber) $env:PROCESSOR_ARCHITECTURE"
"Carte graphique : $((Get-CimInstance Win32_VideoController).Name -join ' / ')"
"Contrôle intelligent (0 non, 1 oui, 2 évaluation) : $((Get-ItemProperty HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy).VerifiedAndReputablePolicyState)"
"Antivirus : $((Get-CimInstance -Namespace root/SecurityCenter2 -ClassName AntiVirusProduct -ErrorAction SilentlyContinue).displayName -join ' / ')"
$t = (Get-Date).AddDays(-1)
if ($exe) { foreach ($a in '--essai', '--disable-gpu', '--no-sandbox') { $p = Start-Process $exe -ArgumentList $a -PassThru; $null = $p.Handle; Start-Sleep 8; "Essai $a : fermé = $($p.HasExited), code = $($p.ExitCode)"; Stop-Process -Name VYRA -Force -ErrorAction SilentlyContinue; Start-Sleep 1 } }
"--- Journal de VYRA"; Get-Content "$env:APPDATA\Experiment Launcher\demarrage.log" -Encoding UTF8 -Tail 12 -ErrorAction SilentlyContinue
"--- Blocages de Windows"; Get-WinEvent -FilterHashtable @{ LogName = 'Microsoft-Windows-CodeIntegrity/Operational'; StartTime = $t } -ErrorAction SilentlyContinue | Where-Object Message -match 'VYRA' | Select-Object -First 3 | ForEach-Object { "$($_.Id) $($_.Message)" }
"--- Plantages"; Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Id = 1000, 1001; StartTime = $t } -ErrorAction SilentlyContinue | Where-Object Message -match 'VYRA' | Select-Object -First 3 | ForEach-Object { "$($_.TimeCreated) " + ((($_.Message -split "`n") | Select-Object -First 9) -join " ") }
"--- Antivirus"; Get-WinEvent -FilterHashtable @{ LogName = 'Microsoft-Windows-Windows Defender/Operational'; Id = 1006, 1015, 1116, 1117, 1121; StartTime = $t } -ErrorAction SilentlyContinue | Select-Object -First 3 | ForEach-Object { "$($_.TimeCreated) $($_.Id) " + ((($_.Message -split "`n") | Where-Object { $_ -match 'Nom|Name|Chemin|Path|Action' } | Select-Object -First 5) -join " ") }
"--- Rapports : $((Get-ChildItem "$env:APPDATA\Experiment Launcher\Crashpad\reports" -ErrorAction SilentlyContinue).Count)"
Write-Host "=== FIN : envoie une photo de tout ce texte ===" -ForegroundColor Red

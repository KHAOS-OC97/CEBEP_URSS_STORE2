using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using CEBEP.URSS.Store.Core.Models;

namespace CEBEP.URSS.Store.Core.Optimize;

public interface IOptimizationService
{
    Task<bool> SetPowerPlanAsync(string schemeGuid);
    Task<bool> RunSfcAsync();
    Task<bool> RunDismAsync();
    Task<bool> RunDefragAsync();
    Task<bool> RunWinsatAsync(char driveLetter = 'C');
    Task<bool> ApplyNetTuningAsync(string mode); // "apply" or "undo"
}

public sealed class OptimizationService : IOptimizationService
{
    private readonly ILogger<OptimizationService> _logger;

    public OptimizationService(ILogger<OptimizationService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SetPowerPlanAsync(string schemeGuid)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powercfg.exe",
                Arguments = $"/setactive {schemeGuid}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            var process = Process.Start(psi);
            await process!.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set power plan {SchemeGuid}", schemeGuid);
            return false;
        }
    }

    public async Task<bool> RunSfcAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/k sfc /scannow",
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true; // Não esperamos, pois abre janela interativa
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run SFC");
            return false;
        }
    }

    public async Task<bool> RunDismAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/k DISM /Online /Cleanup-Image /RestoreHealth",
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run DISM");
            return false;
        }
    }

    public async Task<bool> RunDefragAsync()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "defrag.exe",
                Arguments = "/C /O /U /V",
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run defrag");
            return false;
        }
    }

    public async Task<bool> RunWinsatAsync(char driveLetter = 'C')
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/k winsat disk -drive {driveLetter}",
                UseShellExecute = true,
                Verb = "runas"
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to run WinSAT");
            return false;
        }
    }

    public async Task<bool> ApplyNetTuningAsync(string mode)
    {
        // Esta operação requer PowerShell elevado e lógica complexa
        // O script original faz isso via processo separado elevado
        // Aqui geramos o script e executamos elevado
        try
        {
            var script = GenerateNetTuningScript(mode);
            var encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -EncodedCommand {encoded}",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            };
            var process = Process.Start(psi);
            await process!.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to apply net tuning");
            return false;
        }
    }

    private string GenerateNetTuningScript(string mode)
    {
        // Script PowerShell adaptado do original para otimização de rede
        return $@"
$ErrorActionPreference = 'Stop'
$key = 'HKLM:\SOFTWARE\CEBEP\Rede'
$off = '*LsoV2IPv4', '*LsoV2IPv6', '*EEE', 'EEE', 'AdvancedEEE', 'EnableGreenEthernet', 'GigaLite', 'PowerSavingMode'
$report = @()

function Wait-Link($Name) {{
    foreach ($i in 1..30) {{
        Start-Sleep 1
        $n = Get-NetAdapter -Name $Name
        if ($n.Status -eq 'Up') {{ return $n }}
    }}
}}

try {{
    if (-not (Test-Path $key)) {{ New-Item $key -Force | Out-Null }}
    $adapters = @(Get-NetAdapter -Physical | Where-Object {{ $_.MediaType -eq '802.3' -and $_.Status -ne 'Disabled' -and ('{mode}' -eq 'undo' -or $_.Status -eq 'Up') }})
    if (-not $adapters) {{ throw 'Nenhuma placa de rede a cabo conectada. Estes ajustes não valem para Wi-Fi.' }}
    
    foreach ($a in $adapters) {{
        $props = @(Get-NetAdapterAdvancedProperty -Name $a.Name)
        $changed = 0
        $speed = $null
        
        if ('{mode}' -eq 'undo') {{
            foreach ($p in $props) {{
                $id = ""$($a.InterfaceGuid)|$($p.RegistryKeyword)"".Replace('*', '_')
                $old = (Get-ItemProperty $key).$id
                if ($null -eq $old) {{ continue }}
                $p | Set-NetAdapterAdvancedProperty -RegistryValue $old -NoRestart
                Remove-ItemProperty $key -Name $id
                $changed++
            }}
        }} else {{
            foreach ($p in $props) {{
                $word = $p.RegistryKeyword
                $value = $null
                
                if ($off -contains $word) {{
                    if (@($p.ValidRegistryValues) -contains '0') {{ $value = '0' }}
                }}
                elseif ($word -eq '*SpeedDuplex') {{
                    $best = 0
                    $labels = @($p.ValidDisplayValues)
                    $codes = @($p.ValidRegistryValues)
                    for ($i = 0; $i -lt $labels.Count; $i++) {{
                        if ($labels[$i] -match 'full|complet' -and $labels[$i] -match '([\d.,]+)\s*([GM])') {{
                            $rate = [double]::Parse($Matches[1].Replace(',', '.'), [Globalization.CultureInfo]::InvariantCulture)
                            if ($Matches[2] -eq 'G') {{ $rate *= 1000 }}
                            if ($rate -gt $best) {{ $best = $rate; $value = $codes[$i] }}
                        }}
                    }}
                }}
                
                $now = ""$(@($p.RegistryValue)[0])""
                if ($null -eq $value -or $now -eq ""$value"") {{ continue }}
                
                $id = ""$($a.InterfaceGuid)|$word"".Replace('*', '_')
                if ($null -eq (Get-ItemProperty $key).$id) {{ New-ItemProperty $key -Name $id -Value $now | Out-Null }}
                $p | Set-NetAdapterAdvancedProperty -RegistryValue $value -NoRestart
                $changed++
                
                if ($word -eq '*SpeedDuplex') {{ $speed = @{{ prop = $p; old = $now; id = $id }} }}
            }}
        }}
        
        if ($changed) {{
            Restart-NetAdapter -Name $a.Name
            $link = Wait-Link $a.Name
            
            if ($speed -and (-not $link -or $link.Speed -lt $a.Speed)) {{
                $speed.prop | Set-NetAdapterAdvancedProperty -RegistryValue $speed.old -NoRestart
                Remove-ItemProperty $key -Name $speed.id
                Restart-NetAdapter -Name $a.Name
                [void](Wait-Link $a.Name)
                $changed--
                $report += ""$($a.Name): a velocidade fixa não funcionou no seu cabo ou roteador e foi desfeita.""
            }}
        }}
        
        $report += ""$($a.Name): $changed ajuste(s) $(if ('{mode}' -eq 'undo') {{ 'restaurado(s)' }} else {{ 'aplicado(s)' }}).""
    }}
}} catch {{ $report += ""Erro: $($_.Exception.Message)"" }}

[void][Windows.MessageBox]::Show(($report -join ""`n""), 'CEBEP | Internet')
";
    }
}
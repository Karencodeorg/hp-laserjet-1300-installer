using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace KarenCodeInstaller.Services;

public enum InstallMode
{
    UsbAuto,
    NetworkTcpIp
}

public sealed class SystemCheckResult
{
    public string OsDisplay { get; init; } = "";
    public bool IsSupportedOs { get; init; }
    public bool Is64Bit { get; init; }
    public bool SpoolerRunning { get; init; }
    public bool PrinterDetected { get; init; }
    public string DetectedDeviceSummary { get; init; } = "";
    public List<string> AvailableUsbPorts { get; init; } = new();
}

public sealed class InstallOptions
{
    public InstallMode Mode { get; set; } = InstallMode.UsbAuto;
    public string PrinterName { get; set; } = "HP LaserJet 1300";
    public string UsbPort { get; set; } = "USB001";
    public string NetworkIp { get; set; } = "";
    public bool SetAsDefault { get; set; } = true;
    public bool PrintTestPage { get; set; } = false;
}

public sealed class DriverInstallerService
{
    public const string DriverModelName = "HP Universal Printing PCL 5";
    public const string InboxDriverName = "hp LaserJet 1300 PCL 5";
    public const string MainInfName = "hpcu180t.inf";
    public const string Dot4InfName = "hpzid4vp.inf";
    public const string ProductVersion = "11.0.0";

    public event Action<string>? LogReceived;
    public event Action<int, string>? ProgressChanged;

    public static readonly string LogFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "KarenCode", "LaserJet1300", "install.log");

    private void Log(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        LogReceived?.Invoke(line);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogFilePath)!);
            File.AppendAllText(LogFilePath, line + Environment.NewLine, Encoding.UTF8);
        }
        catch { /* logging must never break install */ }
    }

    private void Report(int percent, string status) => ProgressChanged?.Invoke(percent, status);

    public async Task<SystemCheckResult> InspectSystemAsync(CancellationToken ct = default)
    {
        string osName = "Windows";
        int build = 0;
        string displayVer = "";

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key != null)
            {
                osName = key.GetValue("ProductName")?.ToString() ?? "Windows";
                displayVer = key.GetValue("DisplayVersion")?.ToString()
                             ?? key.GetValue("ReleaseId")?.ToString()
                             ?? "";
                if (int.TryParse(key.GetValue("CurrentBuildNumber")?.ToString(), out int b))
                {
                    build = b;
                    if (build >= 22000 && osName.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
                        osName = osName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
                }
            }
        }
        catch { /* fallback */ }

        string osDisplay = build > 0
            ? $"{osName} {(string.IsNullOrEmpty(displayVer) ? "" : displayVer + " ")}(Build {build})"
            : Environment.OSVersion.VersionString;

        bool is64 = Environment.Is64BitOperatingSystem;
        bool isSupported = is64 && (build == 0 || build >= 10240);

        var spoolerOut = await RunProcessAsync("sc.exe", "query spooler", ct);
        bool spoolerRunning = spoolerOut.Output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase);

        string psScript = @"
$pnp = Get-PnpDevice -PresentOnly -ErrorAction SilentlyContinue |
    Where-Object { $_.InstanceId -match 'La8535|La3E2E|1300|VID_03F0&PID_1017|VID_03F0&PID_1117' -or $_.FriendlyName -match '1300' }
$devs = $pnp | Select-Object -ExpandProperty FriendlyName -Unique
$matchedPorts = @()
foreach ($d in $pnp) {
    $regParam = ""HKLM:\SYSTEM\CurrentControlSet\Enum\$($d.InstanceId)\Device Parameters""
    if (Test-Path $regParam) {
        $pn = (Get-ItemProperty -Path $regParam -ErrorAction SilentlyContinue).PortName
        if ($pn) { $matchedPorts += $pn }
    }
    if ($d.InstanceId -match '((?:DOT4_|USB)\d+)$') { $matchedPorts += $Matches[1] }
}
$dot4Ports = @(Get-PrinterPort -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^DOT4_\d+' } | Select-Object -ExpandProperty Name)
$usbPorts  = @(Get-PrinterPort -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '^USB\d+' -and $_.Description -match 'USB|Virtual|LaserJet|Hewlett' } | Select-Object -ExpandProperty Name)
$matchedDot4 = @($matchedPorts | Where-Object { $_ -match '^DOT4_' })
$matchedUsb  = @($matchedPorts | Where-Object { $_ -notmatch '^DOT4_' })
$finalMatched = @($matchedDot4) + @($dot4Ports) + @($matchedUsb)
$allPorts = @($dot4Ports) + @($usbPorts)
Write-Output '---DEVS---'
$devs | ForEach-Object { Write-Output $_ }
Write-Output '---MATCHED_PORTS---'
$finalMatched | Select-Object -Unique | ForEach-Object { Write-Output $_ }
Write-Output '---PORTS---'
$allPorts | Select-Object -Unique | ForEach-Object { Write-Output $_ }
";
        var psRes = await RunPowerShellAsync(psScript, ct);
        var devs = new List<string>();
        var matchedPorts = new List<string>();
        var ports = new List<string>();
        int section = 0;
        foreach (var raw in psRes.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line == "---DEVS---") { section = 1; continue; }
            if (line == "---MATCHED_PORTS---") { section = 2; continue; }
            if (line == "---PORTS---") { section = 3; continue; }
            if (section == 1 && !string.IsNullOrWhiteSpace(line)) devs.Add(line);
            if (section == 2 && !string.IsNullOrWhiteSpace(line)) matchedPorts.Add(line);
            if (section == 3 && !string.IsNullOrWhiteSpace(line)) ports.Add(line);
        }

        var orderedPorts = matchedPorts.Concat(ports).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (orderedPorts.Count == 0) orderedPorts.Add("USB001");

        string devSummary = devs.Count > 0 ? string.Join(" | ", devs) : "";
        if (matchedPorts.Count > 0 && !string.IsNullOrEmpty(devSummary))
            devSummary += $" ({string.Join(", ", matchedPorts)})";

        return new SystemCheckResult
        {
            OsDisplay = osDisplay.Trim(),
            IsSupportedOs = isSupported,
            Is64Bit = is64,
            SpoolerRunning = spoolerRunning,
            PrinterDetected = devs.Count > 0,
            DetectedDeviceSummary = devSummary,
            AvailableUsbPorts = orderedPorts
        };
    }

    public async Task<(bool Success, string Message)> InstallAsync(InstallOptions options, CancellationToken ct = default)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"KarenCode_LJ1300_{Guid.NewGuid():N}");
        try
        {
            Log($"Karen Code LaserJet 1300 Installer v{ProductVersion}");
            Report(5, "آماده‌سازی فایل‌های درایور...");
            ExtractEmbeddedPayload(tempDir);
            Log($"Payload extracted to: {tempDir}");

            string mainInf = Path.Combine(tempDir, MainInfName);
            if (!File.Exists(mainInf))
                return (false, $"فایل درایور {MainInfName} در بسته یافت نشد.");

            Report(15, "پاک‌سازی صف‌ها و درایورهای قبلی LaserJet 1300...");
            await PreCleanAsync(ct);

            Report(20, "راه‌اندازی Print Spooler...");
            await EnsureSpoolerRunningAsync(ct);

            // DOT4 is the proven working USB stack for LJ1300 on this machine.
            string win10Dot4PrtInf = Path.Combine(tempDir, "dot4_win10", "dot4prt.inf");
            string win10Dot4UsbInf = Path.Combine(tempDir, "dot4_win10", "dot4.inf");
            string dot4Inf = Path.Combine(tempDir, Dot4InfName);
            if (File.Exists(win10Dot4PrtInf) && File.Exists(win10Dot4UsbInf))
            {
                Report(35, "نصب درایور ارتباطی DOT4...");
                Log("Installing DOT4Print (dot4prt.inf)...");
                var d4p = await RunProcessAsync("pnputil.exe", $"/add-driver \"{win10Dot4PrtInf}\" /install", ct, timeoutMs: 45000);
                Log($"pnputil dot4prt exit={d4p.ExitCode}");
                if (!string.IsNullOrWhiteSpace(d4p.Output)) Log(d4p.Output);

                Log("Installing DOT4USB (dot4.inf)...");
                var d4u = await RunProcessAsync("pnputil.exe", $"/add-driver \"{win10Dot4UsbInf}\" /install", ct, timeoutMs: 60000);
                Log($"pnputil dot4.inf exit={d4u.ExitCode}");
                if (!string.IsNullOrWhiteSpace(d4u.Output)) Log(d4u.Output);

                await RunProcessAsync("pnputil.exe", "/scan-devices", ct, timeoutMs: 20000);
                await Task.Delay(5000, ct);
            }
            else if (File.Exists(dot4Inf))
            {
                Report(35, "ثبت درایور DOT4...");
                await RunProcessAsync("pnputil.exe", $"/add-driver \"{dot4Inf}\"", ct, timeoutMs: 45000);
            }

            // Stage Universal WITHOUT /install — /install hangs matching unrelated WSD printers.
            Report(55, "ثبت درایور HP Universal PCL 5...");
            Log($"Staging {MainInfName} (stage-only, no /install)...");
            var pnpRes = await RunProcessAsync("pnputil.exe", $"/add-driver \"{mainInf}\"", ct, timeoutMs: 60000);
            if (!string.IsNullOrWhiteSpace(pnpRes.Output)) Log(pnpRes.Output);

            Report(70, "ثبت درایورها در Print Spooler...");
            await RunPowerShellAsync($"Add-PrinterDriver -Name '{EscapePs(DriverModelName)}' -ErrorAction SilentlyContinue", ct);
            var univOk = await RunPowerShellAsync(
                $"if (Get-PrinterDriver -Name '{EscapePs(DriverModelName)}' -EA SilentlyContinue) {{'OK'}} else {{'NO'}}", ct);
            if (!univOk.Output.Contains("OK"))
            {
                var printUi = await RunProcessAsync(
                    "rundll32.exe",
                    $"printui.dll,PrintUIEntry /ia /m \"{DriverModelName}\" /h \"x64\" /v \"Type 3 - User Mode\" /f \"{mainInf}\" /q",
                    ct);
                Log($"PrintUIEntry /ia exit={printUi.ExitCode}");
            }

            // Inbox driver is the proven printing path with DOT4 + cartridge.
            await RunPowerShellAsync($"Add-PrinterDriver -Name '{EscapePs(InboxDriverName)}' -ErrorAction SilentlyContinue", ct);

            Report(82, "ایجاد صف چاپ روی پورت DOT4...");
            string targetPort = options.UsbPort;
            if (options.Mode == InstallMode.NetworkTcpIp)
            {
                if (string.IsNullOrWhiteSpace(options.NetworkIp))
                    return (false, "آدرس IP پرینتر شبکه وارد نشده است.");
                targetPort = $"IP_{options.NetworkIp.Trim()}";
                string portScript = $@"
if (-not (Get-PrinterPort -Name '{EscapePs(targetPort)}' -EA SilentlyContinue)) {{
    Add-PrinterPort -Name '{EscapePs(targetPort)}' -PrinterHostAddress '{EscapePs(options.NetworkIp.Trim())}' -ErrorAction Stop
}}";
                var portRes = await RunPowerShellAsync(portScript, ct);
                if (portRes.ExitCode != 0)
                    return (false, $"خطا در ایجاد پورت شبکه {targetPort}.");
            }
            else if (string.IsNullOrWhiteSpace(targetPort))
            {
                Log("Detecting live DOT4/USB port...");
                targetPort = await DetectLiveUsbPortAsync(ct) ?? "";
                if (string.IsNullOrWhiteSpace(targetPort))
                {
                    Report(100, "درایور آماده شد؛ پرینتر وصل نیست.");
                    return (true, "درایور ثبت شد، اما پرینتر USB پیدا نشد.\nپرینتر را روشن/وصل کنید و دوباره نصب را بزنید.");
                }
                Log($"Live port: {targetPort}");
            }
            else Log($"Manual port: {targetPort}");

            string printerName = string.IsNullOrWhiteSpace(options.PrinterName) ? "HP LaserJet 1300" : options.PrinterName.Trim();

            // Proven path: inbox PCL5 on DOT4 (what successfully printed). Keep Universal as optional later.
            Log($"Building queue '{printerName}' — prefer inbox PCL5 on '{targetPort}'...");
            string queueScript = $@"
$ErrorActionPreference = 'Continue'
$name = '{EscapePs(printerName)}'
$inbox = '{EscapePs(InboxDriverName)}'
$univ  = '{EscapePs(DriverModelName)}'
$port  = '{EscapePs(targetPort)}'

# Prefer inbox (proven with DOT4); fall back to Universal if inbox missing.
$drv = if (Get-PrinterDriver -Name $inbox -EA SilentlyContinue) {{ $inbox }}
      elseif (Get-PrinterDriver -Name $univ -EA SilentlyContinue) {{ $univ }}
      else {{ throw 'No PCL5 driver registered in spooler.' }}
Write-Output ""Selected driver: $drv""

function Remove-QueueFast([string]$n) {{
    Get-PrintJob -PrinterName $n -EA SilentlyContinue | Remove-PrintJob -EA SilentlyContinue
    Remove-Printer -Name $n -EA SilentlyContinue
}}

# Fast purge of 1300-related queues (avoid long spooler restart loops).
Get-Printer -EA SilentlyContinue | Where-Object {{
    $_.Name -eq $name -or $_.Name -eq $inbox -or $_.Name -match '1300' -or $_.PortName -eq $port
}} | ForEach-Object {{
    Write-Output ""Removing '$($_.Name)' on $($_.PortName)""
    Remove-QueueFast $_.Name
}}

Start-Sleep -Seconds 2
if (-not (Get-PrinterPort -Name $port -EA SilentlyContinue)) {{
    throw ""Port $port not found""
}}

# If PnP already created inbox queue on this port, take it over by recreating cleanly.
Add-Printer -Name $name -DriverName $drv -PortName $port -ErrorAction Stop
Start-Sleep -Seconds 1

$wmi = Get-CimInstance Win32_Printer -EA SilentlyContinue | Where-Object {{ $_.Name -eq $name }}
if ($wmi) {{
    if ($wmi.WorkOffline) {{ Set-CimInstance -InputObject $wmi -Property @{{ WorkOffline = $false }} -EA SilentlyContinue }}
    Invoke-CimMethod -InputObject $wmi -MethodName Resume -EA SilentlyContinue | Out-Null
}}
Get-PrintJob -PrinterName $name -EA SilentlyContinue | Remove-PrintJob -EA SilentlyContinue

$p = Get-Printer -Name $name -ErrorAction Stop
Write-Output ""RESULT: $($p.Name) | $($p.DriverName) | $($p.PortName) | $($p.PrinterStatus) | proc=$($p.PrintProcessor)""
";
            var queueRes = await RunPowerShellAsync(queueScript, ct, timeoutMs: 90000);
            if (!string.IsNullOrWhiteSpace(queueRes.Output)) Log(queueRes.Output);
            if (queueRes.ExitCode != 0 || !queueRes.Output.Contains("RESULT:", StringComparison.Ordinal))
                return (false, $"خطا در ایجاد پرینتر روی پورت {targetPort}.\n{TrimForUi(queueRes.Output)}");

            // Short settle only — do NOT restart USB (that clears DOT4 PortName).
            await Task.Delay(2500, ct);
            await EnsureSpoolerRunningAsync(ct);
            await RunPowerShellAsync($@"
$wmi = Get-CimInstance Win32_Printer -EA SilentlyContinue | Where-Object {{ $_.Name -eq '{EscapePs(printerName)}' }}
if ($wmi) {{
  if ($wmi.WorkOffline) {{ Set-CimInstance -InputObject $wmi -Property @{{ WorkOffline = $false }} -EA SilentlyContinue }}
  Invoke-CimMethod -InputObject $wmi -MethodName Resume -EA SilentlyContinue | Out-Null
}}
Get-PrintJob -PrinterName '{EscapePs(printerName)}' -EA SilentlyContinue | Remove-PrintJob -EA SilentlyContinue
", ct);

            if (options.SetAsDefault)
            {
                Report(94, "تنظیم به‌عنوان پیش‌فرض...");
                await RunProcessAsync("rundll32.exe", $"printui.dll,PrintUIEntry /y /n \"{printerName}\"", ct);
            }

            string usedDriver = DriverModelName;
            var drvLine = queueRes.Output.Split('\n').FirstOrDefault(l => l.Contains("Selected driver:", StringComparison.OrdinalIgnoreCase));
            if (drvLine != null && drvLine.Contains(InboxDriverName, StringComparison.OrdinalIgnoreCase))
                usedDriver = InboxDriverName;

            if (options.PrintTestPage)
            {
                Report(97, "ارسال صفحه آزمایشی...");
                var (printed, detail) = await PrintTestPageWithRetryAsync(printerName, ct);
                Log(detail);
                if (!printed)
                {
                    Report(100, "نصب شد؛ چاپ آزمایشی ناموفق");
                    return (true,
                        $"پرینتر «{printerName}» نصب شد ({usedDriver} / {targetPort})، اما صفحه آزمایشی چاپ نشد.\n{detail}\nکاغذ، کارتریج، درب و Ready بودن پرینتر را چک کنید.");
                }
            }

            Report(100, "نصب موفق");
            Log("Installation completed successfully.");
            return (true, $"پرینتر «{printerName}» با موفقیت نصب شد.\nدرایور: {usedDriver}\nپورت: {targetPort}");
        }
        catch (OperationCanceledException)
        {
            return (false, "عملیات توسط کاربر لغو شد.");
        }
        catch (Exception ex)
        {
            Log($"Exception: {ex}");
            return (false, $"خطای غیرمنتظره: {ex.Message}");
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
        }
    }

    public async Task<(bool Success, string Message)> UninstallAsync(string printerName, CancellationToken ct = default)
    {
        try
        {
            await PreCleanAsync(ct);
            Report(75, "پاک‌سازی Driver Store...");
            var enumRes = await RunProcessAsync("pnputil.exe", "/enum-drivers", ct);
            var oemInfs = FindOemInfsForOriginalNames(enumRes.Output,
                new[] { MainInfName, Dot4InfName, "dot4.inf", "dot4prt.inf", "hpcu180t.inf" });
            foreach (var oem in oemInfs)
            {
                Log($"Deleting {oem}...");
                var del = await RunProcessAsync("pnputil.exe", $"/delete-driver {oem} /uninstall /force", ct);
                Log(del.Output);
            }
            Report(100, "حذف انجام شد");
            return (true, "پرینتر و درایورهای مرتبط حذف شدند.\nاگر ویندوز Restart خواست، یک‌بار ری‌استارت کنید.");
        }
        catch (Exception ex)
        {
            Log($"Uninstall exception: {ex}");
            return (false, $"خطا هنگام حذف: {ex.Message}");
        }
    }

    /// <summary>Remove all LJ1300 queues/jobs before install or uninstall.</summary>
    private async Task PreCleanAsync(CancellationToken ct)
    {
        Log("Pre-cleaning LaserJet 1300 queues and jobs...");
        string script = $@"
Get-Printer -EA SilentlyContinue | Where-Object {{
  $_.Name -match '1300' -or $_.DriverName -match '1300|Universal Printing PCL 5'
}} | ForEach-Object {{
  Write-Output ""Removing printer '$($_.Name)'""
  Get-PrintJob -PrinterName $_.Name -EA SilentlyContinue | Remove-PrintJob -EA SilentlyContinue
  Remove-Printer -Name $_.Name -EA SilentlyContinue
}}
Remove-PrinterDriver -Name '{EscapePs(DriverModelName)}' -EA SilentlyContinue
# Keep inbox driver package in store; only remove queue bindings above.
Write-Output 'PreClean done'
";
        var r = await RunPowerShellAsync(script, ct, timeoutMs: 60000);
        if (!string.IsNullOrWhiteSpace(r.Output)) Log(r.Output);
    }

    private static List<string> FindOemInfsForOriginalNames(string pnputilOutput, string[] originalNames)
    {
        var result = new List<string>();
        string? currentOem = null;
        foreach (var rawLine in pnputilOutput.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            var oemMatch = Regex.Match(line, @"\b(oem\d+\.inf)\b", RegexOptions.IgnoreCase);
            if (oemMatch.Success && line.Contains(':'))
                currentOem = oemMatch.Groups[1].Value;
            else if (currentOem != null && originalNames.Any(n => line.Contains(n, StringComparison.OrdinalIgnoreCase)))
            {
                result.Add(currentOem);
                currentOem = null;
            }
        }
        return result.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private async Task<string?> DetectLiveUsbPortAsync(CancellationToken ct)
    {
        const string script = @"
function Find-Port {
    $d4Devs = @(Get-PnpDevice -PresentOnly -EA SilentlyContinue |
        Where-Object { $_.InstanceId -match '^DOT4' -and ($_.InstanceId -match '1017|1117|1300|La8535' -or $_.FriendlyName -match '1300|IEEE 1284\.4|HP Printer') })
    foreach ($d in $d4Devs) {
        $rp = ""HKLM:\SYSTEM\CurrentControlSet\Enum\$($d.InstanceId)\Device Parameters""
        if (Test-Path $rp) {
            $pn = (Get-ItemProperty -Path $rp -EA SilentlyContinue).PortName
            if ($pn) { return $pn }
        }
    }
    $d4Prt = Get-Printer -EA SilentlyContinue |
        Where-Object { $_.PortName -match '^DOT4_\d+' -and ($_.Name -match '1300' -or $_.DriverName -match '1300|Universal Printing PCL 5') } |
        Select-Object -First 1
    if ($d4Prt) { return $d4Prt.PortName }

    $usbParent = Get-PnpDevice -PresentOnly -EA SilentlyContinue |
        Where-Object { $_.InstanceId -match '^USB\\VID_03F0&PID_1[01]17' } | Select-Object -First 1
    if ($usbParent) {
        $d4Port = Get-PrinterPort -EA SilentlyContinue | Where-Object { $_.Name -match '^DOT4_\d+' } | Select-Object -Last 1
        if ($d4Port) { return $d4Port.Name }
    }

    $usbDev = Get-PnpDevice -PresentOnly -EA SilentlyContinue |
        Where-Object { $_.InstanceId -match '^USBPRINT\\' -and ($_.InstanceId -match '1300|La8535|La3E2E' -or $_.FriendlyName -match '1300') } |
        Select-Object -First 1
    if ($usbDev -and $usbDev.InstanceId -match '((?:USB|DOT4_)\d+)$') { return $Matches[1] }

    $named = Get-PrinterPort -EA SilentlyContinue |
        Where-Object { $_.Name -match '^USB\d+' -and $_.Description -match '1300' } | Select-Object -First 1
    if ($named) { return $named.Name }
    return $null
}

$port = Find-Port
# Prefer DOT4 if USB parent present but only USB port found — wait briefly for DOT4 enum
if ($port -notmatch '^DOT4_') {
    $parent = Get-PnpDevice -PresentOnly -EA SilentlyContinue |
        Where-Object { $_.InstanceId -match '^USB\\VID_03F0&PID_1[01]17' } | Select-Object -First 1
    if ($parent) {
        pnputil.exe /scan-devices | Out-Null
        for ($i = 0; $i -lt 10; $i++) {
            Start-Sleep -Seconds 1
            $port = Find-Port
            if ($port -match '^DOT4_') { break }
        }
    }
}
if ($port) { Write-Output ""PORT:$port"" }
";
        var res = await RunPowerShellAsync(script, ct, timeoutMs: 45000);
        foreach (var line in res.Output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.StartsWith("PORT:", StringComparison.Ordinal))
                return line.Substring(5).Trim();
        }
        return null;
    }

    private async Task<(bool Printed, string Detail)> PrintTestPageWithRetryAsync(string printerName, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            Log($"Test page attempt {attempt}/2...");
            await RunPowerShellAsync($@"
Get-PrintJob -PrinterName '{EscapePs(printerName)}' -EA SilentlyContinue | Remove-PrintJob -EA SilentlyContinue
$wmi = Get-CimInstance Win32_Printer -EA SilentlyContinue | Where-Object {{ $_.Name -eq '{EscapePs(printerName)}' }}
if ($wmi) {{
  if ($wmi.WorkOffline) {{ Set-CimInstance -InputObject $wmi -Property @{{ WorkOffline = $false }} -EA SilentlyContinue }}
  Invoke-CimMethod -InputObject $wmi -MethodName Resume -EA SilentlyContinue | Out-Null
}}
", ct);

            await RunProcessAsync("rundll32.exe", $"printui.dll,PrintUIEntry /k /n \"{printerName}\"", ct);
            var (printed, detail) = await WaitForQueueDrainAsync(printerName, TimeSpan.FromSeconds(60), ct);
            if (printed) return (true, detail);
            Log($"Attempt {attempt} failed: {detail}");
            await Task.Delay(2000, ct);
        }
        return (false, "Test page did not complete after 2 attempts.");
    }

    private async Task<(bool Printed, string Detail)> WaitForQueueDrainAsync(string printerName, TimeSpan timeout, CancellationToken ct)
    {
        string script = $@"
$jobs = @(Get-PrintJob -PrinterName '{EscapePs(printerName)}' -EA SilentlyContinue)
$p = Get-Printer -Name '{EscapePs(printerName)}' -EA SilentlyContinue
Write-Output ""COUNT:$($jobs.Count)""
Write-Output ""PSTATUS:$($p.PrinterStatus)""
$jobs | ForEach-Object {{ Write-Output ""JOB:$($_.Id)|$($_.DocumentName)|$($_.JobStatus)|$($_.PagesPrinted)/$($_.TotalPages)|size=$($_.Size)"" }}
";
        var sw = Stopwatch.StartNew();
        string last = "";
        bool sawJob = false;
        await Task.Delay(1500, ct);
        while (sw.Elapsed < timeout)
        {
            var r = await RunPowerShellAsync(script, ct);
            last = r.Output;
            int count = 0;
            foreach (var line in last.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("COUNT:", StringComparison.Ordinal) && int.TryParse(line.Substring(6), out int c))
                    count = c;
            }
            if (count > 0) sawJob = true;
            if (sawJob && count == 0)
                return (true, $"Queue drained (printed). ({Flatten(last)})");

            if (last.Contains("Retained", StringComparison.OrdinalIgnoreCase) &&
                last.Contains("Error", StringComparison.OrdinalIgnoreCase) &&
                sw.Elapsed > TimeSpan.FromSeconds(15))
                return (false, $"Print job error: {Flatten(last)}");

            await Task.Delay(2000, ct);
        }

        if (!sawJob)
            return (false, $"No print job appeared in queue. ({Flatten(last)})");
        return (false, $"Timeout waiting for print job: {Flatten(last)}");
    }

    private async Task EnsureSpoolerRunningAsync(CancellationToken ct)
    {
        var q = await RunProcessAsync("sc.exe", "query spooler", ct);
        if (!q.Output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
        {
            Log("Starting Print Spooler...");
            await RunProcessAsync("sc.exe", "config spooler start= auto", ct);
            await RunProcessAsync("sc.exe", "start spooler", ct);
            await Task.Delay(1500, ct);
        }
    }

    private static void ExtractEmbeddedPayload(string destinationDir)
    {
        Directory.CreateDirectory(destinationDir);
        var asm = Assembly.GetExecutingAssembly();
        string? resName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("driver_payload.zip", StringComparison.OrdinalIgnoreCase));
        if (resName == null)
            throw new FileNotFoundException("Embedded resource driver_payload.zip was not found.");
        using var stream = asm.GetManifestResourceStream(resName)!;
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        archive.ExtractToDirectory(destinationDir, overwriteFiles: true);
    }

    private static string EscapePs(string input) => input.Replace("'", "''");
    private static string Flatten(string text) =>
        text.Replace("\r\n", " ; ").Replace('\n', ' ').Replace('\r', ' ').Trim();
    private static string TrimForUi(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        string flat = Flatten(text);
        return flat.Length <= 400 ? flat : flat[..400] + "…";
    }

    private static Task<(int ExitCode, string Output)> RunPowerShellAsync(string script, CancellationToken ct, int timeoutMs = 60000)
    {
        script = "$ProgressPreference = 'SilentlyContinue'\n" + script;
        string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        return RunProcessAsync("powershell.exe", $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}", ct, timeoutMs);
    }

    private static async Task<(int ExitCode, string Output)> RunProcessAsync(string fileName, string args, CancellationToken ct, int timeoutMs = 60000)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        using var proc = new Process { StartInfo = psi };
        var sb = new StringBuilder();
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(timeoutMs);
        try { await proc.WaitForExitAsync(timeoutCts.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            try { proc.Kill(entireProcessTree: true); } catch { }
            sb.AppendLine($"Process timed out after {timeoutMs / 1000}s.");
            return (-1, sb.ToString().Trim());
        }
        return (proc.ExitCode, sb.ToString().Trim());
    }
}

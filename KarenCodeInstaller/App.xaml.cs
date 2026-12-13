using System;
using System.Linq;
using System.Windows;
using KarenCodeInstaller.Services;

namespace KarenCodeInstaller;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var args = e.Args;
        bool isSilent = args.Any(a => a.Equals("/silent", StringComparison.OrdinalIgnoreCase)
                                   || a.Equals("-silent", StringComparison.OrdinalIgnoreCase)
                                   || a.Equals("/q", StringComparison.OrdinalIgnoreCase));

        if (isSilent)
        {
            var svc = new DriverInstallerService();
            bool isUninstall = args.Any(a => a.Equals("/uninstall", StringComparison.OrdinalIgnoreCase));
            string nameArg = GetArgValue(args, "/name:") ?? "HP LaserJet 1300";

            if (isUninstall)
            {
                var res = await svc.UninstallAsync(nameArg);
                Shutdown(res.Success ? 0 : 1);
                return;
            }

            string? ipArg = GetArgValue(args, "/ip:");
            string? portArg = GetArgValue(args, "/port:");
            var opts = new InstallOptions
            {
                Mode = !string.IsNullOrWhiteSpace(ipArg) ? InstallMode.NetworkTcpIp : InstallMode.UsbAuto,
                NetworkIp = ipArg ?? "",
                UsbPort = portArg ?? "",
                PrinterName = nameArg,
                SetAsDefault = !args.Any(a => a.Equals("/nodefault", StringComparison.OrdinalIgnoreCase)),
                PrintTestPage = args.Any(a => a.Equals("/testpage", StringComparison.OrdinalIgnoreCase))
            };

            var installRes = await svc.InstallAsync(opts);
            Shutdown(installRes.Success ? 0 : 1);
            return;
        }

        var mainWindow = new MainWindow();
        mainWindow.Show();
    }

    private static string? GetArgValue(string[] args, string prefix)
    {
        var match = args.FirstOrDefault(a => a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        return match == null ? null : match.Substring(prefix.Length).Trim('"');
    }
}

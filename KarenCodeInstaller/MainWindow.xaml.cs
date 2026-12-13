using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Navigation;
using KarenCodeInstaller.Services;

namespace KarenCodeInstaller;

public partial class MainWindow : Window
{
    private readonly DriverInstallerService _service = new();
    private CancellationTokenSource? _cts;
    private bool _isBusy;
    private bool _isEnglish;
    private string _autoDetectedUsbPort = "USB001";

    public MainWindow()
    {
        InitializeComponent();
        _service.LogReceived += msg => Dispatcher.Invoke(() =>
        {
            TxtLog.AppendText(msg + Environment.NewLine);
            TxtLog.ScrollToEnd();
        });
        _service.ProgressChanged += (pct, status) => Dispatcher.Invoke(() =>
        {
            PrgInstall.Value = pct;
            TxtPercent.Text = $"{pct}%";
            TxtStatus.Text = status;
        });
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshSystemCheckAsync();
    }

    private async Task RefreshSystemCheckAsync()
    {
        BtnScan.IsEnabled = false;
        TxtBadgePrinter.Text = _isEnglish ? "● Scanning..." : "● در حال جستجوی پرینتر...";
        try
        {
            var info = await _service.InspectSystemAsync();
            TxtOsInfo.Text = info.OsDisplay;

            if (info.IsSupportedOs)
            {
                BadgeOs.Background = new SolidColorBrush(Color.FromRgb(6, 78, 59));
                TxtBadgeOs.Foreground = new SolidColorBrush(Color.FromRgb(110, 231, 183));
                TxtBadgeOs.Text = _isEnglish ? "● Windows 10/11 x64 Compatible" : "● سازگار با ویندوز ۱۰/۱۱";
            }
            else
            {
                BadgeOs.Background = new SolidColorBrush(Color.FromRgb(127, 29, 29));
                TxtBadgeOs.Foreground = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                TxtBadgeOs.Text = _isEnglish ? "● Unsupported OS/Arch" : "● سیستم‌عامل پشتیبانی نمی‌شود";
            }

            if (info.SpoolerRunning)
            {
                BadgeSpooler.Background = new SolidColorBrush(Color.FromRgb(6, 78, 59));
                TxtBadgeSpooler.Foreground = new SolidColorBrush(Color.FromRgb(110, 231, 183));
                TxtBadgeSpooler.Text = _isEnglish ? "● Print Spooler Running" : "● Print Spooler فعال";
            }
            else
            {
                BadgeSpooler.Background = new SolidColorBrush(Color.FromRgb(120, 53, 15));
                TxtBadgeSpooler.Foreground = new SolidColorBrush(Color.FromRgb(253, 230, 138));
                TxtBadgeSpooler.Text = _isEnglish ? "● Spooler Stopped (Auto-Start)" : "● Spooler متوقف (راه‌اندازی خودکار)";
            }

            if (info.PrinterDetected)
            {
                BadgePrinter.Background = new SolidColorBrush(Color.FromRgb(6, 78, 59));
                TxtBadgePrinter.Foreground = new SolidColorBrush(Color.FromRgb(110, 231, 183));
                TxtBadgePrinter.Text = _isEnglish
                    ? $"● Detected: {info.DetectedDeviceSummary}"
                    : $"● پرینتر شناسایی شد: {info.DetectedDeviceSummary}";
            }
            else
            {
                BadgePrinter.Background = new SolidColorBrush(Color.FromRgb(30, 41, 59));
                TxtBadgePrinter.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                TxtBadgePrinter.Text = _isEnglish
                    ? "● Printer not plugged in (Pre-install ready)"
                    : "● پرینتر متصل نیست (آماده نصب پیش‌نیاز)";
            }

            _autoDetectedUsbPort = info.AvailableUsbPorts.FirstOrDefault() ?? "USB001";
            CmbUsbPort.ItemsSource = info.AvailableUsbPorts;
            CmbUsbPort.SelectedIndex = 0;
            CmbUsbPort.Text = _autoDetectedUsbPort;
        }
        catch (Exception ex)
        {
            TxtOsInfo.Text = ex.Message;
        }
        finally
        {
            BtnScan.IsEnabled = true;
        }
    }

    private void Mode_Changed(object sender, RoutedEventArgs e)
    {
        UpdateConnectionFieldsVisibility();
    }

    private void ChkAdvancedPort_Changed(object sender, RoutedEventArgs e)
    {
        UpdateConnectionFieldsVisibility();
    }

    private void UpdateConnectionFieldsVisibility()
    {
        if (PanelUsbPort == null || PanelNetworkIp == null || PanelPrinterName == null || ChkAdvancedPort == null) return;
        bool isUsb = RbUsb.IsChecked == true;
        bool showUsbPort = isUsb && ChkAdvancedPort.IsChecked == true;
        bool showNetIp = !isUsb;

        ChkAdvancedPort.Visibility = isUsb ? Visibility.Visible : Visibility.Collapsed;
        PanelUsbPort.Visibility = showUsbPort ? Visibility.Visible : Visibility.Collapsed;
        PanelNetworkIp.Visibility = showNetIp ? Visibility.Visible : Visibility.Collapsed;
        System.Windows.Controls.Grid.SetColumnSpan(PanelPrinterName, (showUsbPort || showNetIp) ? 1 : 3);
    }

    private async void BtnScan_Click(object sender, RoutedEventArgs e)
    {
        await RefreshSystemCheckAsync();
    }

    private async void BtnInstall_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        SetBusy(true);
        TxtLog.Clear();
        _cts = new CancellationTokenSource();

        var options = new InstallOptions
        {
            Mode = RbUsb.IsChecked == true ? InstallMode.UsbAuto : InstallMode.NetworkTcpIp,
            PrinterName = TxtPrinterName.Text,
            UsbPort = ChkAdvancedPort.IsChecked == true && !string.IsNullOrWhiteSpace(CmbUsbPort.Text)
                ? CmbUsbPort.Text.Trim()
                : "", // empty => service detects the live USB port at install time
            NetworkIp = TxtNetworkIp.Text,
            SetAsDefault = ChkDefaultPrinter.IsChecked == true,
            PrintTestPage = ChkTestPage.IsChecked == true
        };

        var result = await _service.InstallAsync(options, _cts.Token);
        SetBusy(false);

        if (result.Success)
        {
            bool softWarn = result.Message.Contains("صفحه آزمایشی", StringComparison.Ordinal)
                            || result.Message.Contains("test page", StringComparison.OrdinalIgnoreCase)
                            || result.Message.Contains("متصل پیدا نشد", StringComparison.Ordinal);
            MessageBox.Show(
                result.Message,
                softWarn ? "Karen Code | هشدار" : "Karen Code | کارن کد",
                MessageBoxButton.OK,
                softWarn ? MessageBoxImage.Warning : MessageBoxImage.Information);
            await RefreshSystemCheckAsync();
        }
        else
        {
            ExpLogs.IsExpanded = true;
            MessageBox.Show(result.Message, "Karen Code | خطا", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void BtnUninstall_Click(object sender, RoutedEventArgs e)
    {
        if (_isBusy) return;
        string confirmMsg = _isEnglish
            ? "Remove HP LaserJet 1300 printer and its driver from Driver Store?"
            : "آیا از حذف کامل پرینتر و درایور HP LaserJet 1300 از سیستم مطمئن هستید؟";

        if (MessageBox.Show(confirmMsg, "Karen Code", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        SetBusy(true);
        TxtLog.Clear();
        _cts = new CancellationTokenSource();

        var result = await _service.UninstallAsync(TxtPrinterName.Text, _cts.Token);
        SetBusy(false);

        MessageBox.Show(
            result.Message,
            "Karen Code",
            MessageBoxButton.OK,
            result.Success ? MessageBoxImage.Information : MessageBoxImage.Error);

        await RefreshSystemCheckAsync();
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        BtnInstall.IsEnabled = !busy;
        BtnUninstall.IsEnabled = !busy;
        BtnScan.IsEnabled = !busy;
    }

    private void BtnLangToggle_Click(object sender, RoutedEventArgs e)
    {
        _isEnglish = !_isEnglish;
        RootGrid.FlowDirection = _isEnglish ? FlowDirection.LeftToRight : FlowDirection.RightToLeft;
        BtnLangToggle.Content = _isEnglish ? "FA" : "EN";

        if (_isEnglish)
        {
            TxtBrandTitle.Text = "Karen Code";
            TxtSubTitle.Text = "Modern Windows 10 & 11 Driver Installer — HP LaserJet 1300";
            TxtSysHeader.Text = "System Readiness & Hardware Detection";
            BtnScan.Content = "Rescan";
            TxtModeHeader.Text = "Connection Mode & Driver Settings";
            RbUsb.Content = "Direct USB / DOT4 Connection";
            RbUsb.Tag = "Auto-detect USB port and install signed HP driver";
            RbNetwork.Content = "Network (TCP/IP) Connection";
            RbNetwork.Tag = "Install via IP address (Print Server / LAN)";
            TxtPrinterNameLabel.Text = "Printer Name in Windows:";
            TxtUsbPortLabel.Text = "Target USB Port:";
            TxtNetIpLabel.Text = "Printer IP Address:";
            ChkDefaultPrinter.Content = "Set as Default Printer";
            ChkTestPage.Content = "Print Test Page after installation";
            ChkAdvancedPort.Content = "Advanced (Manual USB Port Selection)";
            TxtStatus.Text = "Ready to install HP LaserJet 1300 driver";
            ExpLogs.Header = "Show Technical Installation Log";
            BtnUninstall.Content = "Clean Uninstall";
            BtnInstall.Content = "Install Driver";
            TxtSupportBanner.Text = "Need a custom Windows 10/11 driver installer for another printer? Karen Code builds it for you!";
            TxtContactPrefix.Text = "Contact us at: ";
        }
        else
        {
            TxtBrandTitle.Text = "کارن کد";
            TxtSubTitle.Text = "نصب‌کننده مدرن درایور پرینتر HP LaserJet 1300";
            TxtSysHeader.Text = "وضعیت سیستم و شناسایی سخت‌افزار";
            BtnScan.Content = "بررسی مجدد اتصال";
            TxtModeHeader.Text = "روش اتصال و تنظیمات نصب";
            RbUsb.Content = "اتصال مستقیم USB / DOT4";
            RbUsb.Tag = "تشخیص خودکار پورت USB و نصب درایور امضاشده";
            RbNetwork.Content = "اتصال شبکه (TCP/IP)";
            RbNetwork.Tag = "نصب از طریق آدرس IP (پرینت سرور یا شبکه)";
            TxtPrinterNameLabel.Text = "نام پرینتر در ویندوز:";
            TxtUsbPortLabel.Text = "پورت USB انتخابی:";
            TxtNetIpLabel.Text = "آدرس IP پرینتر:";
            ChkDefaultPrinter.Content = "تنظیم به عنوان پرینتر پیش‌فرض (Default)";
            ChkTestPage.Content = "چاپ صفحه آزمایشی پس از نصب";
            ChkAdvancedPort.Content = "حالت پیشرفته (انتخاب دستی پورت USB)";
            TxtStatus.Text = "آماده برای نصب درایور HP LaserJet 1300";
            ExpLogs.Header = "نمایش جزئیات فنی و لاگ نصب (Technical Log)";
            BtnUninstall.Content = "حذف کامل درایور";
            BtnInstall.Content = "شروع نصب درایور";
            TxtSupportBanner.Text = "پرینتری دارید که درایور ویندوز ۱۰ یا ۱۱ آن پیدا نمی‌شود؟ تیم کارن کد اختصاصی برای شما می‌سازد!";
            TxtContactPrefix.Text = "ارسال درخواست به ایمیل: ";
        }

        _ = RefreshSystemCheckAsync();
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
        catch { /* ignore */ }
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
}

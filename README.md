<div align="center">

<img src="KarenCodeInstaller/Assets/karen-logo.png" alt="Karen Code Logo" width="104" />

# Karen Code — HP LaserJet 1300 Driver Installer

**نصب‌کننده مدرن و خودکار درایور پرینتر HP LaserJet 1300 برای ویندوز ۱۰ و ۱۱ (۶۴ بیتی)**  
*Modern, One-Click Windows 10 & 11 (x64) Driver Installer for HP LaserJet 1300*

[![Latest Release](https://img.shields.io/github/v/release/Karencodeorg/hp-laserjet-1300-installer?label=Release&style=for-the-badge&color=0ea5e9)](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest)
[![Download Exe](https://img.shields.io/badge/Download-Installer%20v11.0.0-10b981?style=for-the-badge&logo=windows)](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest/download/KarenCode.LaserJet1300.Installer.exe)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011%20(x64)-1e293b?style=for-the-badge&logo=windows11)](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-f59e0b?style=for-the-badge)](LICENSE)

[دانلود مستقیم نسخه ۱۱](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest/download/KarenCode.LaserJet1300.Installer.exe) • [صفحه Releases](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases) • [تغییرات نسخه‌ها](CHANGELOG.md) • [English Summary](#-english-overview) • [وب‌سایت کارن کد](https://karen-code.ir)

</div>

---

## معرفی پروژه و مشکل ویندوز ۱۰/۱۱

پرینتر **HP LaserJet 1300** یکی از بادوام‌ترین پرینترهای لیزری اچ‌پی است، اما در نسخه‌های جدید **ویندوز ۱۰ و ویندوز ۱۱ (۶۴ بیتی)** به دلیل حذف درایور ارتباطی قدیمی **IEEE 1284.4 (DOT4)** از ویندوز، هنگام اتصال با کابل USB در بخش `Unspecified` یا `Unknown Device` باقی می‌ماند و چاپ انجام نمی‌دهد. همچنین نصب دستی درایور Universal اغلب باعث قفل شدن (`Hang`) روی پرینترهای شبکه/WSD یا قرار گرفتن صف چاپ در وضعیت `Offline` می‌شود.

نرم‌افزار **Karen Code HP LaserJet 1300 Installer (نسخه ۱۱)** تمام مراحل پیچیده زیرساختی را به‌صورت کاملاً خودکار، استاندارد و تنها با یک کلیک انجام می‌دهد.

---

## ویژگی‌های کلیدی (نسخه `11.0.0`)

- **نصب خودکار استک ارتباطی DOT4:** ثبت و فعال‌سازی درایورهای امضاشده `DOT4Print` و `DOT4USB` سازگار با ویندوز ۱۰ و ۱۱ نسخه `x64`.
- **ثبت هوشمند درایور PCL 5:** نصب درایورهای `hp LaserJet 1300 PCL 5` و `HP Universal Printing PCL 5` بدون فریز شدن روی دستگاه‌های WSD.
- **تشخیص خودکار سخت‌افزار و پورت:** شناسایی زنده پرینتر متصل (`VID_03F0&PID_1017` / `PID_1117`) و انتخاب هوشمند پورت فعال (`DOT4_001` یا `USB001`).
- **پشتیبانی از اتصال USB و شبکه (TCP/IP):** امکان نصب مستقیم از طریق کابل USB یا تعریف پورت IP برای پرینت‌سرورها و شبکه محلی.
- **پاک‌سازی صف‌های معیوب و رفع حالت Offline:** حذف صف‌های ناقص قبلی، ری‌استارت ایمن سرویس `Print Spooler` و فعال‌سازی خودکار صف چاپ.
- **فایل اجرایی مستقل (Self-Contained Single-File):** بدون نیاز به نصب `.NET` یا هیچ پیش‌نیاز جانبی در سیستم مقصد.
- **رابط کاربری مدرن و دوزبانه:** محیط گرافیکی WPF با پشتیبانی کامل از دو زبان **فارسی (RTL)** و **انگلیسی (LTR)** به همراه نمایش زنده لاگ فنی.
- **حذف کامل (Clean Uninstall) و نصب بی‌صدا (Silent CLI):** مناسب برای کاربران خانگی، تکنسین‌های فنی و مدیران شبکه سازمانی.

---

## دانلود و راهنمای نصب

### ۱. دریافت فایل نصبی از بخش Releases

آخرین نسخه استاندارد را همیشه از بخش **[GitHub Releases](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest)** دریافت کنید:

| فایل | نسخه | معماری | توضیح |
|------|------|--------|-------|
| [**`KarenCode.LaserJet1300.Installer.exe`**](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest/download/KarenCode.LaserJet1300.Installer.exe) | `v11.0.0` | Windows 10 / 11 (`x64`) | فایل نصبی تک‌فایلی و مستقل (~81 مگابایت) |

<details>
<summary><strong>بررسی اصالت فایل (SHA-256 Checksum)</strong></summary>

```text
B37478A6F988B3D005B43246C7FF907C0E56B07D61B0746F3AA5EBA8F61D14A1
```

برای بررسی در PowerShell:
```powershell
Get-FileHash .\KarenCode.LaserJet1300.Installer.exe -Algorithm SHA256
```
</details>

### ۲. مراحل نصب گام‌به‌گام

1. پرینتر را **روشن** کنید، کابل **USB** را به کامپیوتر متصل نمایید و از وجود کاغذ و کارتریج مطمئن شوید.
2. فایل `KarenCode.LaserJet1300.Installer.exe` را اجرا کرده و مجوز **Administrator (UAC)** را تأیید کنید.  
   *(در صورت نمایش پنجره آبی Windows SmartScreen، روی **More info** و سپس **Run anyway** کلیک کنید).*
3. وضعیت شناسایی سیستم‌عامل، سرویس `Print Spooler` و پرینتر به‌صورت خودکار در بالای پنجره بررسی و نمایش داده می‌شود.
4. حالت اتصال (**اتصال مستقیم USB / DOT4** یا **اتصال شبکه TCP/IP**) را انتخاب کنید.
5. در صورت تمایل گزینه **چاپ صفحه آزمایشی پس از نصب** را فعال کرده و دکمه **«شروع نصب درایور»** را بزنید.

---

## نصب بی‌صدا و خط فرمان (Silent / Enterprise CLI)

برای استقرار خودکار در سازمان‌ها، اسکریپت‌های مدیریتی یا SCCM/Intune می‌توانید از سوییچ‌های خط فرمان استفاده کنید (نیازمند دسترسی **Administrator**):

```bat
:: نصب خودکار USB به همراه چاپ صفحه آزمایشی
KarenCode.LaserJet1300.Installer.exe /silent /testpage

:: نصب خودکار با نام دلخواه و پورت مشخص بدون تغییر پرینتر پیش‌فرض ویندوز
KarenCode.LaserJet1300.Installer.exe /silent /name:"Office LJ1300" /port:DOT4_001 /nodefault

:: نصب پرینتر تحت شبکه (TCP/IP)
KarenCode.LaserJet1300.Installer.exe /silent /ip:192.168.1.50 /name:"Network LJ1300"

:: حذف کامل پرینتر و درایور به‌صورت بی‌صدا
KarenCode.LaserJet1300.Installer.exe /silent /uninstall
```

### جدول کامل سوییچ‌ها

| سوییچ | توضیح |
|-------|-------|
| `/silent` (یا `-silent`، `/q`) | اجرای برنامه در حالت بی‌صدا (بدون نمایش رابط گرافیکی) |
| `/testpage` | ارسال صفحه آزمایشی (Test Page) بلافاصله پس از پایان نصب |
| `/nodefault` | عدم تنظیم پرینتر نصب‌شده به‌عنوان پرینتر پیش‌فرض ویندوز |
| `/name:"..."` | تعیین نام دلخواه برای صف چاپ (پیش‌فرض: `HP LaserJet 1300`) |
| `/port:PORT` | تعیین دستی پورت هدف (مانند `DOT4_001` یا `USB001`) |
| `/ip:x.x.x.x` | نصب در حالت شبکه (TCP/IP) و ساخت خودکار پورت `IP_x.x.x.x` |
| `/uninstall` | حذف کامل صف چاپ و پاک‌سازی درایور از مخزن ویندوز |

- **کد خروجی (Exit Code):** مقدار `0` در صورت موفقیت کامل و `1` در صورت بروز خطا.
- **مسیر ذخیره لاگ فنی:** `C:\ProgramData\KarenCode\LaserJet1300\install.log`

---

## عیب‌یابی رایج (Troubleshooting)

- **پرینتر پس از اتصال کابل شناسایی نمی‌شود:** از سالم بودن کابل USB 2.0 (ترجیحاً کوتاه و شیلددار) و اتصال مستقیم به پورت مادربرد (بدون هاب USB) اطمینان حاصل کنید، سپس در برنامه دکمه **«بررسی مجدد اتصال»** را بزنید.
- **صفحه آزمایشی چاپ نشد:** از بسته بودن درب پرینتر، سلامت کارتریج و روشن بودن چراغ سبز (Ready) روی بدنه دستگاه مطمئن شوید.
- **بررسی جزئیات خطا:** در پنجره برنامه بخش **«نمایش جزئیات فنی و لاگ نصب»** را باز کنید یا فایل `C:\ProgramData\KarenCode\LaserJet1300\install.log` را بررسی نمایید.

---

## ساخت از سورس (Build from Source)

### پیش‌نیازها
- سیستم‌عامل ویندوز ۱۰ یا ۱۱ (۶۴ بیتی)
- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### کامپایل و انتشار فایل اجرایی تک‌فایلی

```powershell
git clone https://github.com/Karencodeorg/hp-laserjet-1300-installer.git
cd hp-laserjet-1300-installer/KarenCodeInstaller

dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o ..\Release
```

فایل نهایی در مسیر `Release\KarenCode.LaserJet1300.Installer.exe` تولید خواهد شد.

---

## ساختار مخزن (Project Structure)

```text
hp-laserjet-1300-installer/
├── KarenCodeInstaller/
│   ├── Assets/
│   │   └── karen-logo.png             # لوگوی برنامه
│   ├── Services/
│   │   └── DriverInstallerService.cs  # موتور نصب DOT4، ثبت درایور، ساخت صف و حذف کامل
│   ├── App.xaml / App.xaml.cs         # نقطه ورود برنامه و پردازشگر سوییچ‌های Silent CLI
│   ├── MainWindow.xaml / .cs          # رابط گرافیکی مدرن و دوزبانه (FA/EN)
│   ├── app.manifest                   # مانیفست دسترسی Administrator و سازگاری ویندوز ۱۰/۱۱
│   ├── driver_payload.zip             # بسته فشرده درایورهای امضاشده DOT4 و PCL 5
│   └── KarenCodeInstaller.csproj      # تنظیمات پروژه (.NET 10 WPF)
├── CHANGELOG.md                       # تاریخچه تغییرات نسخه‌ها
├── LICENSE                            # لایسنس انتشار سورس‌کد (MIT)
└── README.md                          # مستندات پروژه
```

---

## 🌐 English Overview

**Karen Code HP LaserJet 1300 Installer (`v11.0.0`)** is a modern, self-contained Windows 10 & Windows 11 (`x64`) driver installer built with C# / .NET 10 WPF. It resolves the missing IEEE 1284.4 (`DOT4`) USB stack issue on modern Windows builds and configures a clean, reliable PCL 5 print queue in one click.

### Highlights
- Automatically installs the signed Windows 10/11 x64 **IEEE 1284.4 (DOT4)** USB communication stack (`dot4prt.inf` & `dot4.inf`).
- Stages **HP LaserJet 1300 PCL 5** and **HP Universal Printing PCL 5** safely without hanging on unrelated WSD network devices.
- Auto-detects hardware (`VID_03F0&PID_1017` / `PID_1117`) and binds to the active `DOT4_xxx` / `USBxxx` port, or installs over **TCP/IP** network.
- Bilingual **Persian / English** WPF user interface + full **Silent CLI** deployment (`/silent`, `/testpage`, `/nodefault`, `/name:"..."`, `/port:...`, `/ip:...`, `/uninstall`).
- Download the standalone `.exe` directly from [**GitHub Releases**](https://github.com/Karencodeorg/hp-laserjet-1300-installer/releases/latest).

---

## لایسنس و حقوق مالکیت (License & Notices)

- سورس‌کد نصب‌کننده و رابط کاربری این پروژه تحت لایسنس **[MIT License](LICENSE)** منتشر شده است (`Copyright © 2026 Karen Code`).
- فایل‌های باینری و کاتالوگ‌های درایور سخت‌افزاری تعبیه‌شده (`HP PCL 5` و `IEEE 1284.4 DOT4`) متعلق به صاحبان حقوق اصلی آن‌ها (**HP Inc.** و **Microsoft Corporation**) بوده و صرفاً جهت راه‌اندازی و سازگاری سخت‌افزار ارائه شده‌اند.

---

## پشتیبانی و ارتباط با کارن کد

توسعه‌یافته توسط تیم **[کارن کد | Karen Code](https://karen-code.ir)**  
اگر سازمان یا مجموعه شما پرینتر یا سخت‌افزاری دارد که درایور استاندارد ویندوز ۱۰ یا ۱۱ برای آن یافت نمی‌شود، تیم کارن کد آماده طراحی نصب‌کننده اختصاصی برای شماست:

- وب‌سایت: [https://karen-code.ir](https://karen-code.ir)
- ایمیل ارتباطی: [about@karen-code.ir](mailto:about@karen-code.ir)

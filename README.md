# Karen Code — HP LaserJet 1300

<p align="center">
  <img src="KarenCodeInstaller/Assets/karen-logo.png" alt="Karen Code" width="96" />
</p>

<p align="center">
  <strong>نصب‌کننده مدرن درایور HP LaserJet 1300</strong><br/>
  برای ویندوز ۱۰ و ۱۱ — نسخه x64
</p>

<p align="center">
  <a href="https://github.com/Karencodeorg/hp-laserjet-1300-installer/raw/main/Release/KarenCode.LaserJet1300.Installer.exe"><img src="https://img.shields.io/badge/دانلود-Installer%20v11-0ea5e9?style=for-the-badge" alt="Download" /></a>
  &nbsp;
  <img src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-111827?style=for-the-badge" alt="Windows" />
  &nbsp;
  <img src="https://img.shields.io/badge/Admin-Required-f59e0b?style=for-the-badge" alt="Admin" />
</p>

---

## دانلود

| فایل | نسخه | توضیح |
|------|------|--------|
| [`KarenCode.LaserJet1300.Installer.exe`](Release/KarenCode.LaserJet1300.Installer.exe) | **11.0.0** | نصب‌کننده یک‌فایلی (Self-contained) |

**قبل از نصب:** پرینتر روشن باشد، کابل USB وصل باشد، کارتریج و کاغذ داخل دستگاه باشد.

---

## قابلیت‌ها

- نصب استک ارتباطی **DOT4** سازگار با ویندوز ۱۰/۱۱  
- ثبت درایور **PCL 5** و ساخت صف چاپ  
- تشخیص خودکار پورت USB / DOT4  
- چاپ صفحه آزمایشی پس از نصب  
- حذف کامل از رابط کاربری یا حالت Silent  

---

## نصب Silent

```bat
KarenCode.LaserJet1300.Installer.exe /silent /testpage
KarenCode.LaserJet1300.Installer.exe /silent /uninstall
```

| سوییچ | کار |
|--------|-----|
| `/silent` | نصب بدون UI |
| `/testpage` | ارسال صفحه آزمایشی بعد از نصب |
| `/uninstall` | حذف پرینتر و درایور |
| `/nodefault` | پیش‌فرض نشود |
| `/name:"..."` | نام دلخواه صف چاپ |
| `/ip:x.x.x.x` | نصب شبکه (TCP/IP) |

---

## ساخت از سورس

پیش‌نیاز: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```powershell
cd KarenCodeInstaller
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -o ..\Release
```

---

## ساختار پروژه

```text
KarenCodeInstaller/     سورس WPF
  Assets/               لوگو
  Services/             منطق نصب درایور
Release/                فایل نصب نهایی v11
```

---

## پشتیبانی

ساخته‌شده توسط **[Karen Code / کارن کد](https://karen-code.ir)**

اگر برای پرینتر دیگری درایور ویندوز ۱۰/۱۱ نیاز دارید، از طریق سایت با ما در ارتباط باشید.

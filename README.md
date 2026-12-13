# Karen Code — HP LaserJet 1300 Driver Installer

نصب‌کننده مدرن درایور **HP LaserJet 1300** برای ویندوز ۱۰ و ۱۱ (x64) — ساخته‌شده توسط [Karen Code](https://karen-code.ir).

## دانلود نصب‌کننده

فایل آماده نصب:

`Release/KarenCode.LaserJet1300.Installer.exe` (نسخه **11.0.0**)

- نیاز به دسترسی Administrator
- اتصال USB پرینتر + کارتریج و کاغذ

### نصب بی‌صدا (Silent)

```text
KarenCode.LaserJet1300.Installer.exe /silent /testpage
KarenCode.LaserJet1300.Installer.exe /silent /uninstall
```

## قابلیت‌ها

- نصب استک DOT4 (USB) سازگار با ویندوز ۱۰/۱۱
- ثبت درایور PCL 5 و ساخت صف چاپ
- تشخیص خودکار پورت DOT4/USB
- چاپ صفحه آزمایشی پس از نصب
- حذف کامل درایور از UI یا `/uninstall`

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

## ساختار

```text
KarenCodeInstaller/   سورس WPF
Release/              فایل نصب نهایی
```

## پشتیبانی

karen-code.ir

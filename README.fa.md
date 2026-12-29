[English](README.md) | **فارسی**

# FerroWin (فرووین)

![Version](https://img.shields.io/badge/Version-v1.2.1-7AA2F7?style=flat-square)
![Platform](https://img.shields.io/badge/Platform-Windows%2011%20x64-0078D6?style=flat-square&logo=windows)
![Runtime](https://img.shields.io/badge/.NET-8.0%20WPF-512BD4?style=flat-square&logo=dotnet)
![Ecosystem](https://img.shields.io/badge/Suite-27%20Rust%20Projects-DEA584?style=flat-square&logo=rust)
![No WebView2](https://img.shields.io/badge/UI-Zero%20WebView2%20%2F%20Electron-22C55E?style=flat-square)
![Dependencies](https://img.shields.io/badge/NuGet%20Deps-0-3B82F6?style=flat-square)

**FerroWin** یک اپلیکیشن یکپارچه، سبک و مقاوم در برابر کرش برای **ویندوز ۱۱** است که به شما اجازه می‌دهد **۲۷ ابزار متن‌باز ساخته‌شده با زبان Rust** (جایگزین ابزارهای اصلی و سنگین ویندوز) را فقط از طریق **یک برنامه** نصب، اجرا، مانیتور و مدیریت کنید.

به جای اینکه تک‌تک این ابزارها را دستی از گیت‌هاب دانلود کنید و نگران کرش کردن تسک‌بار یا فایل‌منیجر باشید، **FerroWin** کل مجموعه را در مسیر `D:\software\Installed` مدیریت می‌کند، رم مصرفی آن‌ها را به صورت زنده با شل ویندوز مقایسه می‌کند، در صورت کرش هر ابزار به صورت هوشمند آن را **ریستارت** می‌کند و اگر باز هم کرش کرد، **به صورت خودکار به ابزار اصلی ویندوز برمی‌گردد**.

> **چرا خود FerroWin با .NET 8 WPF نوشته شده و نه Electron/WebView2؟**  
> برای حفظ بیشترین سبکی و کمترین مصرف منابع، FerroWin از هیچ موتور مرورگری یا پکیج NuGet خارجی استفاده نمی‌کند؛ یک برنامه بومی و سبک ویندوز است که وظیفه‌اش نصب و نگهبانی از ابزارهای سریع **Rust** است.

---

## ویژگی‌های کلیدی

- **رابط کاربری شیشه‌ای ویندوز ۱۱ (Liquid Glass — Acrylic / Mica / Mica Alt):** طراحی مدرن با شیشه‌سازی بومی DWM ویندوز ۱۱، گوشه‌های گرد، تغییر زنده نوع شیشه از نوار عنوان، سوییچ‌های اختصاصی، جستجوی لحظه‌ای، کارت‌های دوتایی شیشه‌ای و پنل لاگ رنگی جمع‌شو.
- **بسته کامل آفلاین و آماده اجرا (`tools/` + `manifest.json`):** فقط یک فایل ZIP از بخش [GitHub Releases](https://github.com/naserme/ferrowin/releases) دانلود و اکسترکت کنید و `FerroWin.exe` را اجرا کنید — همه **۲۷ ابزار Rust** از قبل داخل پوشه `tools\` قرار دارند و کاربر می‌تواند بدون هیچ دانلود اولیه‌ای، هر ابزاری را **آنی فعال یا غیرفعال** کند.
- **بررسی خودکار آپدیت و آپدیت جداگانه هر ابزار:** با کلیک روی **Check Updates**، نسخه دقیق هر ابزار با آخرین Release رسمی گیت‌هاب مقایسه می‌شود. اگر هر ابزار آپدیت جدید داشته باشد برچسب `UPDATE: vOld -> vNew` نمایش داده می‌شود و می‌توانید **فقط همان ابزار را جداگانه آپدیت کنید** (در صورت باز بودن، به صورت خودکار متوقف، آپدیت، در `manifest.json` ثبت و دوباره اجرا می‌شود) یا از **Update All (N)** استفاده کنید.
- **اعمال یکپارچه با یک کلیک:** در صورت استفاده بدون بسته آفلاین، FerroWin می‌تواند فایل‌های پرتابل `x64` را مستقیماً از گیت‌هاب در `D:\software\Installed\<ToolName>` (و ابزارهای CLI در `RustCliBin` همراه با افزودن خودکار به `PATH` کاربر) نصب کند.
- **نگهبان هوشمند ضد کرش (Watchdog Supervisor):**
  - نظارت مداوم بر دیمن‌ها (`Smooth`، `Komorebi`، `whkd`، `Ropy`، `Kanata`، `AppSwitcher`) و اپلیکیشن‌های گرافیکی اجراشده (`Arke`، `Argus`، `Oculante`، `RustNotepad`، `Alacritty`، `RustDesk`، `Jiffshot`، `Rust Image Viewer`، `RE:Notepad`، `FerrisPad`، `WezTerm`، `Spacedrive`، `Zed`، `Lapce`).
  - **تشخیص دقیق کرش اپلیکیشن‌های گرافیکی با `ExitCode`:** اگر کاربر خودش برنامه را ببندد (`ExitCode == 0`) نظارت آرام متوقف می‌شود؛ اما اگر برنامه ناگهانی کرش کند (`ExitCode != 0` یا نامشخص) بلافاصله ریستارت و در صورت تکرار به پیش‌فرض ویندوز برگردانده می‌شود.
  - **شناسایی خودکار** ابزارهایی که از قبل اجرا شده‌اند (مثل `smooth.exe`) بدون ایجاد نسخه تکراری.
  - ریستارت خودکار با تأخیر افزایشی (**حداکثر ۳ بار ریستارت در بازه ۵ دقیقه** با تأخیرهای `2s -> 5s -> 10s`).
  - پاک شدن سابقه کرش‌ها پس از **۶۰ ثانیه** کارکرد سالم.
  - **بازگشت خودکار به حالت پیش‌فرض ویندوز** در صورت تکرار کرش یا ناموفق بودن ریستارت.
- **بازگشت اضطراری (Emergency Restore All):** چه از داخل داشبورد، چه از منوی System Tray و چه از خط فرمان (`--restore-all`)، با یک کلیک همه ابزارهای Rust متوقف می‌شوند، دستور `smooth.exe --restore` اجرا می‌شود و از نمایش تسک‌بار اصلی ویندوز (`Shell_TrayWnd` و `Shell_SecondaryTrayWnd`) و فعال بودن `explorer.exe` اطمینان حاصل می‌شود.
- **نمایش زنده مصرف رم:** مقایسه لحظه‌ای رم مجموعه Rust با فرآیندهای اصلی شل ویندوز (`explorer`، `StartMenuExperienceHost`، `ShellHost`، `SearchHost`، `TextInputHost`، `ShellExperienceHost`، `SearchIndexer` و `WidgetService`).
- **پروفایل‌های آماده (Presets):** سه پروفایل `Recommended`، `Minimal` و `Full`.
- **فیلتر امن فایل‌های دانلودی:** فقط فایل‌های پرتابل رسمی `x64` ویندوز انتخاب می‌شوند و از دانلود فایل‌های `arm64`، `i686`، `.msi`، `-setup.exe`، `-symbols.zip`، `.sig`، `.sha256`، `.minisig` و `.pdb` جلوگیری می‌شود.
- **System Tray:** با بستن پنجره، برنامه بسته نمی‌شود و به کنار ساعت (System Tray) می‌رود تا نظارت ضد کرش همیشه فعال بماند.
- **تنظیمات امن پیش‌فرض برای Kanata:** ساخت خودکار فایل `kanata.kbd` بی‌خطر (Pass-through) تا در اولین اجرا تایپ عادی کیبورد دچار مشکل نشود.

---

## معماری و منطق بازیابی در صورت کرش

```mermaid
flowchart TD
    A["FerroWin (.NET 8 WPF + System Tray)"] --> B["InstallerService (دریافت از GitHub API)"]
    A --> C["WatchdogService (نظارت مداوم)"]
    A --> D["FallbackService (بازگشت به ویندوز)"]

    B -->|"نصب پرتابل x64"| E["D:\\software\\Installed\\<Tool> & RustCliBin"]
    C -->|"بررسی PID و رم"| F{"آیا ابزار ناگهانی بسته شد؟"}
    F -->|"خیر"| G["به‌روزرسانی رم و صفر کردن شمارنده کرش پس از ۶۰ ثانیه"]
    F -->|"بله"| H{"تعداد کرش <= 3 در بازه ۵ دقیقه؟"}
    H -->|"بله"| I["صبر کوتاه (2s / 5s / 10s) و ریستارت خودکار"]
    I -->|"موفق"| C
    I -->|"ناموفق"| D
    H -->|"خیر (کرش تکراری)"| D
    D -->|"اجرای جایگزین اصلی ویندوز"| J["Taskbar / Explorer / Taskmgr / Notepad / Photos / Terminal"]
```

---

## فهرست کامل ۲۷ پروژه Rust معرفی‌شده و پشتیبانی‌شده

تمامی ابزارها مستقیماً از مخازن **رسمی گیت‌هاب** سازندگانشان دریافت می‌شوند.

### ۱. ابزارهای شل و پس‌زمینه (`Daemon` — تحت نظارت دائمی)

| ردیف | نام پروژه | مخزن گیت‌هاب | جایگزین در ویندوز | رم تقریبی | رفتار هنگام کرش (Fallback) |
| :-: | :--- | :--- | :--- | :---: | :--- |
| ۱ | **Smooth (Custom)** | [naserme/smooth-custom](https://github.com/naserme/smooth-custom) *(فورک عمومی GPL-3.0 از [fursonek/smooth](https://github.com/fursonek/smooth))* | تسک‌بار، منوی استارت، Alt+Tab، Quick Settings و کلیپ‌بورد | ~25 MB | اجرای `smooth.exe --restore`، اطمینان از اجرای `explorer.exe` و نمایش مجدد تسک‌بار اصلی ویندوز. شامل فولدرهای منوی Start و جابجایی آیکون‌ها، سینک دوطرفه استارت ویندوز ۱۱، Jump List، افزودن از کلیک راست اکسپلورر، اکشن بار ۲۴گزینه‌ای `Win+A`، فیکس پروفایل‌های کروم و نمایشگر/سوییچر زنده زبان کیبورد (`ENG`/`PER`). |
| ۲ | **Komorebi** | [LGUG2Z/komorebi](https://github.com/LGUG2Z/komorebi) | Snap Layouts / مدیریت پنجره‌ها | ~18 MB | توقف کامل `komorebic` و `komorebi` و بازگشت پنجره‌ها به حالت شناور عادی ویندوز. |
| ۳ | **whkd** | [LGUG2Z/whkd](https://github.com/LGUG2Z/whkd) | شورتکات‌های سراسری / PowerToys Shortcuts | ~6 MB | توقف تمیز فرآیند و فعال ماندن شورتکات‌های اصلی ویندوز. |
| ۴ | **Ropy** | [weihyo/ropy](https://github.com/weihyo/ropy) | تاریخچه کلیپ‌بورد (`Win+V`) | ~20 MB | توقف تمیز و بازگشت `Win+V` بومی ویندوز. |
| ۵ | **Kanata** | [jtroo/kanata](https://github.com/jtroo/kanata) | PowerToys Keyboard Manager | ~8 MB | توقف فرآیند و بازگشت فوری کیبورد به چیدمان پیش‌فرض ویندوز. |
| ۶ | **AppSwitcher** | [vyom027/AppSwitcher](https://github.com/vyom027/AppSwitcher) | سوئیچر Alt+Tab تاچ‌پد | ~12 MB | توقف تمیز و فعال شدن سوئیچر اصلی Alt+Tab ویندوز. |

### ۲. جایگزین اپلیکیشن‌های گرافیکی (`OnDemandApp` — تحت نظارت هنگام باز بودن)

| ردیف | نام پروژه | مخزن گیت‌هاب | جایگزین در ویندوز | رم تقریبی | رفتار هنگام کرش (Fallback) |
| :-: | :--- | :--- | :--- | :---: | :--- |
| ۷ | **Arke** | [Koimsurai/Arke](https://github.com/Koimsurai/Arke) | فایل اکسپلورر (`File Explorer`) | ~20 MB | اجرای `explorer.exe` اصلی ویندوز. *(دانلود فقط از GitHub Releases رسمی / Scoop).* |
| ۸ | **Argus** | [Ray-lea/Argus](https://github.com/Ray-lea/Argus) | تسک منیجر و مانیتور منابع | ~45 MB | اجرای `taskmgr.exe` اصلی و بررسی/هشدار کلید رجیستری IFEO. |
| ۹ | **Oculante** | [woelper/oculante](https://github.com/woelper/oculante) | نمایشگر عکس (`Windows Photos`) | ~35 MB | باز کردن اپلیکیشن `ms-photos:` ویندوز. |
| ۱۰ | **RustNotepad** | [natebru/RustNotepad](https://github.com/natebru/RustNotepad) | دفترچه یادداشت (`Notepad`) | ~12 MB | اجرای `notepad.exe` اصلی ویندوز. |
| ۱۱ | **Alacritty** | [alacritty/alacritty](https://github.com/alacritty/alacritty) | ترمینال ویندوز (`Windows Terminal`) | ~55 MB | اجرای `wt.exe` (یا `powershell.exe` در صورت نبود `wt`). |
| ۱۲ | **RustDesk** | [rustdesk/rustdesk](https://github.com/rustdesk/rustdesk) | ریموت دسکتاپ (`mstsc.exe`) | ~50 MB | اجرای `mstsc.exe` اصلی ویندوز. |
| ۱۳ | **Jiffshot** | [Devolutions/jiffshot](https://github.com/Devolutions/jiffshot) | ابزار اسکرین‌شات (`Snipping Tool`) | ~30 MB | اجرای `SnippingTool.exe` / `ms-screenclip:` ویندوز. |
| ۱۴ | **Rust Image Viewer** | [Cosmokud/rust-image-viewer](https://github.com/Cosmokud/rust-image-viewer) | نمایشگر عکس و ویدیو (`Photos`) | ~35 MB | باز کردن اپلیکیشن `ms-photos:` ویندوز. |
| ۱۵ | **RE:Notepad** | [nikkoxgonzales/RENotepad](https://github.com/nikkoxgonzales/RENotepad) | Notepad ویندوز ۱۱ (بدون Copilot) | ~15 MB | اجرای `notepad.exe` اصلی ویندوز. |
| ۱۶ | **FerrisPad** | [fedro86/ferrispad](https://github.com/fedro86/ferrispad) | Notepad فوق‌سبک (<3 MB رم) | ~3 MB | اجرای `notepad.exe` اصلی ویندوز. |
| ۱۷ | **WezTerm** | [wezterm/wezterm](https://github.com/wezterm/wezterm) | ترمینال و Multiplexer | ~65 MB | اجرای `wt.exe` (یا `powershell.exe` در صورت نبود `wt`). |
| ۱۸ | **Spacedrive** | [spacedriveapp/spacedrive](https://github.com/spacedriveapp/spacedrive) | فایل اکسپلورر توزیع‌شده | ~85 MB | اجرای `explorer.exe` اصلی ویندوز. |
| ۱۹ | **Zed** | [zed-industries/zed](https://github.com/zed-industries/zed) | ویرایشگر متن و کد GPU-محور | ~90 MB | اجرای `notepad.exe` اصلی ویندوز. |
| ۲۰ | **Lapce** | [lapce/lapce](https://github.com/lapce/lapce) | ویرایشگر متن و کد سبک | ~70 MB | اجرای `notepad.exe` اصلی ویندوز. |

### ۳. ابزارهای فوق‌سریع خط فرمان (`CliUtility` — نصب در `RustCliBin` و ثبت در `PATH`)

| ردیف | نام پروژه | مخزن گیت‌هاب | جایگزین در ویندوز | رم Idle | توضیح کوتاه |
| :-: | :--- | :--- | :--- | :---: | :--- |
| ۲۱ | **ripgrep (`rg`)** | [BurntSushi/ripgrep](https://github.com/BurntSushi/ripgrep) | `findstr` / جستجوی متن | 0 MB | جستجوی بازگشتی Regex با سرعت بسیار بالا. |
| ۲۲ | **fd** | [sharkdp/fd](https://github.com/sharkdp/fd) | `dir /s` / جستجوی فایل | 0 MB | پیدا کردن سریع و ساده فایل‌ها. |
| ۲۳ | **bottom (`btm`)** | [ClementTsang/bottom](https://github.com/ClementTsang/bottom) | مانیتورینگ سیستم در ترمینال | 0 MB | نمایش گرافیکی CPU، رم، دیسک و پردازش‌ها در ترمینال. |
| ۲۴ | **dust** | [bootandy/dust](https://github.com/bootandy/dust) | تحلیل فضای دیسک / TreeSize CLI | 0 MB | نمایش درختی و بصری مصرف فضای پوشه‌ها. |
| ۲۵ | **dua** | [Byron/dua-cli](https://github.com/Byron/dua-cli) | Storage Sense / تحلیل تعاملی دیسک | 0 MB | بررسی موازی و حذف سریع فایل‌های حجیم. |
| ۲۶ | **ouch** | [ouch-org/ouch](https://github.com/ouch-org/ouch) | Extract All / ابزار فشرده‌سازی | 0 MB | فشرده‌سازی و استخراج یکپارچه zip، tar، 7z و zstd. |
| ۲۷ | **Nushell (`nu`)** | [nushell/nushell](https://github.com/nushell/nushell) | شل CMD / PowerShell | 0 MB | شل مدرن و ساختاریافته با Pipelineهای نوع‌دار. |

---

## پروفایل‌های آماده

| پروفایل | ابزارهای فعال | مناسب برای |
| :--- | :--- | :--- |
| **Recommended** *(پیش‌فرض)* | Smooth، Arke، Argus، Oculante، RustNotepad، Jiffshot، ripgrep، fd، dust، Nushell | بهترین تعادل بین سرعت، مصرف پایین رم و پایداری روزمره. |
| **Minimal** | Smooth، Argus، RustNotepad | سبک‌ترین مجموعه ممکن برای جایگزینی هسته ابزارها. |
| **Full** | هر ۲۷ ابزار | کاربران حرفه‌ای (مدیریت پنجره Tiling، ریمپ کیبورد، ریموت دسکتاپ، ویرایشگرهای کد و کل مجموعه CLI). |

---

## دستورات خط فرمان (CLI)

```powershell
# اجرای عادی همراه با داشبورد گرافیکی تاریک
D:\software\Installed\FerroWin\FerroWin.exe

# اجرا به صورت مستقیم در System Tray با نظارت فعال
D:\software\Installed\FerroWin\FerroWin.exe --minimized

# بازیابی اضطراری و بازگرداندن فوری تسک‌بار و ابزارهای اصلی ویندوز
D:\software\Installed\FerroWin\FerroWin.exe --restore-all

# خروجی گرفتن از وضعیت نصب و اجرای هر ۲۷ ابزار به صورت JSON
D:\software\Installed\FerroWin\FerroWin.exe --status
```

---

## تنظیمات و لاگ‌ها

تمام فایل‌های تنظیمات و لاگ در مسیر `%LOCALAPPDATA%\FerroWin\` ذخیره می‌شوند:
- `config.json` — مسیر نصب (`D:\software\Installed`)، ابزارهای فعال، پروفایل انتخابی و سیاست نگهبان (`maxRestarts`، `crashWindowSeconds`، `backoffSeconds`، `healthyUptimeSeconds`).
- `ferrowin.log` — گزارش دقیق نصب، ریستارت‌ها، کرش‌ها و بازیابی به پیش‌فرض ویندوز.
- `status.json` — خروجی وضعیت سیستم هنگام اجرای فلگ `--status`.

---

## بیلد، تست و انتشار

پیش‌نیاز: **ویندوز ۱۰/۱۱ نسخه ۶۴ بیتی** و **.NET 8 SDK**.

```powershell
# بیلد کل سولوشن
dotnet build FerroWin.sln -c Release

# اجرای تست‌های واحد (تطبیق Regex دارایی‌ها، رفتار کرش و بازیابی Watchdog، تنظیمات و PATH)
dotnet run --project tests\FerroWin.Tests\FerroWin.Tests.csproj -c Release

# ساخت بسته کامل آفلاین (FerroWin.exe + همه ۲۷ ابزار + manifest.json + فایل ZIP انتشار)
.\scripts\build-bundle.ps1 -Version 1.2.1
```

---

## سیاست نسخه‌گذاری (SemVer 2.0.0)

FerroWin به صورت دقیق از استاندارد [Semantic Versioning 2.0.0](https://semver.org/) پیروی می‌کند و تاریخچه تغییرات در [CHANGELOG.md](CHANGELOG.md) ثبت می‌شود:

- **MAJOR (`X.0.0`)** — تغییرات ناسازگار (Breaking) در ساختار تنظیمات، فلگ‌های CLI یا قراردادهای بازیابی.
- **MINOR (`1.X.0`)** — قابلیت‌های جدید سازگار با قبل (مثل `v1.1.0`: بسته آفلاین ۲۷ابزاری، تشخیص `ExitCode` کرش، آپدیت جداگانه هر ابزار).
- **PATCH (`1.1.X`)** — رفع باگ‌ها و اصلاحات جزئی بدون تغییر قابلیت‌ها.

---

## نکات ایمنی

1. **ساخت Restore Point قبل از تست:** قبل از جایگزین کردن ابزارهای شل ویندوز یک Restore Point بسازید:
   ```powershell
   # در PowerShell با دسترسی Administrator
   Enable-ComputerRestore -Drive "C:\"; Checkpoint-Computer -Description "Before FerroWin" -RestorePointType "MODIFY_SETTINGS"
   ```
2. **کلیپ‌بورد Smooth و `Win+V`:** به صورت پیش‌فرض Smooth کلید `Win+V` را جایگزین می‌کند (`clips_key = true` در `%LOCALAPPDATA%\Smooth\config.toml`). اگر مایل هستید از تسک‌بار Smooth و کلیپ‌بورد خود ویندوز به صورت همزمان استفاده کنید، این مقدار را روی `false` بگذارید.
3. **بدون دستکاری فایل‌های سیستمی:** FerroWin و ابزارهای پرتابل معرفی‌شده هیچ فایل سیستمی یا DLL ویندوز را پچ نمی‌کنند.
4. **امنیت منبع دانلود:** طبق هشدار توسعه‌دهنده **Arke**، فقط از مخزن رسمی گیت‌هاب ([Koimsurai/Arke](https://github.com/Koimsurai/Arke)) دانلود کنید — FerroWin نیز تمام فایل‌ها را صرفاً از API رسمی GitHub Releases دریافت می‌کند.

---

## قدردانی

FerroWin صرفاً یک هماهنگ‌کننده (Orchestrator) و نگهبان ایمن است. تمام ابزارهای جایگزین و CLI توسط توسعه‌دهندگان متن‌باز معرفی‌شده در جدول بالا ساخته و نگهداری می‌شوند.

# Q99 for Windows

[English](#english) | [فارسی](#فارسی)

---
<img width="1200" height="896" alt="Q99_VPN_client_infographic_features_87cac27e" src="https://github.com/user-attachments/assets/4a0aaea8-f07f-4d51-844b-5d088f25f7e2" />


## English

**Q99** is a simple, free, and open-source VPN client for Windows that brings **Aether**, **Tor**, and **Psiphon** together in one clean app, with built-in protection against DNS and IPv6 leaks.

### Features
- **5 Connection Modes:**
  - **Aether Only** (MASQUE HTTP/3 & HTTP/2, WireGuard, Gool, Nested MASQUE)
  - **Aether → Psiphon** (Chained)
  - **Tor** (Official Tor core with Direct, Built-in Snowflake, Built-in Obfs4, or Custom Bridges + Exit Country selection)
  - **Aether → Tor** (WARP + Tor)
  - **Tor → Psiphon** (Tor + Psiphon exit)
- **System-Wide Protection:** Routes all apps through the VPN with built-in DNS and IPv6 leak protection.
- **Live Stats:** View download/upload speed, data used, ping, connection timer, and exit IP.
- **System Tray Support:** Runs quietly near the Windows clock with a status-colored icon for quick Connect, Disconnect, or Exit.
- **Themes:** Light and Dark modes with separate customizable color palettes.

### Requirements
- Windows 10 or Windows 11 (64-bit).
- Administrator permission (Windows will ask automatically when you open Q99).
- **Only for the Lite version:** [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) must be installed on your PC. *(The Setup and Portable versions do not require anything extra.)*

### Which Version Should I Download?
Open the [**Releases**](https://github.com/opcxcj/Q99/releases) page and choose one of the 3 files:

1. **`Q99-Setup-vX.X.X-win-x64.exe` (Installer — Recommended for most users)**
   - Standard Windows installer. Installs Q99 with shortcuts and needs **no extra prerequisites**.
2. **`Q99-Portable-vX.X.X-win-x64.zip` (Portable)**
   - Extract anywhere and run `Q99.exe` directly without installing. Needs **no extra prerequisites**.
3. **`Q99-Lite-vX.X.X-win-x64.zip` (Lite Portable — Smallest size)**
   - Same app and features with a much smaller download size.
   - **Prerequisite:** Requires **.NET 8 Desktop Runtime (x64)** on Windows. If Windows asks to install .NET when you open it, install **".NET Desktop Runtime 8.0 (x64)"** from Microsoft's website once, then open `Q99.exe` again.

### Quick Start
1. Download and open **Q99** (click **Yes** when Windows asks for permission).
2. Go to **Settings** if you want to choose a mode, country, or theme.
3. Return to **Tunnel** and click **CONNECT**.
4. Closing the window (`×`) minimizes Q99 to the System Tray near the clock; right-click the **Q** icon and select **Exit Q99** to quit completely.

### Powered By
- [Aether](https://github.com/CluvexStudio/Aether)
- [Tor Project](https://www.torproject.org)
- [Psiphon Tunnel Core](https://github.com/Psiphon-Labs/psiphon-tunnel-core)
- [sing-box](https://github.com/SagerNet/sing-box)
- [Wintun](https://www.wintun.net)

### License
Released under the **GNU General Public License v3.0** (`LICENSE`).

---

## فارسی

**Q99** یک برنامه رایگان، ساده و متن‌باز برای ویندوز است که **Aether**، **Tor** و **Psiphon** را در یک محیط تمیز و سبک همراه با محافظت خودکار در برابر نشت DNS و IPv6 یکجا در اختیار شما می‌گذارد.

### امکانات
- **۵ حالت اتصال مختلف:**
  - **فقط Aether** (پشتیبانی از MASQUE H3/H2، WireGuard، Gool و MIM)
  - **زنجیره‌ای Aether → Psiphon**
  - **هسته رسمی Tor** (حالت مستقیم، Snowflake، Obfs4 و پل‌های دستی + امکان انتخاب کشور خروجی)
  - **زنجیره‌ای Aether → Tor**
  - **زنجیره‌ای Tor → Psiphon**
- **پوشش کل سیستم و جلوگیری از نشت:** عبور ترافیک تمام برنامه‌ها از تونل امن همراه با جلوگیری از نشت DNS و IPv6.
- **آمار زنده:** نمایش سرعت دانلود و آپلود، حجم مصرفی، پینگ، تایمر مدت اتصال و IP خروجی.
- **آیکون کنار ساعت (System Tray):** با رنگ‌های مختلف برای نمایش وضعیت اتصال و دسترسی سریع به قطع، وصل و خروج.
- **ظاهر و تم‌ها:** حالت روشن و تاریک همراه با پالت‌های رنگی اختصاصی و جداگانه برای هر حالت.

### پیش‌نیازها
- ویندوز ۱۰ یا ۱۱ (نسخه ۶۴ بیتی).
- دسترسی Administrator (هنگام باز کردن برنامه، ویندوز به‌صورت خودکار از شما تایید می‌گیرد).
- **فقط برای نسخه Lite:** نصب بودن [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) روی ویندوز. *(نسخه‌های Setup و Portable نیازی به هیچ پیش‌نیازی ندارند.)*

### کدام نسخه را دانلود کنم؟
وارد بخش [**Releases**](https://github.com/opcxcj/Q99/releases) شوید و یکی از ۳ فایل زیر را انتخاب کنید:

1. **`Q99-Setup-vX.X.X-win-x64.exe` (نسخه نصبی — پیشنهادی برای اکثر کاربران)**
   - مثل برنامه‌های عادی روی ویندوز نصب می‌شود، شورتکات می‌سازد و **هیچ پیش‌نیازی ندارد**.
2. **`Q99-Portable-vX.X.X-win-x64.zip` (نسخه پرتابل کامل)**
   - بدون نیاز به نصب؛ کافیست از حالت فشرده خارج کنید و `Q99.exe` را اجرا کنید. **هیچ پیش‌نیازی ندارد**.
3. **`Q99-Lite-vX.X.X-win-x64.zip` (نسخه لایت — کم‌حجم)**
   - از نظر امکانات دقیقاً مثل بقیه نسخه‌هاست، ولی حجم دانلود کمتری دارد.
   - **نکته و پیش‌نیاز مهم:** برای اجرای نسخه Lite باید **`.NET 8 Desktop Runtime (x64)`** روی ویندوز نصب باشد. اگر هنگام باز کردن برنامه پیغامی برای نصب دات‌نت دیدید، کافیست یک‌بار نسخه **Desktop Runtime 8.0 (x64)** را از سایت مایکروسافت دانلود و نصب کنید و دوباره برنامه را باز کنید.

### راهنمای سریع استفاده
1. برنامه **Q99** را اجرا کنید (در پنجره دسترسی ویندوز گزینه **Yes** را بزنید).
2. در صورت نیاز از بخش **Settings** حالت اتصال، کشور یا رنگ دلخواه خود را انتخاب کنید.
3. در صفحه **Tunnel** روی دکمه **CONNECT** کلیک کنید و صبر کنید تا اتصال برقرار شود.
4. با زدن دکمه بستن (`×`)، برنامه در پس‌زمینه (کنار ساعت ویندوز) باز می‌ماند؛ برای خروج کامل، روی آیکون **Q** کنار ساعت راست‌کلیک کرده و **Exit Q99** را بزنید.

### هسته‌های استفاده‌شده
- [Aether](https://github.com/CluvexStudio/Aether)
- [Tor Project](https://www.torproject.org)
- [Psiphon Tunnel Core](https://github.com/Psiphon-Labs/psiphon-tunnel-core)
- [sing-box](https://github.com/SagerNet/sing-box)
- [Wintun](https://www.wintun.net)

### لایسنس
منتشر شده تحت مجوز **GNU General Public License v3.0** (`LICENSE`).

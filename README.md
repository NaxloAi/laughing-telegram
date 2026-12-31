# Im Not Human Achievement Kit

An open-source achievement menu for **No, I'm not a Human** (Steam App 3180070), the Windows IL2CPP release. Built with MelonLoader, following the pattern of [schedule-i-cash-kit](https://github.com/Manixpcshot/schedule-i-cash-kit).

Press **F5** (or F8) anywhere to open the menu. It lists every Steam achievement for the game and can unlock one achievement or all locked achievements at once, writing the change to your Steam profile (`SetAchievement` + `StoreStats` through Steamworks).

| Control | What it does |
| --- | --- |
| **F5 / F8** | Open or close the menu (also polled through Win32, so it works even if the game does not use Unity's legacy Input module) |
| **Unlock All Achievements** | Unlocks every locked achievement. Asks for a second confirming click within 10 seconds, then verifies with Steam and reports the result |
| **Unlock** (per row) | Unlocks that single achievement immediately |
| **Search** | Filter by achievement name, description or API id |
| **Locked only** | Hide already-unlocked achievements |
| **Refresh** | Re-read the achievement list from Steam (also automatic every 2 seconds while the menu is open) |

The counter at the top shows `unlocked / total`. Unlock-all is guarded by the Steam App ID: the mod only writes when the running process belongs to app **3180070**, so it can never modify another game's profile.

## Install

Close the game, then download and run [Install-ImNotHumanKit.cmd](https://github.com/NaxloAi/laughing-telegram/releases/latest/download/Install-ImNotHumanKit.cmd). The setup window detects your Steam installation and lets you choose a different folder with **Browse**. Confirm that it points to the folder containing `NoImNotAHuman.exe`, then select **Install mod**. Setup verifies the download against the release `SHA256SUMS.txt`, installs MelonLoader if it is missing, and copies `ImNotHumanKit.dll` into the game's `Mods` folder.

For a terminal-only install, pass the game folder as the first argument to `Install-ImNotHumanKit.cmd`.

### Manual installation

1. Install [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) into the folder containing `NoImNotAHuman.exe`. IL2CPP requires the [.NET 6 Desktop Runtime (x64)](https://dotnet.microsoft.com/en-us/download/dotnet/6.0).
2. Launch the game once so MelonLoader can generate its game assemblies, then quit.
3. Download [ImNotHumanKit.dll](https://github.com/NaxloAi/laughing-telegram/releases/latest/download/ImNotHumanKit.dll) into the game's `Mods` folder.
4. Launch the game **from Steam**, wait for the main menu, and press **F5**. Select **Unlock All Achievements** and click it again within ten seconds to confirm.

Remove `Mods/ImNotHumanKit.dll` with the game closed to uninstall.

### Troubleshooting F5

- If F5 does nothing, try **F8**, or **Fn+F5** on a keyboard with media keys.
- Check `MelonLoader/Latest.log` next to `NoImNotAHuman.exe` for `[ImNotHumanKit] v0.1.1 loaded`. If that line is missing, the DLL is not in `Mods` or MelonLoader is not installed — close the game and run the installer.
- If the menu opens but says Steam is unavailable, launch the game from Steam (not directly from the exe) and press **Refresh** after the main menu has loaded.

## Build

Use the .NET 8 SDK. The mod has no compile-time dependency on game-specific types (Steamworks is called through reflection, and the UI is plain IMGUI), so it builds in CI without a local game copy. The `refs/` projects are reference-only stubs for the small MelonLoader/Unity surface the mod uses; `dotnet build` outputs them to `refs/dlls/`, and the mod references them with `Private=false` so they are never shipped — MelonLoader supplies the real assemblies at runtime.

```bash
for p in refs/*/*.csproj; do dotnet build "$p" -c Release; done
mkdir -p refs/dlls
cp refs/UnityEngine.CoreModule/bin/Release/net6.0/UnityEngine.CoreModule.dll refs/dlls/
cp refs/UnityEngine.IMGUIModule/bin/Release/net6.0/UnityEngine.IMGUIModule.dll refs/dlls/
cp refs/UnityEngine.InputLegacyModule/bin/Release/net6.0/UnityEngine.InputLegacyModule.dll refs/dlls/
cp refs/MelonLoader/bin/Release/net6.0/MelonLoader.dll refs/dlls/
dotnet build src/ImNotHumanKit/ImNotHumanKit.csproj -c Release
```

To build against a real game installation instead (the game must have booted with MelonLoader once), pass the game folder:

```powershell
dotnet build src/ImNotHumanKit/ImNotHumanKit.csproj -c Release "-p:GameDir=D:/SteamLibrary/steamapps/common/No, I'm not a Human"
```

The DLL is written to `src/ImNotHumanKit/bin/Release/net6.0`. Pushing a `v*` tag builds the DLL and publishes a GitHub release with `ImNotHumanKit.dll`, `Install-ImNotHumanKit.cmd`, and `SHA256SUMS.txt`.

---

## راهنمای فارسی

منوی دستاورد (Achievements) برای بازی **No, I'm not a Human** روی ویندوز و نسخه‌ی IL2CPP استیم (App ID برابر 3180070). با **F5** (یا F8) در هر جایی از بازی منو باز و بسته می‌شود.

- **Unlock All Achievements**: همه‌ی دستاوردهای قفل‌شده را یک‌جا باز می‌کند. چون تغییر روی پروفایل استیم نوشته می‌شود، بار اول فقط هشدار می‌دهد؛ تا ده ثانیه دوباره همان دکمه را بزن تا ثبت شود. بعد از ثبت، مود از استیم تأیید می‌گیرد و نتیجه را نشان می‌دهد.
- **Unlock** کنار هر دستاورد: فقط همان یک دستاورد را باز می‌کند.
- **Search** و **Locked only**: جست‌وجو در اسم، توضیح یا شناسه و نمایش فقط قفل‌شده‌ها.
- شمارنده‌ی بالای منو تعداد بازشده‌ها را نشان می‌دهد و لیست وقتی منو باز است هر دو ثانیه خودکار تازه می‌شود.

### نصب خودکار

بازی را ببند و [Install-ImNotHumanKit.cmd](https://github.com/NaxloAi/laughing-telegram/releases/latest/download/Install-ImNotHumanKit.cmd) را اجرا کن. پوشه‌ی بازی را تأیید کن (همان پوشه‌ای که `NoImNotAHuman.exe` داخلش است) یا با **Browse** انتخابش کن و **Install mod** را بزن. نصب‌کننده صحت فایل را با `SHA256SUMS.txt` ریلیز چک می‌کند، MelonLoader را اگر نباشد نصب می‌کند و `ImNotHumanKit.dll` را در پوشه‌ی `Mods` بازی می‌گذارد.

### نصب دستی

1. [MelonLoader 0.7.3 x64](https://github.com/LavaGang/MelonLoader/releases/tag/v0.7.3) را کنار `NoImNotAHuman.exe` نصب کن. برای نسخه‌ی پیش‌فرض بازی، [.NET 6 Desktop Runtime x64](https://dotnet.microsoft.com/en-us/download/dotnet/6.0) لازم است.
2. یک‌بار بازی را باز کن تا فایل‌های لازم ساخته شوند، بعد بازی را ببند.
3. [فایل مود](https://github.com/NaxloAi/laughing-telegram/releases/latest/download/ImNotHumanKit.dll) را در پوشه‌ی `Mods` بازی کپی کن.
4. بازی را **از استیم** اجرا کن، صبر کن منوی اصلی بیاید و **F5** را بزن. برای باز کردن همه، **Unlock All Achievements** را بزن و تا ده ثانیه دوباره بزن.

برای حذف، وقتی بازی بسته است `Mods/ImNotHumanKit.dll` را پاک کن.

### اگر F5 کار نکرد

- **F8** را امتحان کن، یا روی کیبوردهای چندرسانه‌ای **Fn+F5**.
- در `MelonLoader/Latest.log` کنار فایل بازی دنبال خط `[ImNotHumanKit] v0.1.1 loaded` بگرد. اگر نبود یعنی DLL در پوشه‌ی `Mods` نیست یا MelonLoader نصب نیست؛ بازی را ببند و نصب‌کننده را اجرا کن.
- اگر منو باز شد ولی استیم را پیدا نکرد، بازی را از استیم اجرا کن (نه مستقیم با exe) و بعد از منوی اصلی دکمه‌ی **Refresh** را بزن.

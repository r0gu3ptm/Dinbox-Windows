# Dinbox for Windows

Two independent Windows desktop apps for watching TV with your own subscription. This is an unofficial community project. No channels, playlists or accounts are supplied.

## Choose a download

Open **Releases** on GitHub and download the executable for your setup. Both builds are unsigned. Use Windows x64 with .NET Framework 4.8.

| Download | Best for | Required software |
| --- | --- | --- |
| Dinbox.exe | Running the Android TV interface in a large landscape window | Android Emulator, platform tools and Android 37.0 Google Play x86_64 system image |
| DinboxLive.exe | Watching live channels with Xtream Codes directly on Windows | [VLC 3 for Windows, 64-bit](https://www.videolan.org/vlc/download-windows.html) |

## Dinbox launcher

Install the Android components in the default SDK location under `%LOCALAPPDATA%\Android\Sdk` using [Android Studio](https://developer.android.com/studio). Enable hardware virtualisation and Windows Hypervisor Platform. Run Dinbox.exe and wait for the first boot. Sign in inside Android.

The launcher embeds Dinbox.TV STB 2.6.1. It creates a separate Android device named DinboxTV_261 under `%LOCALAPPDATA%\DinboxTV` and uses port 5584. It fits the 16:9 picture to your current monitor, leaving space for the taskbar and emulator controls. To resize an open instance, run `Dinbox.exe --maximize-only`.

## Dinbox Live

Install VLC at `C:\Program Files\VideoLAN\VLC`. Open DinboxLive.exe, select **Xtream Codes**, and enter the server URL, port and credentials issued by your provider. Start with Automatic stream format. Choose a category, search for a channel and press Enter or double-click. F11 toggles full screen. Escape returns to the window.

Use **Toggle favourite** to mark channels. Guide listings, same-host channel logos and catch-up depend on the provider. This app has no movie or series catalogue. **More options** includes local playlists, direct streams and an experimental Smarty integration for providers that explicitly supply API access.

Prefer HTTPS. Xtream credentials are included in request URLs that servers can log. HTTP exposes them in transit. Optional automatic sign-in uses Windows account encryption. **More options → Sign out and forget login** removes the saved account. Keep your login, playlist URLs, logs and screenshots with account details out of public issues.

## Build and test

Run PowerShell from the source directory. The build uses the .NET Framework compiler on Windows x64.

```powershell
.\build.ps1
```

To also build the launcher, provide a local copy of the matching STB APK. The build checks its SHA-256 before embedding it.

```powershell
.\build.ps1 -Apk 'C:\path\to\dinbox_2.6.1_2060100_stb.apk'
```

Output goes to `build`. With Python 3, FFmpeg and VLC installed, run `python test.py` to test live playback, mock authentication, favourites, guide parsing and replay link generation against a loopback server. The test uses fictional accounts.

## Removing the apps

Close both apps and the emulator before removing the executables. To erase saved data, remove only the corresponding folder under Local AppData. DinboxTV holds the virtual device and its Android login. DinboxLive holds optional encrypted sign-in and favourite IDs.

The APK and icon belong to their respective rights holders. VLC and the Android SDK are separate dependencies.

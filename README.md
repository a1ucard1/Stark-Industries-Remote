# Stark Remote 2.1.1 for Windows x64

Stark Industries · [Download version 2.1.1](https://github.com/a1ucard1/StarkRemote/releases/tag/v2.1.1) · [English](Preview.png) · [Deutsch](Preview-de.png) · [Русский](Preview-ru.png)

![Stark Remote setup](Preview-de.png)

[Light mode](Light-de.png) · [Connection test](Connected.png) · [Progress](Progress.png) · [Completion](Complete.png) · [Connection error](Error.png)

## Before installing

Use **Test connection** to check both WSS endpoints without installing anything. The check uses TLS 1.2 with certificate validation. It does not change RustDesk settings or start a desktop session.

Setup opens in dark mode. Use the theme button beside the language controls to switch modes. The progress bar tracks setup stages. If an error occurs after installation starts, check the installed client before trying again.

Use StarkRemote-Setup-x64.exe on a clean Windows 10 or 11 x64 computer with .NET Framework 4.8, IPv6 connectivity and administrator access. The wrapper is unsigned. Compare the file hash against SHA256.txt obtained through a trusted channel.

Choose EN, DE or RU. Setup follows the Windows display language by default and initializes the RustDesk language for the account running setup if no local preferences exist. Existing preferences are preserved.

**Deutsch** — Mit „Verbindung testen“ können Sie beide WSS-Verbindungen ohne Installation prüfen. Zum Installieren „Prüfen und installieren“ wählen. Für die Installation sind eine Internetverbindung (IPv6 und GitHub) und Administratorrechte erforderlich. Wenn RustDesk bereits installiert ist oder läuft, stoppt die Installation zum Schutz aktiver Verbindungen. Der separate Verbindungstest bleibt verfügbar.

**Русский** — Нажмите «Проверить связь» для проверки без установки. Для установки нажмите «Проверить и установить». Нужны интернет (IPv6 и GitHub) и права администратора. Существующие установки не изменяются.

Select **Check and install**. Setup first checks secure WebSocket upgrades at https://stark-indu.dynv6.net on /ws/id and /ws/relay. If that fails, verify DNS and IPv6 and retry. Never bypass a certificate warning. The installer does not change DNS, firewall or router settings.

Setup queries the latest stable upstream release on GitHub every time. It uses the embedded MSI when its SHA-256 matches or downloads the matching x64 MSI. Windows must verify a valid Purslane signature and the checksum must match GitHub. If checks fail, setup stops. There is no scheduled updater and existing installations are left alone. Setup installs the verified RustDesk Windows MSI as a remote access service, then applies and checks the settings below. The service may start with its defaults during installation. Open Stark Remote on the desktop and confirm Ready in RustDesk. Registration does not control another device, preapprove connections or create a permanent password. The official application retains its own branding.

| Setting | Value |
|---|---|
| ID | stark-indu.dynv6.net:21116 |
| Relay | stark-indu.dynv6.net:21117 |
| API | https://stark-indu.dynv6.net |
| Public key | GBC2koNarZiO5SJkNxVkoGfaOokicqEWF+9CSHFcYWw= |
| WebSocket | Enabled on 443 |
| Insecure TLS fallback | Disabled |

If setup fails after MSI installation, settings may be incomplete. Check RustDesk Settings > Network before use. To remove, uninstall RustDesk through Windows Installed apps, then remove the Stark Remote shortcut from the public desktop and the Stark Remote folder in Program Files.

## Build and verification

Run build.ps1 in PowerShell on Windows x64. It downloads the pinned MSI if absent, verifies SHA-256, builds the logo and installer and runs Verify.cs. The tests inspect the embedded payload and render the localized interface in both themes. They check layout at five scales and simulate progress, error and completion states. They simulate settings writes and rejection of missing settings and damaged packages. They do not execute the installer or RustDesk. A full installation on a clean Windows PC still needs testing.

Run `.\Verify.exe --online` after building to test both WSS handshakes and validate the latest MSI from GitHub without installing it.

RustDesk is distributed under the GNU AGPL v3. See RustDesk-LICENCE.txt, [upstream source](https://github.com/rustdesk/rustdesk/tree/1.5.5) and [release](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5). For redistribution, provide the corresponding source including submodules and build scripts as required by the license.

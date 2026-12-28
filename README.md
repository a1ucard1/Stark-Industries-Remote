# Stark Remote 2.2.2

**Stark Industries** · Windows x86 and x64 · English · Deutsch · Русский

[**Download setup**](https://github.com/a1ucard1/Stark-Industries-Remote/releases/download/v2.2.2/StarkRemote-Setup.exe) · [**Connection test**](https://github.com/a1ucard1/Stark-Industries-Remote/releases/download/v2.2.2/StarkRemote-Verbindungstest.exe) · [SHA-256 checksums](https://github.com/a1ucard1/Stark-Industries-Remote/releases/download/v2.2.2/SHA256.txt)

Stark Remote sets up the official RustDesk client for remote support through the Stark Industries server. Setup verifies both secure WebSocket connections on port 443, installs the RustDesk service and creates one **Stark Remote** desktop shortcut. It does not set a permanent password.

![Stark Remote setup in German](Preview-de.png)

| Language | Dark | Light |
|---|---|---|
| English | [Setup](Preview.png) | [Setup](Light-en.png) |
| Deutsch | [Installation](Preview-de.png) | [Installation](Light-de.png) |
| Русский | [Установка](Preview-ru.png) | [Установка](Light-ru.png) |

[Windows 7 SP1](Win7-Preview-de.png) · [Windows 10 x86](Win10x86-Preview-de.png) · [Connection verified](Connected.png) · [Progress](Progress.png) · [Complete](Complete.png) · [Existing installation](Existing.png) · [Connection error](Error.png)

The Stark Remote setup, launcher and standalone test are unsigned. Compare the downloads against SHA256.txt before use. Setup checks the RustDesk package hash and verifies its publisher signature.

## Requirements

- **Windows** — Windows 10 x86 or x64, Windows 11 x64, or Windows 7 **SP1** x86 or x64 (experimental). One installer selects the RustDesk client.
- **Runtime** — Install the [.NET Framework 4.8 Runtime](https://dotnet.microsoft.com/en-us/download/dotnet-framework/net48) or a compatible later 4.x version for both programs.
- **Network** — Working IPv6 and DNS, TLS 1.2, trusted root certificates and outbound TCP 443. Windows 10 and 11 also need GitHub access to download the current RustDesk release. Windows 7 uses the bundled client.
- **Setup** — Run as administrator on a PC with no installed or running RustDesk or Stark Remote. The x86 setup also stops if a public RustDesk desktop shortcut already exists. The standalone connection test can run without admin rights.
- **Windows 7** — Requires Service Pack 1, [SHA-2 support](https://support.microsoft.com/en-us/servicing/os/windows/2020/09/2019-sha-2-code-signing-support-requirement-for-windows-and-wsus) (KB4490628 and KB4474419 or superseding updates), and current root certificates. Restart after updates.

**Tiny7 limitation** — On the tested 32-bit Tiny7 image, version 2.2.2 stopped at .NET initialization with `v4.0.30319`. The modified image lacks components required by SP1, and .NET 4.8 setup rejected the OS. The standard Windows 7 Professional SP1 x86 image passed with the requirements above.

### Deutsch · Voraussetzungen

Windows 10 (32 oder 64 Bit), Windows 11 (64 Bit) oder Windows 7 SP1 (32 oder 64 Bit, experimentell). Beide Programme benötigen .NET Framework 4.8 oder eine kompatible neuere 4.x-Version, IPv6, DNS, TLS 1.2, aktuelle Stammzertifikate und ausgehenden TCP-Port 443. Unter Windows 10 und 11 ist zusätzlich Zugriff auf GitHub erforderlich. Windows 7 benötigt die SHA-2-Updates KB4490628 und KB4474419 oder deren Nachfolger. Unter Windows 7 Professional SP1 und Windows 10 22H2 wurde die 32-Bit-Installation erfolgreich getestet. Auf dem getesteten Tiny7 startet das Setup wegen der fehlenden .NET-Laufzeit nicht.

Für die Installation sind Administratorrechte erforderlich. RustDesk und Stark Remote dürfen weder installiert sein noch laufen. Beim 32-Bit-Client darf auf dem öffentlichen Desktop keine RustDesk-Verknüpfung vorhanden sein. Der separate Verbindungstest läuft ohne Administratorrechte.

### Русский · Требования

Windows 10 (32 или 64 бита), Windows 11 (64 бита) или Windows 7 SP1 (32 или 64 бита, экспериментальная поддержка). Для обеих программ нужны .NET Framework 4.8 или совместимая более новая версия 4.x, IPv6, DNS, TLS 1.2, актуальные корневые сертификаты и исходящий доступ по TCP 443. Для Windows 10 и 11 также нужен доступ к GitHub. Для Windows 7 требуются обновления SHA-2 KB4490628 и KB4474419 или заменяющие их обновления. Установка успешно проверена в 32-разрядных версиях Windows 7 Professional SP1 и Windows 10 22H2. В проверенной сборке Tiny7 установщик не запускается из-за отсутствия среды .NET.

Для установки нужны права администратора. RustDesk и Stark Remote не должны быть установлены или запущены. Для 32-битного клиента на общем рабочем столе не должно быть ярлыка RustDesk. Отдельная проверка соединения работает без прав администратора.

## Choose a download

- **StarkRemote-Setup.exe** runs as administrator and automatically selects the RustDesk package. Use it on a clean Windows PC. Existing RustDesk installations and active clients stop setup before any installation changes.
- **StarkRemote-Verbindungstest.exe** runs without elevation and tests DNS, TCP 443 and both WSS handshakes. Its window stays open. It writes a local report to the temporary folder and supports copying the result. It does not install or launch RustDesk.

| Windows target | Selected RustDesk client |
|---|---|
| Windows 7 SP1, 32-bit or 64-bit | Bundled 1.5.5 legacy x86 Sciter EXE |
| Windows 10, 32-bit | Latest stable x86 Sciter EXE |
| Windows 10 or 11, 64-bit | Latest stable x64 MSI |

Windows 7 has reached end of support. See [Microsoft .NET requirements](https://learn.microsoft.com/dotnet/framework/get-started/system-requirements) and [RustDesk legacy client guidance](https://github.com/rustdesk/rustdesk/issues/10085).

Windows 7 uses the signed embedded 32-bit package to avoid a dependency on GitHub TLS compatibility and future changes to the legacy build. Windows 10 and 11 require GitHub access. If the latest release has no verified package for the selected architecture, installation stops. A new RustDesk version requires a fresh compatibility check. No background updater is installed.

## Connection test

Choose **Test connection**, **Verbindung testen** or **Проверить связь** in setup to test the hostname without installing anything. The standalone diagnostic can also test the reference IPv6 address when DNS fails. This reference address can change. Direct connectivity does not establish that DNS works. Both modes validate the server certificate. A successful handshake does not demonstrate RustDesk registration or a full remote desktop session.

## Startup and remote access

Setup checks that the Windows service is running before configuring it. You can check its start mode in Windows Services under **RustDesk**. The installer does not set a permanent password, enable unattended access, or change firmware or Wake-on-LAN settings. Waking a sleeping computer requires a compatible network adapter and a wake request on the computer’s local network.

## Installation

Choose EN, DE or RU. Select **Check and install**. After installation, open Stark Remote on the desktop and confirm the Ready status. The official client may start with its defaults while setup applies the server configuration. It does not create an unattended password. Existing language preferences are preserved.

Setup leaves one new desktop shortcut, **Stark Remote**. The official 32-bit installer creates a second public desktop shortcut during installation. Once setup verifies its own link, it removes only the newly created RustDesk link if it targets the installed program with no arguments. A pre-existing public RustDesk link blocks the legacy installation to prevent an overwrite. The RustDesk Start menu entry remains available.

For the 32-bit Sciter client, the branded shortcut runs a small launcher as the signed-in user. It brings the existing RustDesk window forward or starts the official client. If the title bar is unreachable it centers the window on the primary display. The launcher then exits. Opening RustDesk directly bypasses this check. On 64-bit Windows 10 and 11 the branded shortcut opens the native client directly.

**Deutsch** — „Prüfen und installieren“ wählen. Windows 7 SP1 verwendet den integrierten 32-Bit-Client. Unter Windows 10 und 11 wird die passende Version über GitHub ermittelt. Vorhandene Installationen bleiben unverändert. Auf dem Desktop bleibt nur die neue Verknüpfung „Stark Remote“. Sie holt das Fenster des 32-Bit-Clients bei Bedarf zurück auf den Bildschirm.

**Русский** — Нажмите «Проверить и установить». Для Windows 7 SP1 используется встроенная 32-битная версия. Для Windows 10 и 11 версия подбирается через GitHub. Существующие установки не изменяются. На рабочем столе остаётся один новый ярлык «Stark Remote». Если окно 32-битного клиента оказалось за пределами экрана, этот ярлык вернёт его на экран.

| Setting | Value |
|---|---|
| ID | stark-indu.dynv6.net:21116 |
| Relay | stark-indu.dynv6.net:21117 |
| API | https://stark-indu.dynv6.net |
| Public key | GBC2koNarZiO5SJkNxVkoGfaOokicqEWF+9CSHFcYWw= |
| WebSocket | Enabled on 443 |
| Insecure TLS fallback | Disabled |

If installation stops after the client is installed, check **Settings > Network** before use. To uninstall, remove RustDesk through the Windows control panel. Remove the Stark Remote shortcut and the Stark Remote program folder separately.

## Build and verification

Stark.png contains the original Stark Industries logo. The installer displays the full wordmark. Mark.cs builds the Windows icons from the round emblem for the installer, connection test and new desktop shortcuts. The official RustDesk client keeps its own branding.

The installer embeds [Russo One](https://github.com/google/fonts/tree/main/ofl/russoone) by Jovanny Lemonad and [PT Sans](https://github.com/google/fonts/tree/main/ofl/ptsans) by ParaType. Both typefaces load in memory. Setup does not install fonts in Windows. The source and installer include the [Russo One license](RussoOne-OFL.txt) and [PT Sans license](PTSans-OFL.txt).

Run **build.ps1** on a Windows build machine with PowerShell 5.1 or later and .NET Framework 4.8. The script downloads the official RustDesk 1.5.5 MSI and Sciter EXE as needed, checks pinned hashes and builds the installer, connection test and embedded launcher. The test harness checks package selection, publisher trust, invalid packages, WSS response handling, service readiness, simulated settings writes, desktop shortcut handling, window placement, staging locks, and localized layouts. Use **build.ps1 -Online** to check current GitHub release assets, both WSS endpoints and the connection report. No test starts RustDesk or performs a real installation.

Full installation tests passed on Windows 7 Professional SP1 x86 in German and Windows 10 Enterprise Evaluation 22H2 x86 in VirtualBox using build 2.2.2.2. On both guests, setup verified both WSS handshakes, the signed RustDesk 1.5.5 client and all seven server settings. Both clients reached **Ready** after closing and reopening the window. Only one new desktop shortcut remained. On Windows 7 the RustDesk service was running and set to automatic startup. On Windows 10 three shortcut launches reused the same window and recovered its position from off screen.

Public build 2.2.2.3 updates the installer panel with Russo One headings, PT Sans instructions and numbered steps. The installer and connection test use Aqua (#00DBF0 in dark mode). The original logo, backgrounds, server illustration and installation logic are unchanged. This build passed automated x86 and x64 checks, including both WSS handshakes. A full x64 installation and an interactive remote-control session remain untested.

RustDesk is distributed under the GNU AGPL v3. See RustDesk-LICENCE.txt, [upstream source](https://github.com/rustdesk/rustdesk/tree/1.5.5) and [release](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5). For redistribution, provide the corresponding source including submodules and build scripts as required by the license.

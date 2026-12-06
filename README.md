# RAID: Redirect All Internet Downloads

RAID is a small Windows utility that makes large downloads faster without changing how you download. You keep using your browser and other apps as usual. RAID sits in between, notices when a response is a large file, and has [aria2](https://aria2.github.io/) fetch it over several parallel connections. The file still arrives in the app that asked for it, in the place that app saves it.

It helps most with servers that cap the speed of each connection. In one test against the Internet Archive, a download went from roughly 600 kbps to roughly 10 Mbps with interception on. If your own internet connection is the bottleneck, parallel streams will not make it faster.

Everything runs locally. There is no account, no cloud service and no telemetry.

## Contents

1. [How it works](#how-it-works)
2. [Requirements](#requirements)
3. [Building](#building)
4. [Using RAID](#using-raid)
5. [Settings](#settings)
6. [HTTPS acceleration and the local certificate](#https-acceleration-and-the-local-certificate)
7. [What gets accelerated](#what-gets-accelerated)
8. [Limitations](#limitations)
9. [Troubleshooting](#troubleshooting)
10. [Files RAID creates](#files-raid-creates)
11. [Project layout](#project-layout)
12. [Credits and licensing](#credits-and-licensing)

## How it works

RAID has three parts that all run on your machine.

**A local proxy.** When you press Start, RAID listens on `127.0.0.1:8877` and points the Windows proxy setting for your user account at that address. Browsers and most desktop apps follow that setting, so their traffic now passes through RAID. Ordinary traffic such as pages, API calls and WebSockets is forwarded unchanged.

**aria2c as a child process.** RAID starts a hidden `aria2c.exe` and controls it over aria2's JSON-RPC interface. That interface listens only on the loopback adapter and is protected by a random secret generated on every start. aria2c is told to exit if RAID exits, so it never lingers.

**The hand-off.** For every response, RAID reads the headers. If the response is a large file that supports range requests:

1. RAID gives the same URL to aria2c, along with the original cookies, referrer, authorization and user agent, so the server sees an identical request.
2. The original response is kept open and unread while aria2c starts. If aria2c cannot take the download for any reason, the original response is forwarded as if RAID were not there.
3. Once aria2c is receiving data, the original connection is dropped. aria2c downloads the file in pieces, in order, over the configured number of connections.
4. RAID streams the completed pieces back to the waiting app, in order. The app sees a normal download that simply finishes sooner.
5. If aria2c fails part way through, RAID finishes the remainder over a single ordinary connection using a range request.

When you press Stop or close RAID, the previous Windows proxy settings are restored. They are also backed up to disk first, so if RAID is ever killed or crashes, the next launch restores them before doing anything else.

## Requirements

1. Windows 10 or later
2. .NET Framework 4.7.2 or later (included with current Windows versions)
3. Visual Studio 2019 or later with the .NET desktop development workload, to build
4. `aria2c.exe` (64 bit, version 1.37.0 was used during development). See [Building](#building) for where it goes.

Administrator rights are not required. All settings RAID changes are per user.

## Building

1. Clone the repository.
2. Make sure `RAID_DM/tools/aria2c.exe` exists. If it is not in the repository, download the Windows 64 bit build from the [aria2 releases page](https://github.com/aria2/aria2/releases), and copy `aria2c.exe` into `RAID_DM/tools/`. Copy aria2's `COPYING` file there as `aria2-COPYING.txt`.
3. Open `RAID_DM.slnx` in Visual Studio and build, or build from a Developer Command Prompt:

```
msbuild RAID_DM\RAID_DM.csproj /p:Configuration=Release
```

The build copies `aria2c.exe` next to `RAID_DM.exe`. The output folder is self contained and can be moved anywhere.

The main window (`MainForm`) is a standard designer backed form, so it opens and can be edited in the Visual Studio WinForms designer.

## Using RAID

1. Run `RAID_DM.exe`.
2. Press **Start**. The header changes to "Interception is on".
3. Download something large in your browser as you normally would.
4. Watch the **Downloads** tab. Each accelerated file shows its source, size, progress, current speed and the number of active streams.
5. Press **Stop** to turn interception off and restore your previous proxy settings.

Other things to know:

1. Minimizing the window sends RAID to the notification area. Double click the icon to bring it back, or right click it for Open, Start or Stop, and Exit.
2. Closing the window exits RAID and turns interception off.
3. Only one copy of RAID runs at a time.
4. HTTPS downloads are not accelerated until you turn that on. Since most downloads today use HTTPS, read the [HTTPS section](#https-acceleration-and-the-local-certificate) below.

## Settings

Settings are on the **Settings** tab and take effect when you press **Apply**. If a change needs interception to restart, RAID restarts it for you.

| Setting | Default | Meaning |
| --- | --- | --- |
| Parallel streams per download | 8 | How many connections aria2c opens for one file. The range is 1 to 16, which is the most aria2 allows per server. |
| Accelerate files larger than (MB) | 5 | Responses smaller than this are forwarded untouched. Small files gain little from splitting. |
| Local proxy port | 8877 | The loopback port RAID listens on. Change it if something else uses that port. |
| aria2c location | blank | Leave blank to use the bundled copy. RAID looks next to its own exe, then in a `tools` folder, then on your `PATH`. |
| Accelerate HTTPS downloads | off | Lets RAID see HTTPS responses so it can accelerate them. Requires the RAID certificate. |
| Start RAID when I sign in to Windows | off | Adds a per user startup entry that launches RAID minimized. |
| Begin intercepting as soon as RAID opens | off | Presses Start for you on launch. |
| Hosts to leave untouched | empty | One host per line. A listed host and all of its subdomains are never decrypted and never accelerated. |

More streams is not always better. Some servers limit connections per client and will refuse or throttle the extras. If a site behaves badly, lower the stream count or add the host to the untouched list.

## HTTPS acceleration and the local certificate

HTTPS traffic is encrypted between the app and the server, so a proxy normally cannot tell a file download from anything else. To accelerate HTTPS downloads, RAID has to decrypt that traffic locally, look at the response headers, and encrypt it again. This is the same technique used by debugging tools such as Fiddler.

When you turn on **Accelerate HTTPS downloads**, RAID:

1. Generates a root certificate named **RAID Local Root CA** on your machine.
2. Stores its private key in `%APPDATA%\RAID\root-ca.bin`, encrypted with Windows DPAPI for your user account.
3. Asks Windows to trust that certificate for your user account only. Windows shows its own confirmation prompt.

After that, RAID presents a certificate signed by this root for each HTTPS site, and makes its own verified connection to the real server.

You should understand what this means before turning it on:

1. While interception is on, RAID can read the HTTPS traffic of apps that use the Windows proxy. RAID only inspects headers to detect downloads and does not log or store traffic, but you are trusting this program with that position.
2. The real server certificate is still validated by RAID using normal Windows rules. If a site has an invalid certificate, the connection fails instead of being silently accepted.
3. Anyone who obtains your root private key could impersonate websites to you. The key is tied to your Windows account by DPAPI and never leaves the machine. Do not copy `root-ca.bin` anywhere.
4. Each machine and user gets its own unique root. Nothing is shared between installations.

To undo it, press **Remove certificate** on the Settings tab. That removes the root from your trusted certificates and deletes the private key.

If HTTPS acceleration is off, or the certificate is not installed, HTTPS traffic passes through RAID as an opaque tunnel and is not accelerated. Plain HTTP downloads are still accelerated.

Some apps refuse the RAID certificate because they pin their own certificates or use their own trust store. RAID notices repeated refusals from a host and passes that host through untouched for the rest of the session. You can make that permanent by adding the host to the untouched list.

## What gets accelerated

A response is handed to aria2c only when all of these are true:

1. The request is a `GET` and the response status is `200`.
2. The request did not ask for a byte range. Resumed downloads and most media streaming use ranges and are left alone.
3. The response declares its size with `Content-Length` and is at least the configured minimum.
4. The server advertises range support with `Accept-Ranges: bytes`.
5. The response is not compressed with `Content-Encoding`.
6. The host is not on the untouched list.

Everything else is forwarded exactly as received.

## Limitations

1. **Only apps that use the Windows proxy setting are covered.** That includes Chrome, Edge and most desktop software. Apps that ignore the system proxy, some games and launchers, Windows services, and many command line tools are not intercepted. True system wide capture would need a kernel network driver, which this project does not use.
2. **Firefox** follows the system proxy by default, but keeps its own certificate settings. If HTTPS sites show certificate errors in Firefox, make sure `security.enterprise_roots.enabled` is `true` in `about:config`.
3. **Existing proxies are not chained.** If you already use a system proxy or a PAC script, RAID replaces it while running and restores it afterwards. RAID itself always connects directly.
4. **Disk use.** An accelerated file is written once to RAID's cache and once by the receiving app. You briefly need free space for both. The cache copy is deleted when the download ends.
5. **One time links.** Some sites issue download URLs that work only once. aria2c cannot reuse those, so RAID falls back to forwarding the original response at normal speed.
6. **HTTP/2 and HTTP/3.** Intercepted HTTPS connections are served as HTTP/1.1. This is invisible in normal use.
7. **Your line speed is the ceiling.** Parallel streams work around per connection limits on the server side. They cannot exceed what your connection provides.

## Troubleshooting

**The internet stopped working after RAID was force closed.**
Start RAID again. On launch it restores the proxy settings it saved. You can also turn the proxy off by hand in Windows Settings under Network and Internet, Proxy.

**"aria2c.exe was not found."**
Put `aria2c.exe` next to `RAID_DM.exe`, or set its location on the Settings tab.

**"Port 8877 is already in use."**
Pick a different port on the Settings tab and press Apply.

**A download shows up in the log as "could not be accelerated and was passed through".**
aria2c could not fetch the same file, usually because of a one time link or a server that rejects extra connections. The download still completes normally through the original connection.

**HTTPS downloads are not being accelerated.**
Check that "Accelerate HTTPS downloads" is ticked, that the label next to it says "Certificate installed", and that the header says HTTPS acceleration is on.

**A specific site or app misbehaves while RAID is on.**
Add its host name to "Hosts to leave untouched" and press Apply.

The **Log** tab records every start, stop, accelerated file and fallback, and is the first place to look.

## Files RAID creates

| Location | Purpose |
| --- | --- |
| `%APPDATA%\RAID\settings.xml` | Your settings |
| `%APPDATA%\RAID\proxy-backup.txt` | Your previous Windows proxy settings, present only while interception is on |
| `%APPDATA%\RAID\root-ca.bin` | The encrypted private key of the local root certificate, present only if you enabled HTTPS acceleration |
| `%LOCALAPPDATA%\RAID\cache` | Temporary download pieces, emptied on start and stop |

RAID also writes these per user registry values: the proxy values under `HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings` while interception is on, and a `RAID` entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` if you enable start with Windows.

To remove RAID completely: press Stop, remove the certificate from the Settings tab, untick start with Windows and press Apply, exit, then delete the program folder and the two `RAID` folders above.

## Project layout

| File | Role |
| --- | --- |
| `Program.cs` | Entry point. Single instance check and proxy restore safety nets. |
| `MainForm.cs`, `MainForm.Designer.cs` | The window, tray icon and settings UI. |
| `RaidEngine.cs` | Starts and stops everything. Owns the listener and the download list. |
| `ProxyConnection.cs` | Handles one client connection: forwarding, HTTPS interception, and the aria2c hand-off. |
| `HttpIo.cs` | HTTP header parsing and body forwarding helpers. |
| `Aria2Client.cs` | Launches aria2c and talks to it over JSON-RPC. |
| `CertificateAuthority.cs` | Creates, installs and removes the local root, and issues per site certificates. |
| `SystemProxy.cs` | Switches and restores the Windows proxy setting. |
| `AppSettings.cs` | Settings storage and the log fan-out. |

The project targets .NET Framework 4.7.2 and uses no NuGet packages.

## Credits and licensing

Downloads are performed by [aria2](https://github.com/aria2/aria2), which is licensed under the GNU General Public License version 2. RAID runs aria2c as a separate, unmodified program. If you distribute a build of RAID that includes `aria2c.exe`, include aria2's license text (`aria2-COPYING.txt`) and comply with its terms, including making the corresponding aria2 source available. The aria2 source is published at the link above.

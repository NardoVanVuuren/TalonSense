<p align="center">
  <img src="assets/talon.png" alt="Three mint talons forming a cooling fan" width="96">
</p>

<h1 align="center">TalonSense</h1>

<p align="center">
  <strong>Two fans, four AC profiles, one Windows tray icon.</strong><br>
  See CPU and GPU temperatures at a glance. Close the panel to stop polling.
</p>

<p align="center">
  <a href="#build-and-run">Build and run</a> ·
  <a href="docs/SAFETY.md">Safety and recovery</a> ·
  <a href="docs/VALIDATION.md">Hardware tests</a> ·
  <a href="LICENSE">GPL-3.0-only</a>
</p>

> [!WARNING]
> **Experimental.** One tested configuration, **Acer Predator PHN16S-71 · BIOS V1.26 · Windows 11 x64**.
> This independent utility sends firmware commands with administrator privileges. Use one controller at a time. Read the [safety guide](docs/SAFETY.md) before starting. No affiliation with or endorsement by Acer.

<p align="center">
  <a href="docs/TalonSense.mp4"><img src="docs/walkthrough.gif" alt="TalonSense shows temperatures, switches to Performance, adjusts each fan and returns to Balanced and Auto" width="880"></a><br>
  <em>Real interface, simulated readings.</em> &nbsp;
  <a href="docs/TalonSense.mp4">22-second video</a> · <a href="docs/panel.png">Still image</a>
</p>

> [!NOTE]
> The [native BLOOD edition](TalonSense.Blood/README.md) is available for source review. Its fan and power writes have offline coverage only. The build instructions and hardware results below cover the original C# edition.

## What it does

| Control | What changes |
| --- | --- |
| **Power mode** | Quiet, Balanced, Performance or Turbo on AC. Eco and Balanced on battery. Windows keeps its own power plan. |
| **Auto** | Returns both fans to firmware control. Also available by right-clicking the tray icon. |
| **Boost** | Set separate CPU and GPU cooling requests from 25% to 95% in five-point steps, then click **Apply**. Check RPM for actual fan speed. |
| **Max** | Requests maximum cooling for both fans and checks that both are spinning. |
| **Temperatures** | Reads the laptop controller's CPU and GPU temperatures and fan RPM every 2.5 seconds while open. |

**X** hides the panel. **Esc** closes the Boost editor first if it is open. Click the mint icon beside the clock to reopen. Right-click **Quit** to exit. Hiding keeps the current settings. A normal quit attempts to restore Auto for fan changes made in this session. Select **Balanced** separately if you want to reset the power profile.

TalonSense is a small C# Windows Forms app. It installs no service, driver, startup task or updater. The app makes no network requests. On one laptop, a 63-second tray measurement showed **13.6 MiB of private working set**, about **46.3 MiB total working set** and no measurable increase in process CPU time. [See the measurement and its limits.](docs/VALIDATION.md)

## Build and run

This is a **source release**. The build uses the x64 .NET Framework compiler included on the tested Windows 11 system. It downloads no dependencies. Git is only needed for the clone step.

1. Check **System Model** and **BIOS Version** in `msinfo32`. Other combinations are blocked. Keep your existing recovery options available.
2. Review the source. In a **non-elevated** Windows PowerShell window, build and run the tests with simulated hardware.

```powershell
git clone https://github.com/NardoVanVuuren/TalonSense.git
Set-Location .\TalonSense
.\build.ps1 -Test
```

3. Check for both passing test summaries. Use a trusted local folder where others cannot replace files. Only `build\TalonSense.exe` is needed to run the app.
4. Close competing controllers. Open `TalonSense.exe` and review the Windows administrator prompt. Local builds are unsigned. Cancel if you cannot verify the file. Launching reads the current settings and leaves them in place.

Use `TalonSense.exe --tray` to start hidden. There is no automatic sign-in launch. If the app reports another controller, [check for conflicts](docs/SAFETY.md#another-controller-is-running) before proceeding.

## Before changing a setting

- Start with **Balanced** and **Auto**. Manual cooling, Quiet, Performance and Turbo require AC and at least 40% charge.
- A Boost percentage requests extra cooling. Firmware determines how that request translates into RPM. The two fans can respond differently.
- An early hardware trial showed a brief GPU tachometer dip. The revised sequence passed a second trial. [Read the observations](docs/VALIDATION.md) before trying Boost.
- If readings or airflow look wrong, stop heavy workloads and choose **Auto**. [Recovery steps](docs/SAFETY.md#return-to-automatic-control) cover failed changes and removal.

## Inside the project

[Hardware adapter](src/Hardware.cs) · [Command checks and readback](src/Control.cs) · [Panel](src/Panel.cs) · [Tray lifecycle](src/Tray.cs) · [Tests](tests) · [Contributing](CONTRIBUTING.md) · [Security](SECURITY.md)

## License and independence

Copyright © 2026 TalonSense contributors. Distributed under [GNU GPL version 3 only](LICENSE), without warranty to the extent permitted by law. [Credits and notices](NOTICE.md) describe the protocol references, artwork and trademarks. Acer, Predator and PredatorSense are used solely to identify compatible hardware and software.

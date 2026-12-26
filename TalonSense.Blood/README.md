# TalonSense for Windows x64 · BLOOD 0.2.1

See CPU and GPU temperature, fan speed, battery level and the firmware's current power mode in a single tray panel. The two rotors respond to the reported RPM. A temperature scale wraps around each dial.

> [!CAUTION]
> **Experimental source preview for Acer Predator PHN16S-71, BIOS V1.26 only.** This is a real administrator-level WMI controller. Fan and power changes in this build have offline test coverage only. Read the [safety and recovery guide](../docs/SAFETY.md) and [validation notes](VALIDATION.md) before considering use. Changing settings can cause overheating, instability or damage. Use one controller at a time.

<p align="center">
  <img src="docs/panel.png" alt="TalonSense panel with mint CPU and blue GPU dials, firmware Default and Auto selected" width="46%">
  <img src="docs/editor.png" alt="Fan Boost editor with independent CPU and GPU adjustments, Auto, Cancel and Apply Boost" width="46%">
</p>

*Offscreen renders from the native painter using a recorded sample. The editor shows pending requests. Neither image is evidence of a setting change.*

## Using the panel

- **Power mode** offers Quiet, Balanced, Performance and Turbo on AC. On battery it offers Eco and Balanced. **Default** identifies the firmware's read-only profile.
- **Auto** hands both fans back to the firmware. It stays in the same position inside the editor. The tray menu also offers **Automatic cooling**.
- **Boost** opens drafts for two independent requests. Adjust each from 25% to 95% in five-point steps. Only **Apply Boost** sends the draft. **Cancel** and **Esc** leave it unapplied. Watch the RPM readings for the actual response.
- **Max** requests maximum cooling and verifies both tachometers. Selecting a power mode or Max immediately starts a request.
- **Tab** and **Shift+Tab** move among available controls. Press **Enter** or **Space** to activate a button. Use the arrow keys on either track. Windows animation preferences also apply here.
- **X** hides the panel. **Esc** first closes an open editor. Hiding leaves settings in effect. Use the tray icon to reopen, or right-click for recovery and **Quit**.

## Recovery in the BLOOD edition

Choose **Auto** and verify both fan readings and airflow. Choose **Balanced** separately for power. If this session made a manual fan request, a normal quit verifies Auto before closing. When recovery fails the panel stays available to retry Auto. The C# guide's Yes/No exit prompt applies to the original edition only. Stop heavy workloads and follow the [recovery steps](../docs/SAFETY.md#return-to-automatic-control) if the cooling state is uncertain.

Visible sensor reads are scheduled 2.5 seconds after the preceding reply. Hiding stops periodic sensor reads. While this instance owns manual cooling, the worker also checks Windows power status between requests, including while hidden or while a menu is open. If AC or battery eligibility is lost, the worker attempts Auto. A failed recovery suspends these retries and blocks new changes until recovery. This is not continuous thermal monitoring. Blocking WMI calls, a crash or power loss can interrupt recovery.

## Source and verification

[Build and test](BUILD.md) · [Review and validation](VALIDATION.md) · [Original C# edition](../README.md) · [Credits](../NOTICE.md) · [GPL-3.0-only](../LICENSE)

The application, native drawing, Win32 and COM bindings, protocol, tests and resource writer are written in BLOOD. The build reuses the repository's icon and XML manifest. Windows supplies the APIs and the compiler uses native runtime libraries. There is no C# bridge, browser host, alternate telemetry source, driver installer or background service. The sole optional command-line argument is `--tray`.

| Source | Responsibility |
| --- | --- |
| [entry](app/entry.blood), [worker](app/worker.blood), [system](app/system.blood) | Administrator check, single-controller lock, competing processes, power state and worker lifetime |
| [wmi](app/wmi.blood), [adapter](app/adapter.blood), [proto](app/proto.blood) | Exact identity, WMI signatures, typed request allowlist and response validation |
| [control](app/control.blood) | Preflight checks, request ordering, readback and bounded recovery |
| [panel](app/panel.blood), [state](app/state.blood), [access](app/access.blood) | Input, accessibility, freshness and command queue |
| [app](app/app.blood), [shell](app/shell.blood), [gui](app/gui.blood) | Native Windows messages, DPI, tray and keyboard integration |
| [canvas](app/canvas.blood), [air](app/air.blood), [buttons](app/buttons.blood), [visual](app/visual.blood) | Cached backdrop, turbine geometry, temperature arcs and controls |
| [branding](branding/) | Build-time icon and Windows version resources |

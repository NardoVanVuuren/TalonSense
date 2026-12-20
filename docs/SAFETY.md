# Safety and recovery

TalonSense is experimental software for an exact model and BIOS. It uses the existing Windows Management Instrumentation (WMI) interface exposed by the laptop. Firmware behavior can vary across devices and updates. A successful command alone cannot establish adequate cooling.

> [!CAUTION]
> Changing firmware power or cooling settings can cause excessive heat, noise, fan wear, instability, shutdown, data loss or hardware damage. Save your work. Stay with the laptop for any new setting. A background tray icon cannot act as a thermal watchdog.

## Before starting

1. Confirm **Acer Predator PHN16S-71** and **BIOS V1.26** in Windows System Information (`msinfo32`). The **S** in the model matters. Leave the identity checks in place. Do not downgrade firmware to use this project.
2. Keep vents clear and prepare a recovery route. Locate [the model-specific manufacturer downloads](https://www.acer.com/us-en/support/product-support/Predator_PHN16S-71/downloads) and the original supported controller for your region.
3. Use an AC adapter suited to the laptop. Start at light load with **Balanced** and **Auto**. Check both fan readings and airflow. Only change one setting at a time.
4. Build from reviewed source and run only a trusted copy. The program needs administrator access for the firmware interface. It never needs a password, account, API key, extra driver or reduced Windows security settings.

## Another controller is running

The app looks for known competing processes at launch and again before power or manual fan changes. It also takes a system-wide lock to exclude another TalonSense instance. This can miss other tools. Only one program should issue fan or profile commands.

Close any other tuning or fan utility using its normal controls. An OEM background service may remain active after its window closes. If the conflict persists, keep using the original controller until you understand which component is active and how to restore it. TalonSense does not stop services, remove software or edit startup settings. Leave thermal, battery, storage, keyboard and device drivers in place.

## What the checks cover

- The adapter requires a matching manufacturer, model and BIOS and a single active `AcerGamingFunction` device. There is no generic hardware mode.
- The write allowlist permits five power requests, three dual-fan modes and bounded per-fan Boost requests. A reported profile code of `0x02` is displayed as **Firmware default**. It is never written.
- Manual cooling, Quiet, Performance and Turbo require detected AC and at least 40% charge. Eco is offered only on battery. Auto remains available for recovery if telemetry fails after launch.
- Boost and the advanced AC profiles are blocked if either temperature is zero or if the CPU reads at least 97 °C or the GPU at least 88 °C. These are software refusal thresholds. They do not define safe operating limits. Check the manufacturer's guidance for your hardware.
- New requests are read back. Manual fan changes also require two consecutive samples of at least 900 RPM on both fans. Failed manual confirmations trigger an attempt to return to Auto. A profile failure triggers an attempt to restore the previous selectable profile or Balanced.
- The panel displays firmware readings. Other tools may report different CPU package or GPU core temperatures. Zero or unavailable temperature data is shown as a dash. Polling stops when hidden. Windows power notifications can trigger a return to Auto after unplugging during a manual session.

The program does not edit fan curves, thermal limits, voltages, raw embedded-controller memory or BIOS images. Firmware profiles can still change the laptop's power draw and thermal behavior. Readback cannot detect every failure. Crashes, forced termination, suspend, shutdown, lost power or a hung firmware interface may leave settings applied.

## Return to automatic control

1. Stop heavy workloads. Choose **Auto** in the panel or **Automatic cooling** from the tray menu. Watch both RPM readings and temperatures. Choose **Balanced** separately.
2. If a request fails, check the displayed state before trying again. On a failed exit recovery, choose **No** to keep the panel available and retry Auto. Never assume that closing the window reset anything.
3. If the laptop is getting hotter or airflow is absent, stop using it and shut it down safely. Let it cool. Do not stress-test it or repeatedly issue commands. If the problem persists, use the original supported controls or contact the manufacturer.
4. To remove TalonSense, return to Auto and Balanced, right-click **Quit**, then remove your own copy of the executable and any shortcut you created. Restore any OEM changes you made separately before using that controller again.

## Warranty and support

This project has no affiliation with Acer. It cannot guarantee warranty coverage. Your device, region, local law and the cause of a failure matter. See the applicable warranty supplied with your laptop, or [Acer's US warranty information](https://www.acer.com/us-en/support/warranty/limited-warranty). The software is provided under the [GPL-3.0-only license](../LICENSE), including its warranty disclaimer and limitation of liability to the extent permitted by law.

[Back to TalonSense](../README.md) · [What was tested](VALIDATION.md)

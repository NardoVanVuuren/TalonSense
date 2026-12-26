# BLOOD validation and limits

**26 December 2026 · 0.2.1 source review · Windows x64 · PHN16S-71 / BIOS V1.26**

The earlier BLOOD 0.2.0 application read real temperatures, fan speeds, the firmware power mode and Auto state with administrator access on this machine. Its startup checks also matched the input and output types of the seven WMI methods. **The 0.2.1 review was offline.** Neither BLOOD build has evidence of physical fan or profile changes. The [original edition's hardware results](../docs/VALIDATION.md) apply to the C# development build.

## Evidence

| Check | Result |
| --- | --- |
| Original `41986e7` tests | 55 controller checks and 18 window checks passed |
| BLOOD application | 60 native tests passed in each of debug and release |
| BLOOD resource writer | One native version-resource test passed in each configuration |
| Static checks | Both packages passed `blood check` and `blood lint` with zero findings |
| Windows packaging | x64 Windows GUI, version 0.2.1.0, administrator manifest, UI access false, PerMonitorV2 |
| Panel | Offscreen Win32 controls, labels, enabled states, keyboard navigation and GDI+ drawing at 100%, 150% and 200% scaling |

The BLOOD tests use an in-process test adapter. No test creates an Acer session or issues a real device command. Native Win32 tests use an offscreen window and read only the test canvas. See [build instructions](BUILD.md), [controller tests](app/controller_tests.blood), [review regressions](app/review_tests.blood), [worker](app/worker_tests.blood), [panel](app/panel_tests.blood) and [window tests](app/window_tests.blood).

## What the guards do

1. Windows elevation, the original global mutex, process checks, exact Acer manufacturer, model and BIOS, a single active provider and expected WMI signatures are required. Unknown selectors, unexpected types, overflow and malformed replies fail validation. There is no generic device command.
2. Five profile requests are writable. Firmware Default is read-only. Quiet, Performance, Turbo and manual cooling require AC with 40–100% charge. Eco requires battery. Balanced requires a known supply. Advanced profiles and Boost also require nonzero readings below 97 °C CPU and 88 °C GPU. These are refusal thresholds, not operating targets.
3. Requests require two matching readbacks separated by 200 ms. A driver result wait is capped at four seconds. An entire transaction can take longer. A timeout can leave the actual device state uncertain. A later response may supersede an apparent recovery.
4. Boost avoids reinitializing an active Boost mode, requests GPU before CPU and checks both reported levels. Manual cooling requires two consecutive readings of at least 900 RPM on both fans, with four to ten half-second samples and a final readback. Tests cover all 225 pairs of settings exposed by the editor.
5. Failed manual changes attempt Auto. Profile recovery rechecks eligibility, conflicts and temperature before using a previous advanced mode, with Balanced as the fallback when allowed. Recovery failures are shown. A local preflight refusal cannot initiate a speculative profile rollback.
6. The panel checks freshness at dispatch using the worker's original sample time. A deliberate Auto request takes priority over a pending exit. While the worker owns manual fans it checks Windows power roughly every 125 ms when idle, independently of tray menus. This check does not interrupt an in-flight request. After a failed recovery, automatic retry stops.

## Compared with the previous versions

| Area | Original C# | BLOOD 0.2.1 |
| --- | --- | --- |
| Presentation | Compact readouts and temperature bars | Temperature arcs, RPM-driven rotors, motion preferences, separate pending edits and verification feedback |
| Panel size at 100% | 416 × 336 | 512 × 536, scales to the work area |
| Local executable | 84,992 bytes | 543,232 bytes |
| Hardware evidence | Selected AC write and recovery trials documented | Earlier build read telemetry only. New changes tested offline |
| Failure paths | Confirm requests and attempt recovery | Additional rollback checks, stale request expiry, contradictory final readbacks and explicit Auto priority |

A local offscreen drawing comparison used identical recorded values and the same 768 × 804 canvas in both **BLOOD** versions. Eight measured runs per build followed two warm-up pairs, alternating which version ran first. Each run discarded eight initial frames and timed 120 full draws with a synchronous GDI+ flush. Median elapsed time fell from **1,297 ms** in the earlier local 0.2.0 build to **695.5 ms** with the cached backdrop, a **46.4% reduction**. The cache uses about 2.36 MiB for that canvas. Timing excludes window presentation, live telemetry, user interaction and power changes. It establishes no performance gain over C#, improvement in cooling or reduction in battery use.

## Before recommending this edition for hardware use

Independent review of the adapter and a separately authorized, supervised physical verification are still needed. No physical validation is claimed here for writes, unplugging, a delayed provider response, sleep/resume, sustained workloads or recovery. No screen reader session was performed. Window tests check control names and invocation. End-to-end assistive technology compatibility remains unverified. Keep the [recovery guide](../docs/SAFETY.md) available and retain the manufacturer's supported controls.

[Back to the BLOOD edition](README.md)

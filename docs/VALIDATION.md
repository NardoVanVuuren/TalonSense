# What was tested

**20 December 2026 • One PHN16S-71 • BIOS V1.26 • Windows 11 x64**

Physical tests, interface simulations and memory measurements answer different questions. The results below describe one machine and short trials. They are neither thermal targets nor a compatibility promise.

## Physical tests on AC

The controller was exercised on AC with 100% charge. The second hardware trial used the revised fan sequence with the competing controller services stopped. These are selected readings from the development build, before the TalonSense branding and extra error checks.

| Step | CPU RPM | GPU RPM |
| --- | ---: | ---: |
| Balanced and Auto at start | 2,545 | 2,542 |
| Max, sampled while ramping | 4,900 | 4,856 |
| Auto, after slowing | 3,534 | 3,540 |
| Boost, 55% CPU and 65% GPU | 4,529 | 4,657 |
| Balanced and Auto at end | 3,379 | 3,611 |

The observed profile sequence was **Quiet → Balanced → Performance → Turbo → Balanced**. Both fan speed and power profile requests were checked against firmware readback. A sample during ramp-up does not establish the maximum possible RPM. Profile readback does not measure actual wattage, noise or performance.

### Why the order of fan requests matters

In an earlier CPU-first trial, the GPU tachometer briefly reported as little as **90 RPM** after entering Boost, then recovered. The readings alone cannot distinguish a measurement artifact from a real slowdown. The sequence was changed to send the GPU request first and verify both tachometers. Both readings climbed in the next trial. A single successful retest cannot rule out recurrence.

The branded window was checked separately against the live firmware with no intended setting changes. It opened on Balanced and Auto, hid for 12 seconds with zero additional completed sensor refreshes, then reopened on Balanced and Auto. This used a local acceptance harness with the same window and hardware adapter. The distributed code includes no live test sequence.

## Tray footprint

The installed x64 app was launched with `--tray`. Seven samples over 63 seconds recorded the following values using Windows per-process counters.

| Counter | Observed |
| --- | ---: |
| Private working set | 13.55–13.62 MiB |
| Total working set including shared pages | 46.27–46.33 MiB |
| Total process CPU time at start and finish | 218.75 ms at both ends |
| Handles | 318 initially, then 306 |

Private working set measures physical pages exclusive to this process. Total working set also includes shared pages. Do not add the two numbers. CPU time is limited by Windows counter resolution. Opening the panel, updating readings and changing settings all use resources.

## Simulated checks

Run `.\build.ps1 -Test` from a normal Windows desktop session. The initial version passes 55 controller checks and 18 window checks. The tests use a simulated firmware adapter. They do not initialize a physical device, stop services or issue real firmware commands.

- **Controller** covers identity and BIOS rejection, allowed payloads, charge and supply gates, unexpected replies, temperature guards, ignored writes, a stalled fan, partial Boost writes, a late mismatch, unplugging and failed Auto recovery.
- **Window** covers mode and fan buttons, editing without a write, changing each fan independently, battery controls, stale data, a click during refresh, recovery after a failed read, hiding to the tray and restoring Auto on quit.
- **Visuals** use the Windows Forms panel rendered at 100%, 150% and 200% scaling. The [video](TalonSense.mp4) uses captures with simulated readings and an illustrated taskbar.

## Limits

Battery and power-change behavior has simulation coverage only. Sleep and resume, cold boot, dedicated hardware keys, other BIOS versions, other machines, long workloads and every possible fan setting have not been physically validated. Lighting, battery charge limits, macro keys and GPU switching are outside this app's scope.

[Back to TalonSense](../README.md) · [Safety and recovery](SAFETY.md)

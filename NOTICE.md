# Credits and notices

TalonSense is an independent community project. Copyright © 2026 TalonSense contributors. The project is distributed under [GNU GPL version 3 only](LICENSE). Retain applicable notices and provide corresponding source when redistributing a compiled version under the license. The complete license controls.

## Hardware research

The project uses standard Windows APIs and the AcerGamingFunction interface present on the tested machine. Observations from Windows WMI queries, firmware readbacks and physical fan tests informed the implementation. The following community work helped identify protocol fields and behavior.

- [Linux acer-wmi](https://github.com/torvalds/linux/blob/master/drivers/platform/x86/acer-wmi.c) documents the gaming commands, sensor selectors and thermal profile values. The file carries the `GPL-2.0-or-later` identifier.
- [MaxTor2001's PHN16S-71 project](https://github.com/MaxTor2001/predator-control-phn16s) includes a [model-specific Linux patch](https://github.com/MaxTor2001/predator-control-phn16s/blob/main/driver/phn16s-71.patch) and [fan controls](https://github.com/MaxTor2001/predator-control-phn16s/blob/main/fanctl.py). Its repository contains a [GPL version 2 license](https://github.com/MaxTor2001/predator-control-phn16s/blob/main/LICENSE).
- [PreySense](https://github.com/hammadzaigham/PreySense) publishes [hardware notes](https://github.com/hammadzaigham/PreySense/blob/main/docs/hardware/hardware_wmi_and_services.md), a [WMI implementation](https://github.com/hammadzaigham/PreySense/blob/main/PreySense.Core/Hardware/WmiController.cs) and a [PowerShell reference](https://github.com/hammadzaigham/PreySense/blob/main/docs/scripts/AcerControl.ps1). The repository contains a [GPL version 3 license](https://github.com/hammadzaigham/PreySense/blob/main/LICENSE).

These projects retain their own licenses. TalonSense ships its own Windows implementation. It does not bundle their drivers or utilities, or any manufacturer software, firmware, certificates or assets.

## Artwork and tools

The three-blade TalonSense mark was drawn in [C#](src/Brand.cs) from an AI-assisted original concept. The [icon builder](tools/IconBuild.cs) renders the PNG and nine Windows icon sizes. The demonstration uses the project's own Windows Forms controls, synthetic values and a simulated taskbar. AI-assisted development tools were also used for code and documentation.

The app runs on Windows using .NET Framework. The optional demo build calls an independently installed [FFmpeg](https://ffmpeg.org/) with an H.264 encoder. Those tools remain under their respective licenses. No copy of FFmpeg or the .NET runtime is distributed here.

## Independence and risk

Acer, Predator and PredatorSense are trademarks of their respective owners. Microsoft and Windows are trademarks of the Microsoft group of companies. Names identify compatibility and platforms only. TalonSense has no sponsorship, endorsement, certification or official support from those companies. This project grants no rights to third-party trademarks or software.

Use is subject to the [license](LICENSE), including sections 15–17 on warranty and liability, and applicable law. Review [safety and recovery](docs/SAFETY.md) before operating the controller.

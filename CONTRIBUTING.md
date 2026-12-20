# Contributing to TalonSense

A useful first contribution is a test that reproduces a failure using [simulated firmware](tests/Tests.cs). You do not need the supported laptop to develop the interface or run the test suite.

## Build and check

Use a normal Windows PowerShell session on a Windows desktop with the .NET Framework x64 compiler.

```powershell
.\build.ps1 -Test
```

The controller and window suites must both pass. Window captures appear in `build\evidence`. For UI changes, check small and large scaling, keyboard access, unavailable controls, read failures and tray behavior. Use `.\build.ps1 -Demo` to render a walkthrough with a local FFmpeg installation that supports libx264. The build directory is ignored by Git.

## Keep hardware changes narrow

- Keep the exact manufacturer, model and BIOS checks. Reports from a similar model do not establish safe writes.
- Describe any change to a firmware request. Include the intended behavior, readback, failure path and recovery. Cover missing sensors, partial writes, power loss and competing tools in simulation.
- Do not submit raw memory access, undisclosed background activity, vendor binaries, extracted firmware, private logs or scripts that remove manufacturer software.
- You can suggest another model with its public model identifier and BIOS version. Please do not bypass a hardware check to gather evidence.

## Reporting issues

Include Windows version, app version, model, BIOS, AC or battery state, the control used and expected versus observed behavior. Say whether the result was simulated or measured on hardware. Redact names, account paths, serial numbers, device IDs, IP addresses and unrelated windows. Follow [the security policy](SECURITY.md) for sensitive issues.

Submit focused pull requests and explain the tests you ran. By contributing, you agree to make your contribution available under [GPL-3.0-only](LICENSE) and confirm you have the right to contribute it.

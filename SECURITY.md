# Security and hardware safety

TalonSense is an experimental desktop utility with administrator privileges. Current development is on `main`. There are no supported legacy release lines or guaranteed response times.

## If cooling appears unsafe

Stop heavy workloads, choose **Auto**, verify airflow and follow the [recovery guide](docs/SAFETY.md#return-to-automatic-control). Shut down safely if cooling remains uncertain. Do not repeat a potentially unsafe action to reproduce a bug.

## Report a vulnerability

Use **Security → Report a vulnerability** on this repository if GitHub offers that option. If unavailable, open a minimal issue asking the maintainer for a private reporting channel. Keep sensitive details and reproduction material out of public issues.

Include the affected version, operating system, model, BIOS and a concise description of the impact. Remove user names, serial numbers, device identifiers, credentials, paths and unrelated personal information. Please do not attach firmware dumps, binaries or full system logs.

## Trust boundary

Build from source you have reviewed. Run the build and tests without administrator rights. Elevate only the trusted executable. Check where it is stored and who can replace it. Do not disable Windows protections to load this tool.

The application uses the local WMI provider. It has no network client, plugin loader, auto-updater or remote control endpoint. Its process-name checks can miss unknown or renamed tools. These checks reduce accidental conflicts and provide no access control.

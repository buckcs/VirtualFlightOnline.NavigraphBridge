# VirtualFlight.Online for Navigraph — v1.3.8 VB.NET

A VB.NET Windows x64 bridge that reads third-party aircraft from either the
VirtualFlight.Online Whazzup HTTP feed or a locally generated JoinFS Whazzup
file, then publishes the traffic to Navigraph Simlink using the official
Source SDK.

## Features

- Supports the VirtualFlight.Online HTTP feed and the line-oriented JoinFS v26.10.0 Whazzup file.
- Polling interval remains configurable; default is five seconds.
- Reads JoinFS's local file afresh on every poll, so updates are picked up without restarting.
- Parses the confirmed 48-field VirtualFlight.Online records and the 42-field JoinFS records.
- Publishes third-party traffic through `Navigraph.Simlink.SourceSdk` 1.0.3.
- Does not send ownship telemetry.
- Configurable callsign exclusions (blank by default).
- Configurable inclusion of records with missing pilot names and/or callsigns (both default to true).
- Single-instance protection, keyed by executable filename.
- Clears submitted traffic when the feed has remained stale beyond the configured threshold.
- Windows Forms status window, notification-area icon/menu and bounded activity log.
- Self-contained Windows x64 single-file publishing.

## Build requirements

Requirements: Windows 10/11 x64, Visual Studio 2026 version 18.0 or later,
.NET 10 SDK, and the .NET desktop development workload.

1. Open `VirtualFlightOnline.NavigraphBridge.vbproj`.
2. Restore NuGet packages.
3. Select Release / x64.
4. Build the project.

## Publish

Double-click `Publish-x64.bat` to run the PowerShell publishing script and
leave the console open when it finishes. Alternatively, run `Publish-x64.ps1`
directly. The output is placed in `publish\win-x64`.

Distribute `VirtualFlightOnline.NavigraphBridge.exe` and `appsettings.json`
together. The target PC does not need the .NET runtime installed. Navigraph
Simlink must still be installed and running.

## Configuration

Edit `appsettings.json` beside the executable:

- `WhazzupUrl`: either an HTTP(S) endpoint or a `file://` URI.
  - VirtualFlight.Online: `https://transmitter.virtualflight.online/ivao`
  - JoinFS v26.10.0: `file:///C:/Users/chris/AppData/Local/JoinFS-FS2024/whazzup.txt`
- `PollIntervalSeconds`: polling interval, default 5 (runtime range 1–60).
- `IncludeMissingPilotNames`: include records with no pilot name; default `true`.
- `IncludeMissingCallsigns`: include records with no callsign; default `true`.
- `SourceId` / `SourceName`: Simlink source identity.
- `StaleAfterSeconds`: clear traffic after this many seconds without a successful read.
- `StartAutomatically`: start polling when the app opens.
- `ExcludedCallsigns`: comma- or semicolon-separated callsigns not to transmit. Default: blank.

The main window also provides runtime controls for `ExcludedCallsigns`,
`IncludeMissingPilotNames` and `IncludeMissingCallsigns`. They are initially
populated from `appsettings.json`; changes made in the window take effect on
the next poll and remain in effect until the application exits. Runtime changes
are deliberately not written back to `appsettings.json`, so the file remains
the source of defaults on the next launch.
- `MinimiseToTray`: minimise to notification area instead of taskbar.
- `ShowActivityLog`: show the activity log at startup (default false).
- `MaxLogLines`: maximum retained log lines (default 500; allowed 50–2,000).

When JoinFS support is wanted, change `WhazzupUrl` to the file URI shown above.
The path is configurable; adjust the Windows user folder if necessary. The file
is opened again on every poll, using the same `PollIntervalSeconds` setting.

When a JoinFS record has no callsign and `IncludeMissingCallsigns` is true, the
bridge assigns a placeholder such as `NO-CALLSIGN-003`. This is necessary
because Navigraph's traffic interface requires a non-empty callsign/key. The
placeholder is based on the record's position in the current client list. If
the option is false, those records are rejected instead.

A pilot name is read from JoinFS field 2, falling back to field 1 if field 2 is
empty. If both are empty, `IncludeMissingPilotNames` determines whether the
record is retained.

## Feed field mapping

For JoinFS client records (42 colon-separated fields, zero-based):

- 0: callsign
- 1 and 2: pilot name (field 2 preferred, field 1 fallback)
- 3: client type (`PILOT`)
- 5 / 6: latitude / longitude
- 7: altitude in feet
- 8: groundspeed in knots
- 9: aircraft description
- 17: transponder code
- 38: heading in degrees

For VirtualFlight.Online, the existing 48-field mapping remains in use, with
heading at field 45.

## Validation status

The earlier C# v0.6 core was compiled and tested by the user. The VB.NET
conversion and subsequent changes should be built in Visual Studio 2026 before
being relied on for a live group flight. This v1.3.8 update has not been
compiled in the authoring environment, which does not have the .NET SDK or
Windows Forms build tools. The parser and configuration changes have been
checked against the supplied JoinFS sample file.

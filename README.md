# VirtualFlight.Online for Navigraph — v1.4.1 VB.NET

## Summary

A VB.NET Windows x64 bridge that reads third-party aircraft from either the
VirtualFlight.Online Whazzup HTTP feed or a locally generated JoinFS Whazzup
file, then publishes the traffic to Navigraph Simlink using the official
Source SDK.

## Background

- [VirtualFlight.Online](https://www.virtualflight.online) is a community of flight simulation enthusiasts who meet up online to fly together in a relaxed, supportive, friendly environment. Group flights are typically hosted using Microsoft Flight Simulator (MSFS) 2024 where players can see each other’s aircraft in the Sim. [Little Navmap](https://albar965.github.io) is used for flight planning and navigation, but a limitation in MSFS where multiplayer aircraft information isn’t transmitted over the Simconnect API means that other multiplayer aircraft are not visible in Little Navmap’s moving map display.
- To resolve this issue, [Jonathan Beckett](https://jonathanbeckett.com) wrote a program called [Transmitter](https://www.virtualflight.online/operations/transmitter) that sends your plane’s data to an online database. A web service presents this back as an old-style IVAO ‘whazzup’ text file which Little Navmap can use to display multiplayer aircraft on the moving map.
- The same situation arises when using [Navigraph Charts](https://navigraph.com/products/charts). VirtualFlightOnline.NavigraphBridge consumes the same whazzup text file produced above, but sends data over [Navigraph Simlink v2](https://navigraph.com/support/simlink) so the multiplayer planes are visible in the Navigraph Charts app.

## Note

- Some investigation has previously been undertaken into using [JoinFS](https://www.joinfs.net/en/) as a possible alternative to Transmitter or to supplement its functionality. JoinFS can also produce an old-style ‘whazzup’ text file but in a slightly different VATSIM as opposed to IVAO format.
- VirtualFlightOnline.NavigraphBridge can also consume a JoinFS file in this format, but it might now be surplus to requirement. JoinFS seems to transmit an aircraft’s data as if it were an AI plane rather than a Multiplayer plane, and it now looks as though this data automatically appears in Little Navmap and Navigraph Charts without further processing.

## Features

- Supports the VirtualFlight.Online HTTP feed and the line-oriented JoinFS v26.10.0 Whazzup file.
- Polling interval remains configurable; default is five seconds.
- Reads JoinFS's local file afresh on every poll, so updates are picked up without restarting.
- Parses the legacy IVAO-style VirtualFlight.Online feed and the legacy VATSIM-style JoinFS feed. The parsers use the required field positions and tolerate additional trailing fields.
- Publishes third-party traffic through `Navigraph.Simlink.SourceSdk` 1.0.3.
- Does not send ownship telemetry.
- Configurable callsign exclusions (blank by default).
- Configurable inclusion of records with missing pilot names and/or callsigns (both default to true).
- Single-instance protection, keyed by executable filename; launching a second copy now offers to bring the existing window forward after the information message is dismissed.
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
- `WhazzupFormat`: `Auto` (default), `IVAO` or `VATSIM`. `Auto` selects IVAO for HTTP(S) and VATSIM for a local file; set an explicit value only when the source does not follow that convention.
  - VirtualFlight.Online: `https://transmitter.virtualflight.online/ivao`
  - JoinFS v26.10.0: `file:///C:/Users/xxxxxxxx/AppData/Local/JoinFS-FS2024/whazzup.txt`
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

For the supplied JoinFS v26.10.0 client records (typically 42 colon-separated fields, zero-based):

- 0: callsign
- 1 and 2: pilot name (field 2 preferred, field 1 fallback)
- 3: client type (`PILOT`)
- 5 / 6: latitude / longitude
- 7: altitude in feet
- 8: groundspeed in knots
- 9: aircraft description
- 17: transponder code
- 38: heading in degrees

For the supplied VirtualFlight.Online legacy IVAO records (typically 48 fields), the same fields are used except heading is at field 45. The parser requires fields through the heading position and accepts extra trailing fields; it does not assume that every producer emits an identical total field count.

## Parser design notes

- The HTTP and local-file transports select their expected legacy format automatically: HTTP(S) defaults to IVAO; `file://` defaults to VATSIM.
- `WhazzupFormat` can override that selection with `IVAO` or `VATSIM`.
- Both format readers extract records separately, then use one shared validation and `Pilot` conversion routine.
- The VATSIM-style reader consumes line-oriented records between `!CLIENTS` and the next section marker. The IVAO-style reader identifies records using the `PILOT` marker because the supplied VFO feed is not consistently line-oriented.
- Minimum record lengths are based on the last field used by the Bridge (heading), rather than rejecting records solely because optional trailing fields are absent. Additional trailing fields are accepted.
- The JoinFS and VFO field layouts documented above are the observed producer-specific layouts, not a claim that every VATSIM/IVAO implementation uses exactly the same layout.

## Version 1.4.0 changes

- Improved second-instance handling. If the application is already running, the
  second launch displays an information message. When the user clicks OK, the
  existing instance is signalled and its window is restored and brought forward,
  whether it was minimised to the taskbar or hidden in the notification area.
- Updated the HTTP User-Agent version to 1.4.0.
- GitHub Actions can build ordinary commits and create a GitHub Release when a
  `v*` version tag is pushed. The release includes the self-contained Windows
  x64 application ZIP; GitHub also provides source-code ZIP and tar.gz archives.

## Build and release

The project targets .NET 10 and Windows x64. The repository's GitHub Actions
workflow performs restore, build and self-contained publish. To create a release,
commit and push the finished version to `main`, then create and push a tag such
as `v1.4.0` pointing at that commit. The workflow builds that tagged commit,
attaches the application ZIP to a GitHub Release and generates release notes.

The local `Publish-x64.ps1` and `Publish-x64.bat` scripts remain available for
optional manual builds; they are not required for normal GitHub releases.

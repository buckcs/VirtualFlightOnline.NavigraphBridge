# Changelog

All notable changes to VirtualFlight.Online Navigraph Bridge are documented here.

Version entries are listed in reverse chronological order. Dates are the release dates where known; earlier December 2026 dates are recorded at month level because the exact release dates were not retained.

## [1.4.1] - 2027-01-01

- Added Windows executable version metadata so File Explorer displays the application and product version.
- Set the assembly version and file version to `1.4.1.0`, and the product/informational version to `1.4.1`.
- Updated GitHub Actions to derive version metadata from release tags, keeping the executable properties aligned with the GitHub Release version.

## [1.4.0] - 2027-01-01

- Improved single-instance handling: launching a second copy now offers to activate the existing application instead of simply exiting.
- Activating the existing instance restores its window from the taskbar or brings it back from the system tray, according to its current state and configuration.
- Added an automated GitHub Actions release workflow, triggered by pushing a version tag.
- GitHub Releases include the published self-contained Windows x64 application ZIP; GitHub also provides source-code archives.

## [1.3.9] - 2026-12

- Added explicit Whazzup format selection: `Auto`, `IVAO` or `VATSIM`.
- Added automatic format selection based on the input source when `Auto` is selected.
- Refactored Whazzup parsing to share field extraction and validation logic.
- Improved handling and diagnostics for differing Whazzup record lengths and formats.
- Added feed-format information to parser diagnostics.
- Updated documentation for the supported feed formats and field mappings.

## [1.3.8] - 2026-12

- Established the working baseline for the VB.NET application on .NET 10.
- Included runtime configuration for excluded callsigns and handling records with missing pilot names or callsigns.
- Retained single-instance protection and the existing minimise-to-tray and activity-log options.

## [1.3.7] - Date not recorded

- Added support for reading JoinFS Whazzup files alongside the existing VirtualFlight.Online feed.
- Included the associated publishing helper script.

## Maintenance notes

- Keep this file at the repository root.
- Add a new version section at the top for each release, recording the release date and a concise bulleted summary.
- Update the version in the project and release tag consistently.

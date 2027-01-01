Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports Navigraph.Simlink.SourceSdk
Imports VirtualFlightOnline.NavigraphBridge.Models

Namespace VirtualFlightOnline.NavigraphBridge.Services
    ''' <summary>Publishes third-party traffic only; never sends ownship telemetry.</summary>
    ' Adapts VirtualFlight.Online pilot records to Navigraph's third-party traffic API.
    ' This source publishes traffic only; the user's own aircraft remains Simlink's responsibility.
    Public NotInheritable Class SimlinkTrafficSource
        Implements IDisposable

        Private ReadOnly _source As Source

        ' Register this source with Simlink and subscribe only to the traffic telemetry event.
        Public Sub New(config As AppConfig)
            Dim options As New SourceOptions(Id:=config.SourceId, DisplayName:=config.SourceName)
            _source = New Source(options, New Navigraph.Simlink.SourceSdk.[Event]() {Navigraph.Simlink.SourceSdk.[Event].TelemetryTraffic})
            _source.Start()
        End Sub

        ' Send a full snapshot rather than individual deltas. An empty list therefore clears
        ' previously displayed third-party aircraft when the feed becomes stale or empty.
        Public Sub Publish(pilots As IReadOnlyList(Of Pilot))
            Dim snapshot As List(Of TrafficPosition) = pilots.Select(Function(pilot) ToTrafficPosition(pilot)).ToList()
            _source.EmitTelemetryTraffic(snapshot.ToArray())
        End Sub

        ' Convert the fields available in Whazzup into the corresponding Navigraph SDK types.
        ' The feed does not provide attitude, vertical speed or separate magnetic/true headings.
        Private Shared Function ToTrafficPosition(pilot As Pilot) As TrafficPosition
            Dim squawk As String = Nothing
            If pilot.Squawk.Length = 4 AndAlso pilot.Squawk.All(Function(character) Char.IsDigit(character)) Then
                squawk = pilot.Squawk
            End If

            ' The feed has one heading value, so populate both SDK heading fields.
            Dim altitude As New TrafficAltitude(pilot.AltitudeFeet, 0.0R, 0.0R, 0.0R)
            Dim attitude As New TrafficAttitude(0.0R, 0.0R)
            Dim category As New AircraftCategory(Nothing, AircraftCategoryType.Other)
            Dim heading As New TrafficHeading(pilot.HeadingDegrees, pilot.HeadingDegrees)
            Dim position As New Coordinates(pilot.Latitude, pilot.Longitude)
            Dim speed As New TrafficSpeed(pilot.GroundSpeedKnots, 0.0R, 0.0R)

            ' Constructor order follows the SDK signature:
            ' Altitude, Attitude, Callsign, Category, Heading, Position, Speed, Transponder, Type, VerticalSpeed.
            Dim aircraft As New TrafficAircraft.Category(altitude, attitude, pilot.Callsign,
                category, heading, position, speed, squawk, Nothing, Nothing)

            ' Simlink requires a stable key for each traffic item. Normalise punctuation so the
            ' same callsign continues to identify the same aircraft between feed updates.
            Dim keyChars As Char() = pilot.Callsign.Trim().ToUpperInvariant().
                Select(Function(character) If(Char.IsLetterOrDigit(character), character, "-"c)).ToArray()
            Dim key As String = New String(keyChars)
            Return New TrafficPosition(Key:=key, Aircraft:=aircraft)
        End Function

        ' Stop and release the registered Simlink source when the bridge shuts down.
        Public Sub Dispose() Implements IDisposable.Dispose
            _source.Dispose()
        End Sub
    End Class
End Namespace

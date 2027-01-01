Imports System.Collections.Generic
Namespace VirtualFlightOnline.NavigraphBridge.Models
    ' A validated pilot/aircraft record extracted from one Whazzup client entry.
    ' Values are kept in feed units until they are mapped to the Navigraph SDK.
    Public NotInheritable Class Pilot
        Public Sub New(callsign As String, pilotName As String, latitude As Double, longitude As Double,
                       altitudeFeet As Double, groundSpeedKnots As Double, aircraftDescription As String,
                       squawk As String, headingDegrees As Double, fields As IReadOnlyList(Of String), rawRecord As String)
            Me.Callsign = callsign
            Me.PilotName = pilotName
            Me.Latitude = latitude
            Me.Longitude = longitude
            Me.AltitudeFeet = altitudeFeet
            Me.GroundSpeedKnots = groundSpeedKnots
            Me.AircraftDescription = aircraftDescription
            Me.Squawk = squawk
            Me.HeadingDegrees = headingDegrees
            Me.Fields = fields
            Me.RawRecord = rawRecord
        End Sub

        Public ReadOnly Property Callsign As String
        Public ReadOnly Property PilotName As String
        Public ReadOnly Property Latitude As Double
        Public ReadOnly Property Longitude As Double
        Public ReadOnly Property AltitudeFeet As Double
        Public ReadOnly Property GroundSpeedKnots As Double
        Public ReadOnly Property AircraftDescription As String
        Public ReadOnly Property Squawk As String
        Public ReadOnly Property HeadingDegrees As Double
        Public ReadOnly Property Fields As IReadOnlyList(Of String)
        Public ReadOnly Property RawRecord As String
    End Class
End Namespace

Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Globalization
Imports System.IO
Imports System.Text.RegularExpressions
Imports VirtualFlightOnline.NavigraphBridge.Models

Namespace VirtualFlightOnline.NavigraphBridge.Services
    ''' <summary>Parses the VirtualFlight.Online HTTP feed and the line-oriented JoinFS Whazzup file.</summary>
    Public NotInheritable Class WhazzupParser
        Public Const ExpectedFieldCount As Integer = 48

        Private Const CallsignIndex As Integer = 0
        Private Const AlternatePilotNameIndex As Integer = 1
        Private Const PilotNameIndex As Integer = 2
        Private Const ClientTypeIndex As Integer = 3
        Private Const LatitudeIndex As Integer = 5
        Private Const LongitudeIndex As Integer = 6
        Private Const AltitudeIndex As Integer = 7
        Private Const GroundSpeedIndex As Integer = 8
        Private Const AircraftDescriptionIndex As Integer = 9
        Private Const SquawkIndex As Integer = 17
        Private Const JoinFsHeadingIndex As Integer = 38
        Private Const VirtualFlightHeadingIndex As Integer = 45

        ' The VFO feed is not reliably line-oriented, so its record boundaries are detected
        ' by the three identity fields followed by the PILOT marker. Empty fields are allowed.
        Private Shared ReadOnly RecordBoundary As New Regex(
            ":\s*(?=[^:\r\n]*:[^:\r\n]*:[^:\r\n]*:PILOT::)",
            RegexOptions.IgnoreCase Or RegexOptions.Compiled)

        Public Shared Function Parse(response As String) As IReadOnlyList(Of Pilot)
            Return ParseDetailed(response, True, True).Pilots
        End Function

        Public Shared Function ParseDetailed(response As String,
                                             Optional includeMissingPilotNames As Boolean = True,
                                             Optional includeMissingCallsigns As Boolean = True) As WhazzupParseResult
            If response Is Nothing Then Throw New ArgumentNullException(NameOf(response))
            If IsJoinFsFeed(response) Then
                Return ParseJoinFs(response, includeMissingPilotNames, includeMissingCallsigns)
            End If
            Return ParseVirtualFlightOnline(response, includeMissingPilotNames, includeMissingCallsigns)
        End Function

        ' JoinFS writes one client record per line between !CLIENTS and !SERVERS.
        Private Shared Function IsJoinFsFeed(response As String) As Boolean
            Dim inClients As Boolean = False
            For Each line As String In NormaliseNewlines(response).Split(vbLf)
                Dim trimmed As String = line.Trim()
                If trimmed.Equals("!CLIENTS", StringComparison.OrdinalIgnoreCase) Then
                    inClients = True
                    Continue For
                End If
                If inClients AndAlso trimmed.StartsWith("!", StringComparison.Ordinal) Then Exit For
                If Not inClients OrElse trimmed.Length = 0 Then Continue For
                Dim fields As String() = trimmed.Split(":"c)
                If fields.Length > 14 AndAlso
                   GetField(fields, ClientTypeIndex).Equals("PILOT", StringComparison.OrdinalIgnoreCase) AndAlso
                   GetField(fields, 14).Equals("JoinFS", StringComparison.OrdinalIgnoreCase) Then Return True
            Next
            Return False
        End Function

        Private Shared Function ParseJoinFs(response As String,
                                            includeMissingPilotNames As Boolean,
                                            includeMissingCallsigns As Boolean) As WhazzupParseResult
            Dim rows As New List(Of String)()
            Dim inClients As Boolean = False
            For Each line As String In NormaliseNewlines(response).Split(vbLf)
                Dim trimmed As String = line.Trim()
                If trimmed.Equals("!CLIENTS", StringComparison.OrdinalIgnoreCase) Then
                    inClients = True
                    Continue For
                End If
                If inClients AndAlso trimmed.StartsWith("!", StringComparison.Ordinal) Then Exit For
                If inClients AndAlso trimmed.Length > 0 Then rows.Add(trimmed)
            Next

            Dim pilots As New List(Of Pilot)()
            Dim reasons As New List(Of String)()
            Dim fieldCounts As New List(Of Integer)()

            For index As Integer = 0 To rows.Count - 1
                Dim fields As String() = rows(index).Split(":"c)
                fieldCounts.Add(fields.Length)
                If fields.Length <= JoinFsHeadingIndex Then
                    AddRejection(reasons, index, fields, "too few JoinFS fields")
                    Continue For
                End If
                If Not GetField(fields, ClientTypeIndex).Equals("PILOT", StringComparison.OrdinalIgnoreCase) Then
                    AddRejection(reasons, index, fields, "client type is not PILOT")
                    Continue For
                End If

                Dim latitude As Double
                Dim longitude As Double
                Dim altitude As Double
                Dim groundSpeed As Double
                If Not TryNumber(GetField(fields, LatitudeIndex), latitude) OrElse
                   Not TryNumber(GetField(fields, LongitudeIndex), longitude) Then
                    AddRejection(reasons, index, fields, "invalid latitude/longitude")
                    Continue For
                End If
                If Not TryNumber(GetField(fields, AltitudeIndex), altitude) Then
                    AddRejection(reasons, index, fields, "invalid altitude")
                    Continue For
                End If
                If Not TryNumber(GetField(fields, GroundSpeedIndex), groundSpeed) OrElse groundSpeed < 0 Then
                    AddRejection(reasons, index, fields, "invalid/negative groundspeed")
                    Continue For
                End If
                If latitude < -90 OrElse latitude > 90 OrElse longitude < -180 OrElse longitude > 180 Then
                    AddRejection(reasons, index, fields, "coordinates outside valid range")
                    Continue For
                End If

                Dim callsign As String = GetField(fields, CallsignIndex)
                If String.IsNullOrWhiteSpace(callsign) Then
                    If Not includeMissingCallsigns Then
                        AddRejection(reasons, index, fields, "empty callsign (excluded by configuration)")
                        Continue For
                    End If
                    ' Simlink requires a non-empty identifier; use the client line number as a placeholder.
                    callsign = "NO-CALLSIGN-" & (index + 1).ToString("000", CultureInfo.InvariantCulture)
                End If

                Dim pilotName As String = GetField(fields, PilotNameIndex)
                If String.IsNullOrWhiteSpace(pilotName) Then pilotName = GetField(fields, AlternatePilotNameIndex)
                If String.IsNullOrWhiteSpace(pilotName) AndAlso Not includeMissingPilotNames Then
                    AddRejection(reasons, index, fields, "empty pilot name (excluded by configuration)")
                    Continue For
                End If

                Dim heading As Double = 0
                Dim parsedHeading As Double
                If TryNumber(GetField(fields, JoinFsHeadingIndex), parsedHeading) Then
                    heading = ((parsedHeading Mod 360) + 360) Mod 360
                End If
                pilots.Add(New Pilot(callsign, pilotName, latitude, longitude, altitude, groundSpeed,
                    GetField(fields, AircraftDescriptionIndex), GetField(fields, SquawkIndex),
                    heading, fields, rows(index)))
            Next

            Return BuildResult(pilots, rows.Count, reasons, fieldCounts)
        End Function

        Private Shared Function ParseVirtualFlightOnline(response As String,
                                                         includeMissingPilotNames As Boolean,
                                                         includeMissingCallsigns As Boolean) As WhazzupParseResult
            Dim marker As Integer = response.IndexOf("!CLIENTS", StringComparison.OrdinalIgnoreCase)
            If marker < 0 Then
                Throw New InvalidDataException("Missing !CLIENTS section. Response begins: " &
                    response.Substring(0, Math.Min(response.Length, 160)).Replace(vbCr, " ").Replace(vbLf, " "))
            End If
            Dim body As String = response.Substring(marker + "!CLIENTS".Length).Trim()
            If body.Length = 0 Then
                Return New WhazzupParseResult(Array.Empty(Of Pilot)(), 0, 0, 0,
                    Array.Empty(Of String)(), Array.Empty(Of Integer)(), Array.Empty(Of String)())
            End If

            ' Remove exactly one boundary colon. Any additional leading colons represent empty fields.
            Dim rows As String() = RecordBoundary.Split(body).
                Select(Function(value)
                           Dim item As String = value.Trim()
                           Return item.TrimEnd(":"c)
                       End Function).
                Where(Function(value) value.Length > 0).ToArray()

            Dim pilots As New List(Of Pilot)()
            Dim reasons As New List(Of String)()
            Dim fieldCounts As New List(Of Integer)()

            For index As Integer = 0 To rows.Length - 1
                Dim fields As String() = rows(index).Split(":"c)
                fieldCounts.Add(fields.Length)
                If fields.Length < ExpectedFieldCount Then
                    AddRejection(reasons, index, fields, "too few fields")
                    Continue For
                End If
                If Not GetField(fields, ClientTypeIndex).Equals("PILOT", StringComparison.OrdinalIgnoreCase) Then
                    AddRejection(reasons, index, fields, "client type is not PILOT")
                    Continue For
                End If

                Dim latitude As Double
                Dim longitude As Double
                Dim altitude As Double
                Dim groundSpeed As Double
                If Not TryNumber(GetField(fields, LatitudeIndex), latitude) OrElse
                   Not TryNumber(GetField(fields, LongitudeIndex), longitude) Then
                    AddRejection(reasons, index, fields, "invalid latitude/longitude")
                    Continue For
                End If
                If Not TryNumber(GetField(fields, AltitudeIndex), altitude) Then
                    AddRejection(reasons, index, fields, "invalid altitude")
                    Continue For
                End If
                If Not TryNumber(GetField(fields, GroundSpeedIndex), groundSpeed) OrElse groundSpeed < 0 Then
                    AddRejection(reasons, index, fields, "invalid/negative groundspeed")
                    Continue For
                End If
                If latitude < -90 OrElse latitude > 90 OrElse longitude < -180 OrElse longitude > 180 Then
                    AddRejection(reasons, index, fields, "coordinates outside valid range")
                    Continue For
                End If

                Dim callsign As String = GetField(fields, CallsignIndex)
                If String.IsNullOrWhiteSpace(callsign) Then
                    If Not includeMissingCallsigns Then
                        AddRejection(reasons, index, fields, "empty callsign (excluded by configuration)")
                        Continue For
                    End If
                    callsign = "NO-CALLSIGN-" & (index + 1).ToString("000", CultureInfo.InvariantCulture)
                End If

                Dim pilotName As String = GetField(fields, PilotNameIndex)
                If String.IsNullOrWhiteSpace(pilotName) Then pilotName = GetField(fields, AlternatePilotNameIndex)
                If String.IsNullOrWhiteSpace(pilotName) AndAlso Not includeMissingPilotNames Then
                    AddRejection(reasons, index, fields, "empty pilot name (excluded by configuration)")
                    Continue For
                End If

                Dim heading As Double = 0
                Dim parsedHeading As Double
                If TryNumber(GetField(fields, VirtualFlightHeadingIndex), parsedHeading) Then
                    heading = ((parsedHeading Mod 360) + 360) Mod 360
                End If
                pilots.Add(New Pilot(callsign, pilotName, latitude, longitude, altitude, groundSpeed,
                    GetField(fields, AircraftDescriptionIndex), GetField(fields, SquawkIndex),
                    heading, fields, rows(index)))
            Next

            Return BuildResult(pilots, rows.Length, reasons, fieldCounts)
        End Function

        Private Shared Function BuildResult(pilots As List(Of Pilot), candidateCount As Integer,
                                            reasons As List(Of String), fieldCounts As List(Of Integer)) As WhazzupParseResult
            ' Keep the last occurrence of duplicate callsigns in each feed snapshot.
            Dim uniquePilots As Pilot() = pilots.GroupBy(Function(pilot) pilot.Callsign, StringComparer.OrdinalIgnoreCase).
                Select(Function(group) group.Last()).ToArray()
            Return New WhazzupParseResult(uniquePilots, candidateCount, pilots.Count,
                candidateCount - pilots.Count, reasons, fieldCounts,
                uniquePilots.Select(Function(pilot) pilot.Callsign).ToArray())
        End Function

        Private Shared Sub AddRejection(reasons As List(Of String), index As Integer, fields As String(), reason As String)
            If reasons.Count < 30 Then
                reasons.Add($"record {index + 1} [{GetField(fields, CallsignIndex)}]: {reason} (fields={fields.Length})")
            End If
        End Sub

        Private Shared Function GetField(fields As String(), index As Integer) As String
            If index < fields.Length Then Return fields(index).Trim()
            Return String.Empty
        End Function

        Private Shared Function TryNumber(value As String, ByRef result As Double) As Boolean
            Return Double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, result) AndAlso
                   Not Double.IsNaN(result) AndAlso Not Double.IsInfinity(result)
        End Function

        Private Shared Function NormaliseNewlines(value As String) As String
            Return value.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf)
        End Function
    End Class
End Namespace

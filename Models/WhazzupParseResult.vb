Imports System.Collections.Generic
Namespace VirtualFlightOnline.NavigraphBridge.Models
    ' Parser output plus diagnostics: candidate/accepted/rejected record counts,
    ' rejection explanations, observed field counts and the accepted callsign list.
    Public NotInheritable Class WhazzupParseResult
        Public Sub New(pilots As IReadOnlyList(Of Pilot), candidateRecords As Integer, acceptedRecords As Integer,
                       rejectedRecords As Integer, rejectionReasons As IReadOnlyList(Of String),
                       fieldCounts As IReadOnlyList(Of Integer), callsigns As IReadOnlyList(Of String))
            Me.Pilots = pilots
            Me.CandidateRecords = candidateRecords
            Me.AcceptedRecords = acceptedRecords
            Me.RejectedRecords = rejectedRecords
            Me.RejectionReasons = rejectionReasons
            Me.FieldCounts = fieldCounts
            Me.Callsigns = callsigns
        End Sub

        Public ReadOnly Property Pilots As IReadOnlyList(Of Pilot)
        Public ReadOnly Property CandidateRecords As Integer
        Public ReadOnly Property AcceptedRecords As Integer
        Public ReadOnly Property RejectedRecords As Integer
        Public ReadOnly Property RejectionReasons As IReadOnlyList(Of String)
        Public ReadOnly Property FieldCounts As IReadOnlyList(Of Integer)
        Public ReadOnly Property Callsigns As IReadOnlyList(Of String)
    End Class
End Namespace

Namespace VirtualFlightOnline.NavigraphBridge.Models
    ' Result of one feed read (HTTP or local file), including parsed data and diagnostics.
    Public NotInheritable Class WhazzupFetchResult
        Public Sub New(parse As WhazzupParseResult, httpStatusCode As Integer, contentType As String,
                       responseCharacters As Integer, responseStart As String, feedFormat As String)
            Me.Parse = parse
            Me.HttpStatusCode = httpStatusCode
            Me.ContentType = contentType
            Me.ResponseCharacters = responseCharacters
            Me.ResponseStart = responseStart
            Me.FeedFormat = feedFormat
        End Sub

        Public ReadOnly Property Parse As WhazzupParseResult
        Public ReadOnly Property HttpStatusCode As Integer
        Public ReadOnly Property ContentType As String
        Public ReadOnly Property ResponseCharacters As Integer
        Public ReadOnly Property ResponseStart As String
        Public ReadOnly Property FeedFormat As String
    End Class
End Namespace

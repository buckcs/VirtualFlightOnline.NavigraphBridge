Imports System
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Net.Http.Headers
Imports System.Threading
Imports System.Threading.Tasks
Imports VirtualFlightOnline.NavigraphBridge.Models

Namespace VirtualFlightOnline.NavigraphBridge.Services
    ' Reads either an HTTP Whazzup endpoint or a local Whazzup file selected by a file:// URI.
    Public NotInheritable Class WhazzupClient
        Implements IDisposable

        Private ReadOnly _http As HttpClient
        Private ReadOnly _config As AppConfig

        Public Sub New(config As AppConfig)
            _config = config
            Dim handler As New HttpClientHandler With {
                .AutomaticDecompression = DecompressionMethods.GZip Or DecompressionMethods.Deflate
            }
            _http = New HttpClient(handler) With {.Timeout = TimeSpan.FromSeconds(20)}
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("VirtualFlightOnline-NavigraphBridge/1.4.0")
            _http.DefaultRequestHeaders.CacheControl = New CacheControlHeaderValue With {
                .NoCache = True,
                .NoStore = True
            }
        End Sub

        Public Async Function GetPilotsAsync(cancellationToken As CancellationToken) As Task(Of WhazzupFetchResult)
            Dim feedUri As Uri = Nothing
            If Not Uri.TryCreate(_config.WhazzupUrl, UriKind.Absolute, feedUri) Then
                Throw New InvalidOperationException("WhazzupUrl must be an absolute HTTP(S) URL or file:// URI.")
            End If

            Dim content As String
            Dim statusCode As Integer = 0
            Dim contentType As String = "text/plain"

            If feedUri.Scheme.Equals(Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase) Then
                ' Read the current JoinFS snapshot from disk. The file is reopened on every poll
                ' so updates made by JoinFS are picked up without restarting the bridge.
                content = Await File.ReadAllTextAsync(feedUri.LocalPath, cancellationToken)
            ElseIf feedUri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) OrElse
                   feedUri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) Then
                Using request As New HttpRequestMessage(HttpMethod.Get, feedUri)
                    request.Headers.CacheControl = New CacheControlHeaderValue With {
                        .NoCache = True,
                        .NoStore = True
                    }
                    Using response As HttpResponseMessage = Await _http.SendAsync(
                        request, HttpCompletionOption.ResponseContentRead, cancellationToken)
                        response.EnsureSuccessStatusCode()
                        content = Await response.Content.ReadAsStringAsync(cancellationToken)
                        statusCode = CInt(response.StatusCode)
                        If response.Content.Headers.ContentType IsNot Nothing Then
                            contentType = response.Content.Headers.ContentType.ToString()
                        End If
                    End Using
                End Using
            Else
                Throw New InvalidOperationException("WhazzupUrl must use http://, https:// or file://.")
            End If

            ' Auto selects the known producer format from the input transport: HTTP is VFO/IVAO,
            ' while a local JoinFS Whazzup file uses the VATSIM-style client record layout.
            Dim selectedFormat As String = If(String.IsNullOrWhiteSpace(_config.WhazzupFormat), "Auto", _config.WhazzupFormat.Trim())
            If selectedFormat.Equals("Auto", StringComparison.OrdinalIgnoreCase) Then
                selectedFormat = If(feedUri.Scheme.Equals(Uri.UriSchemeFile, StringComparison.OrdinalIgnoreCase), "VATSIM", "IVAO")
            End If

            Dim parsed As WhazzupParseResult = WhazzupParser.ParseDetailed(
                content, _config.IncludeMissingPilotNames, _config.IncludeMissingCallsigns, selectedFormat)
            Dim responseStart As String = content.Substring(0, Math.Min(content.Length, 180)).
                Replace(vbCr, " ").Replace(vbLf, " ")

            Return New WhazzupFetchResult(parsed, statusCode, contentType, content.Length, responseStart, selectedFormat)
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            _http.Dispose()
        End Sub
    End Class
End Namespace

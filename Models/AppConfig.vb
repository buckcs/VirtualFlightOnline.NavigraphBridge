Namespace VirtualFlightOnline.NavigraphBridge.Models
    ' Settings loaded from appsettings.json. Defaults are also used to create the file on first run.
    Public NotInheritable Class AppConfig
        Public Property WhazzupUrl As String = "https://transmitter.virtualflight.online/ivao"
        Public Property WhazzupFormat As String = "Auto"
        ' Use a file URI (file:///C:/...) to read a locally generated Whazzup file instead of HTTP.
        Public Property IncludeMissingPilotNames As Boolean = True
        Public Property IncludeMissingCallsigns As Boolean = True
        Public Property PollIntervalSeconds As Integer = 5
        Public Property SourceId As String = "virtualflight-online"
        Public Property SourceName As String = "VirtualFlight.Online"
        Public Property StaleAfterSeconds As Integer = 75
        Public Property StartAutomatically As Boolean = True
        ' Comma/semicolon-separated callsigns to omit from third-party traffic.
        Public Property ExcludedCallsigns As String = String.Empty
        Public Property MinimiseToTray As Boolean = True
        Public Property ShowActivityLog As Boolean = False
        Public Property MaxLogLines As Integer = 500
    End Class
End Namespace

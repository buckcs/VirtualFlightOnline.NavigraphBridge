Imports System
Imports System.IO
Imports System.Windows.Forms
Imports System.Text.Json
Imports VirtualFlightOnline.NavigraphBridge.Models

Namespace VirtualFlightOnline.NavigraphBridge
    ' Application entry point. Loads settings, enforces one running copy per executable name,
    ' and starts the Windows Forms user interface.
    Friend Module Program
        ' Reuse the same serializer settings for both reading and writing configuration.
        Private ReadOnly JsonOptions As New JsonSerializerOptions With {.WriteIndented = True}
        Private _instanceMutex As Threading.Mutex

        ' The mutex name includes the executable name. This prevents duplicate instances of the
        ' same copy while allowing separately renamed copies to run independently.
        <STAThread>
        Public Sub Main()
            ' Use the executable filename so differently named copies can run independently.
            Dim executableName As String = Path.GetFileNameWithoutExtension(Application.ExecutablePath)
            Dim mutexName As String = "Local\VirtualFlightOnline.NavigraphBridge." & executableName
            Dim createdNew As Boolean = False
            _instanceMutex = New Threading.Mutex(True, mutexName, createdNew)

            If Not createdNew Then
                MessageBox.Show("An instance of this application is already running.",
                                "VirtualFlight.Online for Navigraph",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)
                Return
            End If

            Try
                Application.EnableVisualStyles()
                Application.SetCompatibleTextRenderingDefault(False)

                ' Keep configuration beside the executable so users can edit it without rebuilding.
                Dim settingsPath As String = Path.Combine(AppContext.BaseDirectory, "appsettings.json")
                If Not File.Exists(settingsPath) Then
                    File.WriteAllText(settingsPath,
                        JsonSerializer.Serialize(New AppConfig(), JsonOptions))
                End If

                Dim config As AppConfig = JsonSerializer.Deserialize(Of AppConfig)(File.ReadAllText(settingsPath), JsonOptions)
                If config Is Nothing Then config = New AppConfig()
                Application.Run(New MainForm(config))
            Finally
                _instanceMutex.ReleaseMutex()
                _instanceMutex.Dispose()
            End Try
        End Sub
    End Module
End Namespace

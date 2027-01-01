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
        Private _activationEvent As Threading.EventWaitHandle
        Private _activationThread As Threading.Thread

        ' The mutex name includes the executable name. This prevents duplicate instances of the
        ' same copy while allowing separately renamed copies to run independently.
        <STAThread>
        Public Sub Main()
            ' Use the executable filename so differently named copies can run independently.
            Dim executableName As String = Path.GetFileNameWithoutExtension(Application.ExecutablePath)
            Dim mutexName As String = "Local\VirtualFlightOnline.NavigraphBridge." & executableName
            Dim activationEventName As String = "Local\VirtualFlightOnline.NavigraphBridge.Activate." & executableName
            Dim createdNew As Boolean = False
            _instanceMutex = New Threading.Mutex(True, mutexName, createdNew)

            If Not createdNew Then
                MessageBox.Show("An instance of this application is already running. Its window will now be brought to the front.",
                                "VirtualFlight.Online for Navigraph",
                                MessageBoxButtons.OK, MessageBoxIcon.Information)

                ' Signal the first instance only after the user dismisses this message.
                ' The first instance then restores its existing window from minimised or tray state.
                Try
                    Using activationSignal As Threading.EventWaitHandle =
                        Threading.EventWaitHandle.OpenExisting(activationEventName)
                        activationSignal.Set()
                    End Using
                Catch ex As Threading.WaitHandleCannotBeOpenedException
                    ' The first instance may be closing; there is no window left to activate.
                Catch ex As UnauthorizedAccessException
                    ' Do not prevent this second launch from exiting if signalling is unavailable.
                End Try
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

                ' A named auto-reset event provides a simple, per-user signal from a second
                ' launch to this running instance without starting another application window.
                _activationEvent = New Threading.EventWaitHandle(
                    False, Threading.EventResetMode.AutoReset, activationEventName)
                Dim mainForm As New MainForm(config)
                _activationThread = New Threading.Thread(
                    Sub()
                        Do
                            Try
                                _activationEvent.WaitOne()
                                If Not mainForm.IsDisposed AndAlso mainForm.IsHandleCreated Then
                                    mainForm.BeginInvoke(New Action(AddressOf mainForm.ActivateFromSecondInstance))
                                End If
                            Catch ex As ObjectDisposedException
                                Exit Do
                            Catch ex As InvalidOperationException
                                ' The form may be closing while a second launch is being signalled.
                                Exit Do
                            End Try
                        Loop
                    End Sub) With {
                        .IsBackground = True,
                        .Name = "Second-instance activation listener"
                    }
                _activationThread.Start()

                Application.Run(mainForm)
            Finally
                If _activationEvent IsNot Nothing Then
                    _activationEvent.Set()
                    If _activationThread IsNot Nothing Then _activationThread.Join(1000)
                    _activationEvent.Dispose()
                End If
                _instanceMutex.ReleaseMutex()
                _instanceMutex.Dispose()
            End Try
        End Sub
    End Module
End Namespace

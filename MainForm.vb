Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports System.Drawing
Imports System.Runtime.InteropServices
Imports VirtualFlightOnline.NavigraphBridge.Models
Imports VirtualFlightOnline.NavigraphBridge.Services

Namespace VirtualFlightOnline.NavigraphBridge
    ' Main application window. It owns the polling lifecycle, status display, activity log,
    ' and notification-area (system tray) behaviour.
    Public NotInheritable Class MainForm
        Inherits Form

        ' Configuration is shared with the services so the UI and background work use the same settings.
        Private ReadOnly _config As AppConfig
        Private ReadOnly _feed As Label = Value("Stopped")
        Private ReadOnly _simlink As Label = Value("Not started")
        Private ReadOnly _count As Label = Value("0")
        Private ReadOnly _updated As Label = Value("—")
        Private ReadOnly _excludedInput As New TextBox With {.Dock = DockStyle.Fill}
        Private ReadOnly _includeMissingNames As New CheckBox With {
            .Text = "Include records with missing pilot names", .AutoSize = True
        }
        Private ReadOnly _includeMissingCallsigns As New CheckBox With {
            .Text = "Include records with missing callsigns", .AutoSize = True
        }
        Private ReadOnly _log As New TextBox With {
            .Multiline = True, .ReadOnly = True, .ScrollBars = ScrollBars.Vertical,
            .Dock = DockStyle.Fill, .WordWrap = False
        }
        Private ReadOnly _showLog As New CheckBox With {.Text = "Show activity log", .AutoSize = True}
        ' Keep a bounded in-memory copy of recent log entries, even while the log window is hidden.
        Private ReadOnly _logLines As New Queue(Of String)()
        Private ReadOnly _maxLogLines As Integer
        Private _showLogMenuItem As ToolStripMenuItem
        Private ReadOnly _start As New Button With {.Text = "Start", .AutoSize = True}
        Private ReadOnly _stop As New Button With {.Text = "Stop", .AutoSize = True, .Enabled = False}
        Private ReadOnly _tray As NotifyIcon
        Private ReadOnly _trayMenu As ContextMenuStrip
        Private _cts As CancellationTokenSource
        Private _client As WhazzupClient
        Private _source As SimlinkTrafficSource
        Private _lastGood As DateTimeOffset?
        Private _clearedForStale As Boolean
        Private _allowClose As Boolean

        ' Build the window and tray menu in code, then wire up their events.
        Public Sub New(config As AppConfig)
            _config = config
            _maxLogLines = Math.Clamp(config.MaxLogLines, 50, 2000)
            Text = "VirtualFlight.Online for Navigraph"
            Width = 820
            Height = 560
            MinimumSize = New Size(680, 460)
            StartPosition = FormStartPosition.CenterScreen

            Dim layout As New TableLayoutPanel With {
                .Dock = DockStyle.Fill, .Padding = New Padding(12), .ColumnCount = 2, .RowCount = 10
            }
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 175))
            layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
            For index As Integer = 0 To 6
                layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
            Next
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 44))
            layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
            layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
            Controls.Add(layout)

            AddRow(layout, 0, "Whazzup feed", _feed)
            AddRow(layout, 1, "Navigraph Simlink", _simlink)
            AddRow(layout, 2, "Aircraft transmitted", _count)
            AddRow(layout, 3, "Last successful update", _updated)
            AddRow(layout, 4, "Excluded callsigns", _excludedInput)
            layout.Controls.Add(New Label With {.Text = "Missing pilot names", .AutoSize = True, .Padding = New Padding(0, 8, 0, 0)}, 0, 5)
            layout.Controls.Add(_includeMissingNames, 1, 5)
            layout.Controls.Add(New Label With {.Text = "Missing callsigns", .AutoSize = True, .Padding = New Padding(0, 8, 0, 0)}, 0, 6)
            layout.Controls.Add(_includeMissingCallsigns, 1, 6)

            Dim buttons As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .AutoSize = True}
            buttons.Controls.AddRange(New Control() {_start, _stop})
            layout.Controls.Add(buttons, 1, 7)
            layout.Controls.Add(New Label With {.Text = "Activity", .AutoSize = True}, 0, 8)
            layout.Controls.Add(_showLog, 1, 8)
            layout.Controls.Add(_log, 0, 9)
            layout.SetColumnSpan(_log, 2)

            _excludedInput.Text = If(config.ExcludedCallsigns, String.Empty)
            _includeMissingNames.Checked = config.IncludeMissingPilotNames
            _includeMissingCallsigns.Checked = config.IncludeMissingCallsigns
            _showLog.Checked = config.ShowActivityLog
            _log.Visible = config.ShowActivityLog
            layout.RowStyles(9).Height = If(config.ShowActivityLog, 100.0F, 0.0F)
            ' These controls are runtime overrides. They update the in-memory configuration
            ' immediately and take effect on the next poll; appsettings.json is not modified.
            AddHandler _excludedInput.TextChanged, Sub(sender, args) _config.ExcludedCallsigns = _excludedInput.Text
            AddHandler _includeMissingNames.CheckedChanged, Sub(sender, args) _config.IncludeMissingPilotNames = _includeMissingNames.Checked
            AddHandler _includeMissingCallsigns.CheckedChanged, Sub(sender, args) _config.IncludeMissingCallsigns = _includeMissingCallsigns.Checked
            AddHandler _showLog.CheckedChanged, Sub(sender, args) SetLogVisible(_showLog.Checked)

            _trayMenu = New ContextMenuStrip()
            _trayMenu.Items.Add("Open VirtualFlight.Online bridge", Nothing,
                Sub(sender, args) RestoreWindow())
            _trayMenu.Items.Add("Start", Nothing,
                Async Sub(sender, args) Await StartAsync())
            _trayMenu.Items.Add("Stop", Nothing,
                Sub(sender, args) StopBridge())
            _trayMenu.Items.Add(New ToolStripSeparator())

            _showLogMenuItem = New ToolStripMenuItem("Show activity log") With {
                .CheckOnClick = True, .Checked = config.ShowActivityLog
            }
            AddHandler _showLogMenuItem.CheckedChanged,
                Sub(sender, args)
                    If _showLog.Checked <> _showLogMenuItem.Checked Then
                        _showLog.Checked = _showLogMenuItem.Checked
                    End If
                End Sub
            _trayMenu.Items.Add(_showLogMenuItem)
            _trayMenu.Items.Add(New ToolStripSeparator())
            _trayMenu.Items.Add("Exit", Nothing, Sub(sender, args) ExitApplication())

            ' Read the icon embedded in this executable. This keeps the window and
            ' notification-area icons consistent without needing a separate ICO file
            ' in the published folder.
            Dim appIcon As Icon = SystemIcons.Application
            Try
                Dim executableIcon As Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                If executableIcon IsNot Nothing Then
                    appIcon = executableIcon
                End If
            Catch
                ' Keep the standard Windows icon if the embedded icon cannot be read.
            End Try

            Icon = appIcon
            _tray = New NotifyIcon With {
                .Text = "VirtualFlight.Online for Navigraph", .Icon = appIcon, .Visible = True
            }
            AddHandler _tray.MouseClick,
                Sub(sender, args)
                    If args.Button = MouseButtons.Left Then
                        RestoreWindow()
                    ElseIf args.Button = MouseButtons.Right Then
                        ShowTrayMenu()
                    End If
                End Sub
            AddHandler _tray.DoubleClick, Sub(sender, args) RestoreWindow()

            AddHandler _start.Click, Async Sub(sender, args) Await StartAsync()
            AddHandler _stop.Click, Sub(sender, args) StopBridge()
            AddHandler Resize,
                Sub(sender, args)
                    If _config.MinimiseToTray AndAlso WindowState = FormWindowState.Minimized Then HideToTray()
                End Sub
            AddHandler FormClosing,
                Sub(sender, args)
                    If Not _allowClose AndAlso _config.MinimiseToTray Then
                        args.Cancel = True
                        HideToTray()
                        Return
                    End If
                    StopBridge()
                    _tray.Visible = False
                    _tray.Dispose()
                    _trayMenu.Dispose()
                End Sub

            If _config.StartAutomatically Then
                AddHandler Shown, Async Sub(sender, args) Await StartAsync()
            End If
            Log("Missing pilot names included: " & _config.IncludeMissingPilotNames.ToString() &
                "; missing callsigns included: " & _config.IncludeMissingCallsigns.ToString() & ".")
            Log("Ready. Minimise this window to keep the bridge running in the notification area.")
        End Sub

        Private Shared Function Value(valueText As String) As Label
            Return New Label With {.Text = valueText, .AutoSize = True, .Padding = New Padding(0, 8, 0, 0)}
        End Function

        Private Shared Sub AddRow(table As TableLayoutPanel, row As Integer, labelText As String, valueControl As Control)
            table.Controls.Add(New Label With {
                .Text = labelText, .AutoSize = True, .Padding = New Padding(0, 8, 0, 0)
            }, 0, row)
            table.Controls.Add(valueControl, 1, row)
        End Sub

        ' Keep the checkbox, tray-menu item and available log area in sync.
        Private Sub SetLogVisible(visible As Boolean)
            _config.ShowActivityLog = visible
            _log.Visible = visible
            If _showLogMenuItem IsNot Nothing AndAlso _showLogMenuItem.Checked <> visible Then
                _showLogMenuItem.Checked = visible
            End If
            If Controls.Count > 0 AndAlso TypeOf Controls(0) Is TableLayoutPanel Then
                Dim layout As TableLayoutPanel = DirectCast(Controls(0), TableLayoutPanel)
                layout.RowStyles(9).Height = If(visible, 100.0F, 0.0F)
                layout.PerformLayout()
            End If
            If visible Then RefreshLogDisplay()
        End Sub

        ' Refill the visible text box from the bounded queue when the user opens the log.
        Private Sub RefreshLogDisplay()
            _log.Clear()
            If _logLines.Count > 0 Then _log.AppendText(String.Join(Environment.NewLine, _logLines) & Environment.NewLine)
            _log.SelectionStart = _log.TextLength
            _log.ScrollToCaret()
        End Sub

        ' Register the traffic source and begin polling. A non-null cancellation source means
        ' the bridge is already running, so repeated Start requests are ignored.
        Private Async Function StartAsync() As Task
            If _cts IsNot Nothing Then Return
            _cts = New CancellationTokenSource()
            _client = New WhazzupClient(_config)
            Try
                _source = New SimlinkTrafficSource(_config)
                _simlink.Text = "Source registered"
                _start.Enabled = False
                _stop.Enabled = True
                Log("Registered Simlink traffic source.")
                Await PollAsync(_cts.Token)
            Catch ex As OperationCanceledException
                ' Normal stop.
            Catch ex As Exception
                Log("FATAL: " & ex.ToString())
                StopBridge()
            End Try
        End Function

        ' Fetch and parse the live Whazzup feed, apply callsign exclusions, then publish a complete
        ' traffic snapshot to Simlink. An empty snapshot removes traffic when the feed goes stale.
        Private Async Function PollAsync(cancellationToken As CancellationToken) As Task
            While Not cancellationToken.IsCancellationRequested
                Try
                    Dim fetch As WhazzupFetchResult = Await _client.GetPilotsAsync(cancellationToken)
                    Dim parsed As WhazzupParseResult = fetch.Parse
                    Dim allPilots As IReadOnlyList(Of Pilot) = parsed.Pilots
                    ' Exclusions are applied locally; the upstream Whazzup feed is never modified.
                    Dim excluded As HashSet(Of String) = ParseExcludedCallsigns()
                    Dim pilots As Pilot() = allPilots.Where(Function(pilot) Not excluded.Contains(pilot.Callsign.Trim())).ToArray()

                    _source.Publish(pilots)
                    _lastGood = DateTimeOffset.Now
                    _clearedForStale = False
                    _feed.Text = "Connected"
                    _count.Text = $"{pilots.Length} (of {allPilots.Count})"
                    _updated.Text = _lastGood.Value.ToString("yyyy-MM-dd HH:mm:ss")
                    _simlink.Text = "Traffic snapshot submitted"

                    If fetch.HttpStatusCode > 0 Then
                        Log($"HTTP {fetch.HttpStatusCode}; {fetch.ResponseCharacters} response characters.")
                    Else
                        Log($"FILE {_config.WhazzupUrl}; {fetch.ResponseCharacters} characters.")
                    End If
                    Log($"Parser ({fetch.FeedFormat}): {parsed.CandidateRecords} candidate, {parsed.AcceptedRecords} accepted, {parsed.RejectedRecords} rejected.")
                    Log($"Submitted {pilots.Length} aircraft; excluded {allPilots.Count - pilots.Length}. Callsigns: " &
                        If(pilots.Length = 0, "(none)", String.Join(", ", pilots.Select(Function(pilot) pilot.Callsign))))
                    If excluded.Count > 0 Then Log("Configured exclusions: " & String.Join(", ", excluded))
                    For Each reason As String In parsed.RejectionReasons
                        Log("Parser rejected: " & reason)
                    Next
                Catch ex As OperationCanceledException
                    Throw
                Catch ex As Exception
                    _feed.Text = "Error: " & ex.Message
                    Log("Feed error: " & ex.Message)
                    If Not _clearedForStale AndAlso _lastGood.HasValue AndAlso
                       DateTimeOffset.Now - _lastGood.Value > TimeSpan.FromSeconds(Math.Max(15, _config.StaleAfterSeconds)) Then
                        _source.Publish(Array.Empty(Of Pilot)())
                        _clearedForStale = True
                        _count.Text = "0 (feed stale)"
                        Log("Feed stale; sent empty traffic snapshot.")
                    End If
                End Try

                Await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(_config.PollIntervalSeconds, 1, 60)), cancellationToken)
            End While
        End Function

        ' Accept comma- or semicolon-separated callsigns, ignoring case and surrounding whitespace.
        Private Function ParseExcludedCallsigns() As HashSet(Of String)
            Return If(_config.ExcludedCallsigns, String.Empty).
                Split(New Char() {","c, ";"c, ControlChars.Cr, ControlChars.Lf},
                      StringSplitOptions.RemoveEmptyEntries Or StringSplitOptions.TrimEntries).
                ToHashSet(StringComparer.OrdinalIgnoreCase)
        End Function

        ' Cancel the polling loop and dispose both network and Simlink resources. This is safe
        ' to call after a normal stop or when startup fails.
        Private Sub StopBridge()
            Dim cancellation As CancellationTokenSource = _cts
            _cts = Nothing
            Try
                If cancellation IsNot Nothing Then cancellation.Cancel()
            Catch
            End Try
            If cancellation IsNot Nothing Then cancellation.Dispose()

            If _client IsNot Nothing Then _client.Dispose()
            _client = Nothing
            If _source IsNot Nothing Then _source.Dispose()
            _source = Nothing
            _start.Enabled = True
            _stop.Enabled = False
            _feed.Text = "Stopped"
            _simlink.Text = "Disconnected"
            Log("Bridge stopped.")
        End Sub

        ' Display the context menu at the pointer. Activating it first is required by Windows
        ' for the menu to close correctly when the user clicks elsewhere.
        Private Sub ShowTrayMenu()
            _trayMenu.Show(Cursor.Position)
            ActivateWindow(_trayMenu.Handle)
        End Sub

        Private Shared Sub ActivateWindow(handle As IntPtr)
            If handle <> IntPtr.Zero Then SetForegroundWindow(handle)
        End Sub

        <DllImport("user32.dll")>
        Private Shared Function SetForegroundWindow(handle As IntPtr) As Boolean
        End Function

        ' Hide the main window without stopping the bridge; the tray icon remains available.
        Private Sub HideToTray()
            Hide()
            _tray.BalloonTipTitle = "VirtualFlight.Online bridge"
            _tray.BalloonTipText = "Still running in the notification area."
            _tray.ShowBalloonTip(1500)
        End Sub

        ' Called by Program when a second launch asks the existing instance to come forward.
        ' RestoreWindow handles both a normal minimised window and a window hidden in the tray.
        Public Sub ActivateFromSecondInstance()
            RestoreWindow()
        End Sub

        ' Bring the main window back from the notification area or restore it from minimised state.
        Private Sub RestoreWindow()
            If Not Visible Then Show()
            If WindowState = FormWindowState.Minimized Then WindowState = FormWindowState.Normal
            BringToFront()
            Activate()
            SetForegroundWindow(Handle)
        End Sub

        ' Set the flag so FormClosing performs a real exit instead of minimising to the tray.
        Private Sub ExitApplication()
            _allowClose = True
            Close()
        End Sub

        ' Add a timestamped entry to the bounded log. If called from a worker thread, marshal
        ' the update onto the UI thread before touching Windows Forms controls.
        Private Sub Log(message As String)
            If IsDisposed Then Return
            If InvokeRequired Then
                Try
                    BeginInvoke(New Action(Of String)(AddressOf Log), message)
                Catch ex As InvalidOperationException
                End Try
                Return
            End If

            Dim line As String = $"[{DateTime.Now:HH:mm:ss}] {message}"
            _logLines.Enqueue(line)
            While _logLines.Count > _maxLogLines
                _logLines.Dequeue()
            End While

            If _showLog.Checked Then
                _log.AppendText(line & Environment.NewLine)
                While _log.Lines.Length > _maxLogLines
                    Dim firstLineEnd As Integer = _log.Text.IndexOf(Environment.NewLine, StringComparison.Ordinal)
                    If firstLineEnd < 0 Then
                        _log.Clear()
                        Exit While
                    End If
                    _log.Select(0, firstLineEnd + Environment.NewLine.Length)
                    _log.SelectedText = String.Empty
                End While
                _log.SelectionStart = _log.TextLength
                _log.ScrollToCaret()
            End If
        End Sub
    End Class
End Namespace

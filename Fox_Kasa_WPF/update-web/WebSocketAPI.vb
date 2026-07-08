Imports System.Net.WebSockets
Imports System.Text
Imports System.Threading
Imports System.Windows.Input
Imports Newtonsoft.Json



'===========================================================================================================================================================
Public Class WebSocketAPI2
    Dim wsClientAPI As ClientWebSocket
    Public Delegate Sub MsgReceivedHandler(sender As Object, msg As MessageWS)
    Public Event MsgReceived As MsgReceivedHandler

    Public Sub New()
        wsClientAPI = New ClientWebSocket()
    End Sub

    Public Property MsgDisplay As New TextBox
    Public Property KonekcijaServer As String = "ws://192.168.1.11:7040/MPLocal"
    Public Property KonekcijaLokal As String = "wss://localhost:7040/MPLocal"
    Public Property LokalnaKonekcija As Boolean = False

    Public Property SlicicaZaKonekciju As New Image

    Protected Overridable Sub OnMsgReceived(e As MessageWS)
        RaiseEvent MsgReceived(Me, e)
    End Sub

    Async Function ConnectWSAPI(userID As String) As Task(Of Response)
        Dim resp As New Response
        resp.Status = "OK"
        wsClientAPI = New ClientWebSocket()
        Try
            If LokalnaKonekcija Then
                Await wsClientAPI.ConnectAsync(New Uri(KonekcijaLokal & "/api/websocket/connect/" + userID), CancellationToken.None)
            Else
                Await wsClientAPI.ConnectAsync(New Uri(KonekcijaServer & "/api/websocket/connect/" + userID), CancellationToken.None)
            End If
            LogMessage("Connected to the WebSocket API server.")
            resp.Message = "Connected to the WebSocket API server."
            SlicicaZaKonekciju.Visibility = Visibility.Hidden
            ' Start listening for messages
            Await ReceiveMessagesAsync(wsClientAPI)
        Catch ex As Exception
            LogMessage($"WS error: {ex.Message}")
            resp.Status = "Error"
            resp.Message = ex.Message
            SlicicaZaKonekciju.Visibility = Visibility.Visible
        End Try

        Return resp
    End Function

    Private Async Function ReceiveMessagesAsync(clientWebSocket As ClientWebSocket) As Task
        Dim buffer = New Byte(4095) {}
        Dim paket As New MessageWS

        While clientWebSocket.State = WebSocketState.Open
            Dim result = Await clientWebSocket.ReceiveAsync(New ArraySegment(Of Byte)(buffer), CancellationToken.None)

            If result.MessageType = WebSocketMessageType.Text Then
                Dim message = Encoding.UTF8.GetString(buffer, 0, result.Count)
                JsonConvert.PopulateObject(message, paket)

                OnMsgReceived(paket)

                If paket.MsgCode = "Status" Then
                    LogMessage($"Received: {paket.Message}")
                End If

            ElseIf result.MessageType = WebSocketMessageType.Close Then
                'LogMessage("Server initiated close. Closing WebSocket...")
                Await clientWebSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Server initiated close", CancellationToken.None)
            End If
        End While
    End Function

    Public Async Function SendMessageAsync(message As String) As Task
        If wsClientAPI IsNot Nothing AndAlso wsClientAPI.State = WebSocketState.Open Then
            Dim messageBytes As Byte() = Encoding.UTF8.GetBytes(message)
            Dim buffer = New ArraySegment(Of Byte)(messageBytes)
            Try
                Await wsClientAPI.SendAsync(buffer, WebSocketMessageType.Text, True, CancellationToken.None)
                LogMessage($"Sent: {message}")
            Catch ex As Exception
                LogMessage($"Send error: {ex.Message}")
            End Try
        Else
            LogMessage("WebSocket is not connected.")
        End If
    End Function

    Public Sub LogMessage(message As String)
        MsgDisplay.Dispatcher.Invoke(Sub()
                                         MsgDisplay.Text &= message & Environment.NewLine
                                     End Sub)

    End Sub

    Public Sub Disconnect()
        If wsClientAPI.State = WebSocketState.Open Or wsClientAPI.State = WebSocketState.Connecting Then
            Try
                wsClientAPI.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by the client", CancellationToken.None).GetAwaiter().GetResult()
                LogMessage("Disconnected from WebSocket server.")
            Catch ex As Exception
                LogMessage($"Error disconnecting from WebSocket server: {ex.Message}")
            End Try
        Else
            LogMessage("Not connected to WebSocket server.")
        End If
    End Sub
End Class

Public Class MessageWS
    Public Sub New()
        Art = New Artikal
    End Sub
    Public Property Prodavnica As Short
    Public Property Kasa As Short
    Public Property Message As String
    Public Property MsgCode As String
    Public Property Art As Artikal

End Class



Public Class WebSocketManager

    Public Enum WsState
        Disconnected
        Connecting
        Connected
        Reconnecting
    End Enum

    Private _ws As ClientWebSocket
    Private _cts As CancellationTokenSource
    Private _serverUri As Uri

    Private _lastPong As DateTime
    Private ReadOnly _heartbeatInterval As TimeSpan = TimeSpan.FromSeconds(5)
    Private ReadOnly _heartbeatTimeout As TimeSpan = TimeSpan.FromSeconds(15)

    Public Event StateChanged(state As WsState)
    Public Event MessageReceived(message As MessageWS)

    Public Property KonekcijaServer As String = "ws://192.168.1.11:7040/MPLocal"
    Public Property KonekcijaLokal As String = "wss://localhost:7040/MPLocal"
    Public Property LokalnaKonekcija As Boolean = False

    Public Sub New(url As String)
        _serverUri = New Uri(url)
    End Sub

    ' ===============================
    ' PUBLIC API
    ' ===============================

    Public Sub Start()
        _cts = New CancellationTokenSource()
        Task.Run(Function() ConnectionLoop(_cts.Token))
    End Sub

    Public Sub [Stop]()
        _cts?.Cancel()
    End Sub

    Public Async Function SendAsync(message As String) As Task
        If _ws Is Nothing OrElse _ws.State <> WebSocketState.Open Then Return
        Await SendInternalAsync(message)
    End Function

    Private Async Function SendInternalAsync(msg As MessageWS) As Task

        Dim json = JsonConvert.SerializeObject(msg)
        Dim data = Encoding.UTF8.GetBytes(json)

        Await _ws.SendAsync(
            New ArraySegment(Of Byte)(data),
            WebSocketMessageType.Text,
            True,
            CancellationToken.None
        )
    End Function


    ' ===============================
    ' CONNECTION + RECONNECT LOOP
    ' ===============================

    Private Async Function ConnectionLoop(ct As CancellationToken) As Task

        While Not ct.IsCancellationRequested

            Try
                RaiseEvent StateChanged(WsState.Connecting)

                _ws = New ClientWebSocket()
                Await _ws.ConnectAsync(_serverUri, ct)

                _lastPong = DateTime.UtcNow
                RaiseEvent StateChanged(WsState.Connected)

                ' heartbeat u pozadini
                Dim unused = Task.Run(Function() HeartbeatLoop(ct))

                ' receive blokira dok je veza OK
                Await ReceiveLoop(ct)

            Catch ex As Exception
                RaiseEvent StateChanged(WsState.Reconnecting)
            End Try

            Await Task.Delay(3000, ct) ' pauza pre reconnect-a
        End While
    End Function

    ' ===============================
    ' RECEIVE LOOP
    ' ===============================

    Private Async Function ReceiveLoop(ct As CancellationToken) As Task

        Dim buffer(4096) As Byte

        While _ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested

            Dim result = Await _ws.ReceiveAsync(New ArraySegment(Of Byte)(buffer), ct)

            If result.MessageType = WebSocketMessageType.Close Then Exit While

            Dim json = Encoding.UTF8.GetString(buffer, 0, result.Count)
            Dim msg As MessageWS = JsonConvert.DeserializeObject(Of MessageWS)(json)

            If msg.MsgCode = "PONG" Then
                _lastPong = DateTime.UtcNow
            Else
                RaiseEvent MessageReceived(msg)
            End If
        End While

        Throw New Exception("Receive loop ended")
    End Function


    ' ===============================
    ' HEARTBEAT LOOP
    ' ===============================

    Private Async Function HeartbeatLoop(ct As CancellationToken) As Task

        While _ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested

            Dim ping As New MessageWS With {
            .MsgCode = "PING"
        }

            Await SendInternalAsync(ping)

            Await Task.Delay(_heartbeatInterval, ct)

            If DateTime.UtcNow - _lastPong > _heartbeatTimeout Then
                Throw New Exception("Heartbeat timeout")
            End If
        End While
    End Function


    ' ===============================
    ' INTERNAL SEND
    ' ===============================

    Private Async Function SendInternalAsync(message As String) As Task
        Dim data = Encoding.UTF8.GetBytes(message)

        Await _ws.SendAsync(
            New ArraySegment(Of Byte)(data),
            WebSocketMessageType.Text,
            True,
            CancellationToken.None
        )
    End Function

End Class




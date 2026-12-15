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
        Dim ws As ClientWebSocket = _ws
        If ws Is Nothing OrElse ws.State <> WebSocketState.Open Then Return
        Try
            Await SendInternalAsync(ws, message)
        Catch ex As Exception
            ' veza je pukla - ConnectionLoop ce je sam ponovo uspostaviti
            Log("WebSocket: slanje nije uspelo - " & ex.Message)
        End Try
    End Function


    ' ===============================
    ' CONNECTION + RECONNECT LOOP
    ' ===============================
    ' Svaka veza ima svoj ClientWebSocket i svoj heartbeat. Kad veza pukne iz bilo kog razloga
    ' (server zatvori vezu, mreza nestane, heartbeat timeout), ReceiveLoop izlazi sa greskom,
    ' stara veza se zatvara i posle 3 sekunde pravi se nova - bez restarta programa.

    Private Async Function ConnectionLoop(ct As CancellationToken) As Task

        While Not ct.IsCancellationRequested

            Dim ws As ClientWebSocket = Nothing
            Dim vezaCts As CancellationTokenSource = Nothing

            Try
                RaiseEvent StateChanged(WsState.Connecting)

                ws = New ClientWebSocket()
                _ws = ws
                Await ws.ConnectAsync(_serverUri, ct)

                _lastPong = DateTime.UtcNow
                _stigaoOdgovor = False
                RaiseEvent StateChanged(WsState.Connected)

                ' heartbeat u pozadini, vezan samo za ovu vezu (gasi se kad se veza zatvori)
                vezaCts = CancellationTokenSource.CreateLinkedTokenSource(ct)
                Dim hbToken As CancellationToken = vezaCts.Token
                Dim unused = Task.Run(Function() HeartbeatLoop(ws, hbToken))

                ' receive blokira dok je veza OK
                Await ReceiveLoop(ws, ct)

            Catch ex As Exception
                If Not ct.IsCancellationRequested Then
                    Log("WebSocket: veza prekinuta (" & ex.Message & ") - ponovno povezivanje")
                End If
            Finally
                ' zaustavi heartbeat ove veze i oslobodi stari socket
                Try
                    vezaCts?.Cancel()
                    vezaCts?.Dispose()
                Catch
                End Try
                Try
                    ws?.Abort()
                    ws?.Dispose()
                Catch
                End Try
            End Try

            If ct.IsCancellationRequested Then Exit While

            RaiseEvent StateChanged(WsState.Reconnecting)

            Try
                Await Task.Delay(3000, ct) ' pauza pre reconnect-a
            Catch ex As OperationCanceledException
                Exit While
            End Try
        End While
    End Function

    ' ===============================
    ' RECEIVE LOOP
    ' ===============================

    Private Async Function ReceiveLoop(ws As ClientWebSocket, ct As CancellationToken) As Task

        Dim buffer(4096) As Byte

        While ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested

            Dim result = Await ws.ReceiveAsync(New ArraySegment(Of Byte)(buffer), ct)

            If result.MessageType = WebSocketMessageType.Close Then Exit While

            ' svaka primljena poruka (i PING koji server vrati) znaci da je veza ziva
            _lastPong = DateTime.UtcNow
            _stigaoOdgovor = True

            Dim msg As MessageWS = Nothing
            Try
                Dim json = Encoding.UTF8.GetString(buffer, 0, result.Count)
                msg = JsonConvert.DeserializeObject(Of MessageWS)(json)
            Catch ex As Exception
                ' neispravna poruka ne sme da obori vezu
                Log("WebSocket: neispravna poruka - " & ex.Message)
            End Try
            If msg Is Nothing Then Continue While

            ' PING/PONG su samo provera veze, ne salju se dalje programu
            If msg.MsgCode <> "PONG" AndAlso msg.MsgCode <> "PING" Then
                RaiseEvent MessageReceived(msg)
            End If
        End While

        Throw New Exception("Receive loop ended")
    End Function


    ' ===============================
    ' HEARTBEAT LOOP
    ' ===============================
    ' Ranije je "Heartbeat timeout" bacao gresku koju niko nije hvatao: veza je ostajala "mrtva",
    ' ReceiveAsync je cekao zauvek i WebSocket se nikad nije ponovo povezao. Sada se mrtva veza
    ' prekida (Abort), ReceiveLoop odmah izlazi i ConnectionLoop pravi novu vezu.
    '
    ' Server (SocketManagerN2) ne odgovara sa PONG, vec primljenu poruku vraca kasi iz polja Kasa.
    ' Zato PING mora da nosi broj kase - tada se PING vraca i potvrdjuje da je veza ziva.
    ' Timeout se proverava tek kad je na ovoj vezi stigao bar jedan odgovor: ako server ne vraca
    ' poruke (npr. starija verzija servera), veza se NE prekida svakih 15 sekundi; mrtva veza se tada
    ' otkriva kad slanje PING-a ne uspe.

    Private _stigaoOdgovor As Boolean = False

    Private Async Function HeartbeatLoop(ws As ClientWebSocket, ct As CancellationToken) As Task
        Try
            While ws.State = WebSocketState.Open AndAlso Not ct.IsCancellationRequested

                Dim ping As New MessageWS With {
                    .MsgCode = "PING",
                    .Prodavnica = CShort(PrijavljenaProdavnica),
                    .Kasa = CShort(PrijavljenaKasaSifra)
                }

                Await SendInternalAsync(ws, JsonConvert.SerializeObject(ping))

                Await Task.Delay(_heartbeatInterval, ct)

                If _stigaoOdgovor AndAlso DateTime.UtcNow - _lastPong > _heartbeatTimeout Then
                    Log("WebSocket: Heartbeat timeout - veza se prekida i ponovo uspostavlja")
                    ws.Abort()
                    Exit While
                End If
            End While
        Catch ex As OperationCanceledException
            ' veza je zatvorena ili se program gasi
        Catch ex As Exception
            ' PING nije mogao da se posalje - veza je mrtva, prekini je da bi se napravila nova
            Try
                ws.Abort()
            Catch
            End Try
        End Try
    End Function


    ' ===============================
    ' INTERNAL SEND
    ' ===============================
    ' ClientWebSocket dozvoljava samo jedno slanje u isto vreme (PING i ostale poruke)
    Private ReadOnly _sendLock As New SemaphoreSlim(1, 1)

    Private Async Function SendInternalAsync(ws As ClientWebSocket, message As String) As Task
        Dim data = Encoding.UTF8.GetBytes(message)

        Await _sendLock.WaitAsync()
        Try
            Await ws.SendAsync(
                New ArraySegment(Of Byte)(data),
                WebSocketMessageType.Text,
                True,
                CancellationToken.None
            )
        Finally
            _sendLock.Release()
        End Try
    End Function

End Class




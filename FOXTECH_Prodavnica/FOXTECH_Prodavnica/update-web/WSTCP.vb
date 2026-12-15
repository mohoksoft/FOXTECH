Imports System.IO
Imports System.Net.Sockets
Imports System.Net.WebSockets
Imports System.Text
Imports System.Threading
Imports Newtonsoft.Json
Imports ZXing.OneD

Public Interface IMessageTransport
    Event MsgReceived As Action(Of MessageWS)
    Function ConnectAsync(userId As String) As Task(Of Response)
    Function SendAsync(message As String) As Task
    Sub Disconnect()
    ReadOnly Property IsConnected As Boolean
End Interface


Public Class WebSocketTransport
    Implements IMessageTransport

    Private wsClientAPI As ClientWebSocket
    Private _baseUrl As String

    Public Event MsgReceived As Action(Of MessageWS) _
        Implements IMessageTransport.MsgReceived

    Public Sub New(baseUrl As String)
        _baseUrl = baseUrl
    End Sub

    Public ReadOnly Property IsConnected As Boolean _
        Implements IMessageTransport.IsConnected
        Get
            Return wsClientAPI IsNot Nothing AndAlso
                   wsClientAPI.State = WebSocketState.Open
        End Get
    End Property

    Public Async Function ConnectAsync(userId As String) _
        As Task(Of Response) Implements IMessageTransport.ConnectAsync

        Dim resp As New Response With {.Status = "OK"}

        wsClientAPI = New ClientWebSocket()

        Try
            Await wsClientAPI.ConnectAsync(New Uri(_baseUrl & "/api/websocket/connect/" & userId), CancellationToken.None)

            Dim rl = ReceiveLoop()

        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = ex.Message
        End Try

        Return resp
    End Function

    Private Async Function ReceiveLoop() As Task
        Dim buffer = New Byte(4095) {}

        While wsClientAPI.State = WebSocketState.Open
            Dim result = Await wsClientAPI.ReceiveAsync(
                New ArraySegment(Of Byte)(buffer),
                CancellationToken.None)

            If result.MessageType = WebSocketMessageType.Text Then
                Dim message = Encoding.UTF8.GetString(buffer, 0, result.Count)
                Dim paket = JsonConvert.DeserializeObject(Of MessageWS)(message)
                RaiseEvent MsgReceived(paket)
            End If
        End While
    End Function

    Public Async Function SendAsync(message As String) _
        As Task Implements IMessageTransport.SendAsync

        Dim bytes = Encoding.UTF8.GetBytes(message)
        Await wsClientAPI.SendAsync(
            New ArraySegment(Of Byte)(bytes),
            WebSocketMessageType.Text,
            True,
            CancellationToken.None)
    End Function

    Public Sub Disconnect() Implements IMessageTransport.Disconnect
        wsClientAPI?.Abort()
    End Sub
End Class

Public Class TcpTransport
    Implements IMessageTransport

    Private _client As TcpClient
    Private _stream As NetworkStream
    Private _reader As StreamReader
    Private _writer As StreamWriter
    Private _server As String
    Private _port As Integer

    Public Event MsgReceived As Action(Of MessageWS) _
        Implements IMessageTransport.MsgReceived

    Public Sub New(server As String, port As Integer)
        _server = server
        _port = port
    End Sub

    Public ReadOnly Property IsConnected As Boolean _
        Implements IMessageTransport.IsConnected
        Get
            Return _client IsNot Nothing AndAlso _client.Connected
        End Get
    End Property

    Public Async Function ConnectAsync(userId As String) _
        As Task(Of Response) Implements IMessageTransport.ConnectAsync

        Dim resp As New Response With {.Status = "OK"}

        Try
            _client = New TcpClient()
            Await _client.ConnectAsync(_server, _port)

            _stream = _client.GetStream()
            _reader = New StreamReader(_stream)
            _writer = New StreamWriter(_stream) With {.AutoFlush = True}

            ' IDENTIFIKACIJA
            Dim connectMsg As New MessageWS With {.Kasa = CShort(userId), .MsgCode = "CONNECT"}
            Await _writer.WriteLineAsync(JsonConvert.SerializeObject(connectMsg))

            Dim rl = ReceiveLoop()

        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = ex.Message
        End Try

        Return resp
    End Function

    Private Async Function ReceiveLoop() As Task
        While _client.Connected
            Dim line = Await _reader.ReadLineAsync()
            If line Is Nothing Then Exit While

            Dim paket = JsonConvert.DeserializeObject(Of MessageWS)(line)
            RaiseEvent MsgReceived(paket)
        End While
    End Function

    Public Async Function SendAsync(message As String) _
        As Task Implements IMessageTransport.SendAsync

        Await _writer.WriteLineAsync(message)
    End Function

    Public Sub Disconnect() Implements IMessageTransport.Disconnect
        _client?.Close()
    End Sub
End Class


Public Class WebSocketAPI3

    Public Event MsgReceived(sender As Object, msg As MessageWS)

    Private _transport As IMessageTransport

    Public Property KonekcijaServer As String = "ws://192.168.1.11:7040/MPLocal"
    Public Property KonekcijaLokal As String = "wss://localhost:7040/MPLocal"
    Public Property LokalnaKonekcija As Boolean = False
    Public Property MsgDisplay As New TextBox
    Public Property ServerWS As String = "ws://192.168.1.11:7040/MPLocal"
    Public Property ServerTCP As String = "192.168.1.11"
    Public Property TcpPort As Integer = 9001

    Public Async Function Connect(userId As String) As Task(Of Response)

        Try
            ' Ako je Win7 → koristi TCP
            If Environment.OSVersion.Version.ToString.Contains("6.1") Then
                _transport = New TcpTransport(ServerTCP, TcpPort)
                LogMessage("Connected to TCP Server.")
            Else
                If LokalnaKonekcija Then
                    ServerWS = KonekcijaLokal
                Else
                    ServerWS = KonekcijaServer
                End If
                LogMessage("Connected to WS Server.")
                _transport = New WebSocketTransport(ServerWS)
            End If
        Catch ex As Exception
            MsgDisplay.AppendText($"Error initializing transport: {ex.Message}{Environment.NewLine}")
            Return New Response With {.Status = "Error", .Message = ex.Message}
        End Try

        AddHandler _transport.MsgReceived,
            Sub(msg)
                RaiseEvent MsgReceived(Me, msg)
            End Sub

        Return Await _transport.ConnectAsync(userId)
    End Function

    Public Async Function SendMessageAsync(paket As MessageWS) As Task
        If _transport Is Nothing Then Exit Function
        Dim json = JsonConvert.SerializeObject(paket)
        Await _transport.SendAsync(json)
    End Function

    Public Sub Disconnect()
        _transport?.Disconnect()
    End Sub

    Public Sub LogMessage(message As String)
        MsgDisplay.Dispatcher.Invoke(Sub()
                                         MsgDisplay.Text &= message & Environment.NewLine
                                     End Sub)

    End Sub
End Class


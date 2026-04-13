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
            LogMessage("Connected to WS Server.")
            resp.Message = "Connected to the WebSocket API server."
            ' Start listening for messages
            Await ReceiveMessagesAsync(wsClientAPI)
        Catch ex As Exception
            LogMessage($"WS error: {ex.Message}")
            resp.Status = "Error"
            resp.Message = ex.Message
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
        ArtPopis = New ArtikalPopis
    End Sub
    Public Property Prodavnica As Short
    Public Property Kasa As Short
    Public Property Message As String
    Public Property MsgCode As String
    Public Property Art As Artikal
    Public Property ArtPopis As ArtikalPopis
End Class



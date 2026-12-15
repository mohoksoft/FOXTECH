Imports System.Net.Sockets
Imports System.Text
Imports Newtonsoft.Json
Imports System.IO
Imports System.Threading

Public Class TcpAPI

    Private client As TcpClient
    Private stream As NetworkStream
    Private reader As StreamReader
    Private writer As StreamWriter
    Private cts As CancellationTokenSource

    Public Delegate Sub MsgReceivedHandler(sender As Object, msg As MessageWS)
    Public Event MsgReceived As MsgReceivedHandler

    Public Property MsgDisplay As TextBox
    Public Property ServerIP As String = "192.168.1.11"
    Public Property ServerPort As Integer = 7040

    Protected Overridable Sub OnMsgReceived(msg As MessageWS)
        RaiseEvent MsgReceived(Me, msg)
    End Sub

    ' =======================
    ' CONNECT
    ' =======================
    Public Async Function Connect(userId As String) As Task(Of Response)
        Dim resp As New Response With {.Status = "OK"}

        Try
            client = New TcpClient()
            Await client.ConnectAsync(ServerIP, ServerPort)

            stream = client.GetStream()
            reader = New StreamReader(stream, Encoding.UTF8)
            writer = New StreamWriter(stream, Encoding.UTF8) With {.AutoFlush = True}

            cts = New CancellationTokenSource()

            LogMessage("TCP connected.")

            ' optional handshake
            Dim hello As New MessageWS With {
                .MsgCode = "CONNECT",
                .Message = userId
            }
            Await SendAsync(hello)

            ' start listening (background)
            Await Task.Run(Function() ReceiveLoop(cts.Token))

            resp.Message = "Connected to TCP server."
        Catch ex As Exception
            resp.Status = "Error"
            resp.Message = ex.Message
            LogMessage("TCP error: " & ex.Message)
        End Try

        Return resp
    End Function

    ' =======================
    ' RECEIVE LOOP
    ' =======================
    Private Async Function ReceiveLoop(token As CancellationToken) As Task
        Try
            While Not token.IsCancellationRequested AndAlso client.Connected
                Dim line = Await reader.ReadLineAsync()

                If String.IsNullOrEmpty(line) Then Exit While

                Dim msg As New MessageWS
                JsonConvert.PopulateObject(line, msg)

                OnMsgReceived(msg)

                If msg.MsgCode = "Status" Then
                    LogMessage("Received: " & msg.Message)
                End If
            End While
        Catch ex As Exception
            LogMessage("Receive error: " & ex.Message)
        End Try
    End Function

    ' =======================
    ' SEND
    ' =======================
    Public Async Function SendAsync(msg As MessageWS) As Task
        If writer Is Nothing Then Exit Function

        Try
            Dim json = JsonConvert.SerializeObject(msg)
            Await writer.WriteLineAsync(json)
            LogMessage("Sent: " & json)
        Catch ex As Exception
            LogMessage("Send error: " & ex.Message)
        End Try
    End Function

    ' =======================
    ' DISCONNECT
    ' =======================
    Public Sub Disconnect()
        Try
            cts?.Cancel()
            reader?.Close()
            writer?.Close()
            stream?.Close()
            client?.Close()

            LogMessage("TCP disconnected.")
        Catch ex As Exception
            LogMessage("Disconnect error: " & ex.Message)
        End Try
    End Sub

    ' =======================
    ' LOG
    ' =======================
    Private Sub LogMessage(msg As String)
        If MsgDisplay Is Nothing Then Return

        MsgDisplay.Dispatcher.Invoke(Sub()
                                         MsgDisplay.AppendText(msg & Environment.NewLine)
                                     End Sub)
    End Sub

End Class

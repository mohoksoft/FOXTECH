Imports System.Net.Sockets
Imports System.Text
Imports System.Text.Json
Imports System.Threading
Imports System.Threading.Tasks

Public Class EcrTcpClientS

    Private _client As TcpClient
    Private _stream As NetworkStream

    Public ReadOnly Property IsConnected As Boolean
        Get
            Return If(_client IsNot Nothing AndAlso _client.Connected, True, False)
        End Get
    End Property

    Public Event OnIntermediateStatus(status As String)
    Public Event OnFinalResponse(response As EcrResponseRoot)
    Public Event OnError(message As String)

    Public Async Function ConnectAsync(ip As String, port As Integer) As Task
        _client = New TcpClient()
        Try
            Await _client.ConnectAsync(ip, port)
            _stream = _client.GetStream()
        Catch ex As Exception
            MessageBox.Show(ex.Message)
        End Try
    End Function

    Public Async Function SendAsync(json As String, Optional timeoutMs As Integer = 60000) As Task

        If Not IsConnected Then
            Throw New Exception("Not connected.")
        End If

        Dim data As Byte() = Encoding.UTF8.GetBytes(json)
        Await _stream.WriteAsync(data, 0, data.Length)

        Dim cts As New CancellationTokenSource(timeoutMs)

        Await ReadLoop(cts.Token)
    End Function

    Public Async Function SendAsync(json As EcrRequestRoot, Optional timeoutMs As Integer = 60000) As Task

        If Not IsConnected Then
            MsgBox("Not connected.")
            Return
        End If

        Dim j As String = JsonSerializer.Serialize(json)

        Dim data As Byte() = Encoding.UTF8.GetBytes(j)
        Await _stream.WriteAsync(data, 0, data.Length)

        Dim cts As New CancellationTokenSource(timeoutMs)

        Await ReadLoop(cts.Token)
    End Function

    Private Async Function ReadLoop(token As CancellationToken) As Task

        Dim buffer(8191) As Byte

        While Not token.IsCancellationRequested
            Try
                If _stream.DataAvailable Then
                    Await Task.Delay(100, token)
                    Continue While
                End If
                Dim bytesRead As Integer = Await _stream.ReadAsync(buffer, 0, buffer.Length, token)

                If bytesRead = 0 Then Exit While

                Dim json As String = Encoding.UTF8.GetString(buffer, 0, bytesRead)


                Dim response = JsonSerializer.Deserialize(Of EcrResponseRoot)(json)

                If response.response IsNot Nothing AndAlso response.response.intermediateStatus IsNot Nothing Then

                    RaiseEvent OnIntermediateStatus(response.response.intermediateStatus)
                Else
                    RaiseEvent OnFinalResponse(response)
                    Exit While
                End If

            Catch ex As Exception
                RaiseEvent OnError("Parse error: " & ex.Message)
            End Try

        End While
kraj:
    End Function

    Public Sub Disconnect()
        If _stream IsNot Nothing Then _stream.Close()
        If _client IsNot Nothing Then _client.Close()
    End Sub

End Class

'Public Class EcrRequestRoot
'    Public Property header As Header
'    Public Property request As Request
'End Class

'Public Class EcrResponseRoot
'    Public Property header As Header
'    Public Property response As ECRResponse
'End Class

'Public Class Header
'    Public Property length As Integer
'    Public Property hash As String
'    Public Property version As String
'End Class

'Public Class ECRResponse
'    Public Property financial As Financial
'    Public Property intermediateMessage As String
'    Public Property intermediateMessageEnglish As String
'    Public Property intermediateStatus As String

'End Class

'Public Class Financial
'    Public Property transaction As String
'    Public Property dateTime As String
'    Public Property result As Result
'    Public Property amounts As Amounts
'    Public Property flags As Flags
'    Public Property id As Id
'    Public Property options As Options
'    Public Property useIntermediateMessages As Boolean
'End Class

'Public Class Result
'    Public Property code As String
'    Public Property message As String
'    Public Property terminalResponse As String
'End Class

'Public Class Amounts
'    Public Property base As String
'    Public Property currencyCode As String
'    Public Property total As String
'End Class

'Public Class Flags
'    Public Property cvm As Cvm
'End Class

'Public Class Id
'    Public Property card As Card
'    Public Property ecr As String
'End Class

'Public Class Cvm
'    Public Property pinOnline As String
'End Class
'Public Class Card
'    Public Property bin As String
'    Public Property cardInterface As String
'    Public Property name As String
'    Public Property pan As String
'End Class

'Public Class Request
'    Public Property financial As Financial
'End Class

'Public Class Options
'    Public language As String
'    Public print As Boolean
'End Class


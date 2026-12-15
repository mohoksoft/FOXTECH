Imports System.IO.Ports
Imports System.Text

Public Class POSDisplay
    Public Property DisplayPort As SerialPort
    Public Property IsConnected As Boolean

    Private PrviRed As Byte()
    Private DrugiRed As Byte()
    Private TreciRed As Byte()
    Private CetvrtiRed As Byte()

    Public Function OpenPort(portName As String) As Boolean
        Try
            'DisplayPort = New SerialPort(portName, baudRate)
            DisplayPort.PortName = portName
            DisplayPort.Open()
            DisplayPort.ReadTimeout = 500
            DisplayPort.WriteTimeout = 500
            IsConnected = True
            Return True
        Catch ex As Exception
            IsConnected = False
            Return False
        End Try
    End Function

    Public Sub PisiPrviRed(text As String)
        If IsConnected Then
            Try
                PrviRed = New Byte(20) {}
                PrviRed(0) = 24
                DisplayPort.Write(PrviRed, 0, 1)
                PrviRed = Encoding.UTF8.GetBytes(text)
                DisplayPort.Write(PrviRed, 0, text.Length)
                PrviRed(0) = 13
                PrviRed(1) = 10
                DisplayPort.Write(PrviRed, 0, 2)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

    Public Sub PisiDrugiRed(text As String)
        If IsConnected Then
            Try
                DrugiRed = New Byte(20) {}
                DrugiRed(0) = 24
                DisplayPort.Write(DrugiRed, 0, 1)
                DrugiRed = Encoding.UTF8.GetBytes(text)
                DisplayPort.Write(DrugiRed, 0, text.Length)
                DrugiRed(0) = 13
                DrugiRed(1) = 10
                DisplayPort.Write(DrugiRed, 0, 2)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

    Public Sub PisiTreciRed(text As String)
        If IsConnected Then
            Try
                TreciRed = New Byte(20) {}
                TreciRed(0) = 24
                DisplayPort.Write(TreciRed, 0, 1)
                TreciRed = Encoding.UTF8.GetBytes(text)
                DisplayPort.Write(TreciRed, 0, text.Length)
                TreciRed(0) = 13
                TreciRed(1) = 10
                DisplayPort.Write(TreciRed, 0, 2)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

    Public Sub PisiCetvrtiRed(text As String)
        If IsConnected Then
            Try
                CetvrtiRed = New Byte(20) {}
                CetvrtiRed(0) = 24
                DisplayPort.Write(CetvrtiRed, 0, 1)
                CetvrtiRed = Encoding.UTF8.GetBytes(text)
                DisplayPort.Write(CetvrtiRed, 0, text.Length)
                CetvrtiRed(0) = 13
                CetvrtiRed(1) = 10
                DisplayPort.Write(CetvrtiRed, 0, 2)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

    Public Sub BrisiDisplej()
        If IsConnected Then
            Try
                Dim buf() As Byte
                buf = New Byte(1) {}
                buf(0) = 12 'CLR
                DisplayPort.Write(buf, 0, 1)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

    Public Sub ClosePort()
        If IsConnected Then
            Try
                DisplayPort.Close()
                IsConnected = False
            Catch ex As Exception
                ' Handle close error
            End Try
        End If
    End Sub

    'Public Sub BaferPrviRed(text As String)
    '    If IsConnected Then
    '        Try
    '            PrviRed = New Char(20) {}
    '            PrviRed = 12 & text.ToCharArray() & vbCrLf
    '            DisplayPort.Write(PrviRed, 0, text.Length + 3)
    '        Catch ex As Exception
    '            ' Handle write error
    '        End Try
    '    End If
    'End Sub

    Public Sub BaferShow()
        If IsConnected Then
            Try
                Dim buf() As Byte
                buf = New Byte(1) {}
                buf(0) = 13 'CR
                DisplayPort.Write(buf, 0, 1)
            Catch ex As Exception
                ' Handle write error
            End Try
        End If
    End Sub

End Class

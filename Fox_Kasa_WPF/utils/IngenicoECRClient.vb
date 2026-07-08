Imports System.Net.Sockets
Imports System.Text

Public Class IngenicoEcrClient
    Private ReadOnly _ip As String
    Private ReadOnly _port As Integer

    Public Event FrameReceived As Action(Of String)         ' kompletan frame
    Public Event AckReceived As Action                   ' 0x06
    Public Event NakReceived As Action                   ' 0x15
    Public Event ErrorOccurred As Action(Of String)         ' greške
    Public Event TransactionCompleted As Action          ' kada stigne finalni frame
    Public Event Timeout As Action                       ' kartica nije ubačena na vreme

    Public Sub New(ip As String, port As Integer)
        _ip = ip
        _port = port
    End Sub

    Private Sub [RaiseEvent](evt As Action)
        evt?.Invoke()
    End Sub

    Private Sub [RaiseEvent](Of T)(evt As Action(Of T), arg As T)
        evt?.Invoke(arg)
    End Sub

    Public Function HexToAscii(hexInput As String) As String
        ' Mapiranje kontrolnih karaktera
        Dim controlMap As Dictionary(Of Byte, String) = New Dictionary(Of Byte, String)() From {
    {&H2, "<STX>"},
    {&H3, "<ETX>"},
    {&H1C, "<FS>"}
}

        ' Razdvajanje po crtici
        Dim parts = hexInput.Split("-"c)

        Dim result As StringBuilder = New StringBuilder()

        For Each part In parts
            Dim b = Convert.ToByte(part, 16)

            If controlMap.ContainsKey(b) Then
                ' kontrolni karakter -> tekst
                result.Append(controlMap(b))
            Else
                ' normalni ASCII (čak i 0x30, 0x41, itd.)
                result.Append(Microsoft.VisualBasic.ChrW(b))
            End If
        Next

        Return result.ToString()
    End Function

    Public Function HexToAsciiTest(hexInput As String) As String
        ' Mapiranje kontrolnih karaktera
        Dim controlMap As Dictionary(Of Byte, String) = New Dictionary(Of Byte, String)() From {
    {&H2, "<STX>"},
    {&H3, "<ETX>"},
    {&H1C, "<FS>"}
}

        ' Razdvajanje po crtici
        Dim parts = hexInput.Split(" "c)

        Dim result As StringBuilder = New StringBuilder()

        For Each part In parts
            Dim b = Convert.ToByte(part, 16)

            If controlMap.ContainsKey(b) Then
                ' kontrolni karakter -> tekst
                result.Append(controlMap(b))
            Else
                ' normalni ASCII (čak i 0x30, 0x41, itd.)
                result.Append(Microsoft.VisualBasic.ChrW(b))
            End If
        Next

        Return result.ToString()
    End Function

    Public Function EncodeMessage(input As String) As Byte()
        ' mapiranje oznaka
        Dim map As Dictionary(Of String, Byte) = New Dictionary(Of String, Byte)() From {
    {"<STX>", &H2},
    {"<ETX>", &H3},
    {"<FS>", &H1C}
}

        Dim bytes As List(Of Byte) = New List(Of Byte)()

        Dim i = 0
        While i < input.Length
            Dim matched = False

            For Each kv In map
                If input.Substring(i).StartsWith(kv.Key) Then
                    bytes.Add(kv.Value)
                    i += kv.Key.Length
                    matched = True
                    Exit For
                End If
            Next

            If Not matched Then
                ' običan ASCII karakter
                bytes.Add(Microsoft.VisualBasic.AscW(input(i)))
                i += 1
            End If
        End While

        ' --- LRC proces ---
        ' LRC = XOR svih bajtova izmedju STX i ETX (ne uključuje STX i ETX)

        Dim stxIndex = bytes.IndexOf(&H2)
        Dim etxIndex = bytes.LastIndexOf(&H3)

        If stxIndex = -1 OrElse etxIndex = -1 OrElse etxIndex <= stxIndex Then Throw New Exception("Poruka mora sadržati STX ... ETX blok.")

        Dim lrc As Byte = &H0
        For p = stxIndex To etxIndex
            lrc = lrc Xor bytes(p)
        Next

        ' dodaj LRC na kraj
        bytes.Add(lrc)

        Return bytes.ToArray()
    End Function

    Public Async Function SendAndReceiveAsync(payload As String) As Task(Of List(Of String))
        Dim cekanjePIN = False

        Using client As TcpClient = New TcpClient()
            Await client.ConnectAsync(_ip, _port)
            Dim stream As NetworkStream = client.GetStream()

            ' -----------------------
            ' 1) Pošalji komandu POS-u
            ' -----------------------
            Dim msg = EncodeMessage(payload)
            Await stream.WriteAsync(msg, 0, msg.Length)

            ' -----------------------
            ' 2) Čekaj ACK terminala
            ' -----------------------
            Dim ack As Integer = stream.ReadByte()
            If ack = &H15 Then
                [RaiseEvent](NakReceivedEvent)
                Return New List(Of String) From {
                    "NAK"
                }
            End If

            If ack = &H6 Then
                [RaiseEvent](AckReceivedEvent)
            Else
                [RaiseEvent](ErrorOccurredEvent, $"Neočekivan odgovor: {ack:X2}")
                Return New List(Of String) From {
                    $"Neočekivan odgovor: {ack:X2}"
                }
            End If

            ' -----------------------
            ' 3) Primaj poruke dok stizu
            ' -----------------------
            Dim responses As List(Of String) = New List(Of String)()

            While True
                ' čekamo STX maksimalno 10 sekundi
                Dim stx = Await Me.WaitForSTXAsync(stream, 10000)

                If stx = &HFF AndAlso cekanjePIN = False Then   ' timeout → nema više poruka
                    [RaiseEvent](TimeoutEvent)
                    'Exit While
                End If
                cekanjePIN = False

                ' -----------------------
                ' 4) Čitaj jedan frame
                ' -----------------------
                Dim frame = Me.ReadFrameAsync(stream, stx)
                responses.Add(frame)

                If frame.Contains("UNESI PIN") Then cekanjePIN = True

                ' -----------------------
                ' 5) Odgovori terminalu sa ACK
                ' -----------------------
                stream.WriteByte(&H6)

                If frame.Contains("<STX>1") Then Exit While ' ako je kraj transakcije
            End While

            Return responses
        End Using
    End Function

    Private Async Function WaitForSTXAsync(stream As NetworkStream, timeoutMs As Integer) As Task(Of Byte)
        Dim start = Date.Now

        While (Date.Now - start).TotalMilliseconds < timeoutMs
            If stream.DataAvailable Then
                Dim b As Integer = stream.ReadByte()
                If b = &H2 Then Return b
            End If

            Await Task.Delay(5)
        End While

        Return &HFF ' timeout
    End Function

    Private Function ReadFrameAsync(stream As NetworkStream, stx As Byte) As String
        Dim buffer As List(Of Byte) = New List(Of Byte)()
        buffer.Add(stx)

        Dim seenETX = False

        While True
            Dim b As Integer = stream.ReadByte()
            If b < 0 Then Exit While

            buffer.Add(b)

            If b = &H3 Then seenETX = True

            ' kada je ETX stigao → sledeći bajt je LRC → to je kraj poruke
            If seenETX AndAlso buffer.Count > 2 Then
                ' LRC primljen
                Exit While
            End If
        End While

        Dim raw As String = Encoding.ASCII.GetString(buffer.ToArray())
        Dim clean = ReplaceControlNames(raw)

        ' 🔥 OVDE POZIVAMO EVENT
        [RaiseEvent](FrameReceivedEvent, clean)

        ' Da li je finalna poruka?
        If clean.StartsWith("<STX>1") Then
            [RaiseEvent](TransactionCompletedEvent)
        End If

        Return clean
    End Function

    Private Function ReplaceControlNames(raw As String) As String
        Return raw.Replace(ChrW(2), "<STX>").Replace(ChrW(3), "<ETX>").Replace(ChrW(28), "<FS>")
    End Function

End Class


Imports System.Text.RegularExpressions
Imports System.Windows.Media.Animation
Imports System.Windows.Threading

Public Class winPOS
    'Dim _ecr As IngenicoEcrClient
    Private _ecr As New IngenicoEcrClient(IPAdresaPOS, PortPOS)
    'Private _onFinalResponseHandler As EcrTcpClient.OnFinalResponseEventHandler
    Private _timer As New DispatcherTimer
    Private _viewModel As MainViewModel

    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        '_timer.Interval = TimeSpan.FromSeconds(1)
        'AddHandler _timer.Tick, AddressOf _timer_Tick
        _viewModel = New MainViewModel()
        imgStatus.Source = Nothing

        '_viewModel.ConnectCommand.Execute(Nothing)

        _ecr = New IngenicoEcrClient(IPAdresaPOS, PortPOS)

        AddHandler _ecr.AckReceived, AddressOf Ecr_AckReceived
        AddHandler _ecr.NakReceived, AddressOf Ecr_NakReceived
        AddHandler _ecr.Timeout, AddressOf Ecr_Timeout
        AddHandler _ecr.ErrorOccurred, AddressOf Ecr_ErrorOccurred
        AddHandler _ecr.TransactionCompleted, AddressOf Ecr_TransactionCompleted
        AddHandler _ecr.FrameReceived, AddressOf Ecr_FrameReceived

        imgStatus.Source = Nothing
        KarticaStatus = "ODBIJENO"

        Dim cmd As String = "<STX><STX>000000000001100<FS>" & (KarticaIznos * 100).ToString & "<FS><FS>+0<FS>941<FS><FS><FS><FS><FS><FS><FS><FS><FS><FS><FS>00<FS><FS><FS><FS><FS><FS><FS><FS><ETX>"
        If POSStampaSlip = False Then
            cmd = "<STX><STX>000000000001000<FS>" & (KarticaIznos * 100).ToString & "<FS><FS>+0<FS>941<FS><FS><FS><FS><FS><FS><FS><FS><FS><FS><FS>00<FS><FS><FS><FS><FS><FS><FS><FS><ETX>"
        End If
        Await _ecr.SendAndReceiveAsync(cmd)

        'Await _ecr.ConnectAsync(IPAdresaPOS, PortPOS)


        'AddHandler _ecr.OnIntermediateStatus,
        'Sub(status)
        '    Dispatcher.Invoke(Sub()
        '                          imgStatus.Source = Nothing
        '                          Select Case status
        '                              Case "cardAwaiting"
        '                                  lblStatus.Content = Recnik.DajRec("Prinesite ili ubacite karticu", Kineski) & vbCrLf
        '                              Case "transactionStarted"
        '                                  lblStatus.Content = Recnik.DajRec("Transakcija započeta", Kineski) & vbCrLf
        '                              Case "cardProcessing"
        '                                  lblStatus.Content = Recnik.DajRec("Kartica u obradi", Kineski) & vbCrLf
        '                              Case "printing"
        '                                  lblStatus.Content = Recnik.DajRec("Štampanje", Kineski) & vbCrLf
        '                              Case "pinEntry"
        '                                  lblStatus.Content = Recnik.DajRec("Unos PIN-a", Kineski) & vbCrLf
        '                              Case "hostCommunication"
        '                                  lblStatus.Content = Recnik.DajRec("Komunikacija sa hostom", Kineski) & vbCrLf
        '                              Case "processing"
        '                                  lblStatus.Content = Recnik.DajRec("Obrada...", Kineski) & vbCrLf
        '                              Case "cardRemove"
        '                                  lblStatus.Content = Recnik.DajRec("Uklonite karticu", Kineski) & vbCrLf
        '                          End Select
        '                          'cardAwaiting
        '                          'transactionStarted
        '                          'cardProcessing
        '                          'printing
        '                          'pinEntry
        '                          'hostCommunication
        '                          'processing
        '                          'cardRemove
        '                          'lblStatus.Content = ("STATUS: " & status & vbCrLf)
        '                      End Sub)
        'End Sub

        '_onFinalResponseHandler =
        '    Sub(resp)
        '        Dispatcher.Invoke(Sub()
        '                              Select Case resp.response.financial.result.code
        '                                  Case "Prekinuto"
        '                                      KarticaStatus = "PREKINUTO"
        '                                      imgStatus.Source = New BitmapImage(New Uri("pack://application:,,,/Fox_Kasa_WPF;component/icons/prekinuto32.png"))
        '                                      lblStatus.Content = Recnik.DajRec("Transakcija prekinuta", Kineski) & vbCrLf
        '                                  Case "Odobreno", "Approved"
        '                                      KarticaStatus = "OK"
        '                                      imgStatus.Source = New BitmapImage(New Uri("pack://application:,,,/Fox_Kasa_WPF;component/icons/odobreno32.png"))
        '                                      lblStatus.Content = Recnik.DajRec("Odobreno", Kineski) & vbCrLf
        '                                  Case "Kartica odbila", "Failed"
        '                                      KarticaStatus = "ODBIJENO"
        '                                      imgStatus.Source = New BitmapImage(New Uri("pack://application:,,,/Fox_Kasa_WPF;component/icons/odbijeno32.png"))
        '                                      lblStatus.Content = Recnik.DajRec("Kartica odbijena", Kineski) & vbCrLf
        '                              End Select
        '                              'lblStatus.Content = ("FINAL: " & resp.response.financial.result.message & vbCrLf)
        '                              'Prekinuto
        '                              'Kartica odbila
        '                              'Odobreno
        '                              '_timer.Start()
        '                          End Sub)
        '    End Sub

        'AddHandler _ecr.OnFinalResponse, _onFinalResponseHandler

        'Dim sJson As EcrRequestRoot = New EcrRequestRoot

        'sJson.header = New Header With {.length = 0, .hash = "", .version = "02"}
        'sJson.request = New Request With {
        '    .financial = New Financial With {
        '        .transaction = "sale",
        '        .useIntermediateMessages = True,
        '        .id = New Id With {.ecr = "000003"},
        '        .amounts = New Amounts With {.base = KarticaIznos, .currencyCode = "RSD"},
        '        .options = New Options With {.language = "sr", .print = POSStampaSlip}
        '    }
        '}

        'Await _ecr.SendAsync(sJson)
        '_ecr.Disconnect()

    End Sub

    Private Sub Window_Closed(sender As Object, e As EventArgs)
        '_ecr.Disconnect()
        '_viewModel.DisconnectCommand.Execute(Nothing)
    End Sub

#Region "POS EVENTS"
    Private Sub Ecr_AckReceived()

    End Sub

    Private Sub Ecr_NakReceived()
    End Sub

    Private Sub Ecr_Timeout()
        lblMsg.Content = Recnik.DajRec("Kartica nije očitana na vreme.", Kineski)
        lblStatus.Content = Recnik.DajRec("PONIŠTITE NA UREĐAJU", Kineski)
    End Sub

    Private Sub Ecr_ErrorOccurred(ErrorMessage As String)

    End Sub

    Private Sub Ecr_TransactionCompleted()

    End Sub

    Private Async Sub Ecr_FrameReceived(Frame As String)
        If Frame.Contains("ODOBRENO") Then
            lblMsg.Content = Recnik.DajRec("Transakcija odobrena.", Kineski)
            lblStatus.Content = Recnik.DajRec("ODOBRENO", Kineski)
            KarticaStatus = "OK"
            imgStatus.Source = New BitmapImage(New Uri("pack://application:,,,/Fox_Kasa_WPF;component/icons/odobreno32.png"))

            'Dim sep() As Char = {"<"c, "F"c, "S"c, ">"c}
            'Dim delovi() = Frame.Split(sep)

            'Dim ime = delovi(32)

            Await Task.Delay(500)
            Await FadeOutWindow(Me, 500)
            Close()
        ElseIf Frame.Contains("ODBIJENO") Then
            lblMsg.Content = Recnik.DajRec("Transakcija odbijena.", Kineski)
            lblStatus.Content = Recnik.DajRec("ODBIJENO", Kineski)
            imgStatus.Source = New BitmapImage(New Uri("pack://application:,,,/Fox_Kasa_WPF;component/icons/odbijeno32.png"))
            Await Task.Delay(500)
            Await FadeOutWindow(Me, 500)
            Close()
        Else
            lblMsg.Content = Recnik.DajRec(ExtractPOSMessage(Frame), Kineski)
            imgStatus.Source = Nothing
        End If
    End Sub

    Public Function ExtractPOSMessage(frame As String) As String
        Dim match = Regex.Match(frame, "<STX>(.*?)<ETX>")
        If Not match.Success Then Return ""

        Dim content As String = match.Groups(1).Value

        ' Uklanja prvih 8 bajtova (npr. "20000000")
        Return If(content.Length > 8, content.Substring(8), content)
    End Function

    Private Async Function FadeOutWindow(win As Window, duration As Integer) As Task
        Dim sb As New System.Windows.Media.Animation.Storyboard()
        Dim da As New System.Windows.Media.Animation.DoubleAnimation()

        da.From = 1
        da.To = 0
        da.Duration = New Duration(TimeSpan.FromMilliseconds(duration))

        Storyboard.SetTarget(da, win)
        Storyboard.SetTargetProperty(da, New PropertyPath(Window.OpacityProperty))

        sb.Children.Add(da)
        sb.Begin()

        Await Task.Delay(duration)
    End Function

#End Region

    Private Sub _timer_Tick(sender As System.Object, e As System.Windows.RoutedEventArgs)
        _timer.Stop()
        Close()
    End Sub

End Class

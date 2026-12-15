Public Class winPodesavanja
    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        chkLocalHost.IsChecked = LocalHost
        TxtIPLocalServer.Text = KonekcijaAPI
        TxtIPWebServer.Text = KonekcijaWeb

        lstPort.Items.Clear()
        For n = 0 To My.Computer.Ports.SerialPortNames.Count - 1
            lstPort.Items.Add(My.Computer.Ports.SerialPortNames(n))
        Next

        lstPort.SelectedItem = DisplayPort

        SetProdavnice = Await DajSetovanja()
        lblProdavnica.Content = SetProdavnice.NazivProdavnice
        TxtKasa.Focus()
    End Sub

    Private Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        LocalHost = chkLocalHost.IsChecked
        KonekcijaAPI = TxtIPLocalServer.Text.Trim()
        KonekcijaWeb = TxtIPWebServer.Text.Trim()

        If lstPort.Items.Count > 0 Then
            If lstPort.SelectedIndex >= 0 Then
                DisplayPort = If(lstPort.SelectedItem IsNot Nothing, lstPort.SelectedItem.ToString(), "")
                SaveSetting(My.Application.Info.Title, "Settings", "DisplayPort", DisplayPort)
            End If
        End If

        If PrvaPrijava Then
            If TxtKasa.Text = "" Then
                MsgBox(Recnik.DajRec("Morate uneti naziv kase", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Informacija", Kineski))
                Exit Sub
            End If
            Dim kase As List(Of Kasa) = Await DajSifarnikKasaAsync()
            If kase.Where(Function(x) x.Naziv = TxtKasa.Text).ToList.Count > 0 Then
                MsgBox(Recnik.DajRec("Kasa sa tim imenom vec postoji", Kineski), MsgBoxStyle.Information, Recnik.DajRec("Informacija", Kineski))
            Else
                Try
                    Dim k1 As New Kasa
                    k1.Prodavnica = PrijavljenaProdavnica
                    k1.Naziv = TxtKasa.Text
                    k1.Lozinka = TxtLozinka.Text
                    Dim r1 As Response = Await SnimiKasu(k1, True)
                    MsgBox("Resp: " & r1.Message)
                    PrijavljenaKasa = TxtKasa.Text
                    PrijavljenaKasaSifra = r1.Message
                    PrijavljenaKasaLozinka = TxtLozinka.Text

                    SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaSifra", PrijavljenaKasaSifra)
                    SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", PrijavljenaProdavnica)
                    SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasa", PrijavljenaKasa)
                    SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaLozinka", TxtLozinka.Text)
                    PrvaPrijava = False
                    Me.DialogResult = True
                    Close()
                Catch ex As Exception
                    MsgBox("Exeption: " & ex.Message)
                End Try
            End If
        End If

    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        Me.DialogResult = False
        Close()
    End Sub

    Private Sub TxtLozinka_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            cmdOK_Click(sender, e)
        End If
    End Sub

    Private Sub TxtKasa_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            TxtLozinka.Focus()
        End If
    End Sub

    Private Async Sub CmdRefresh_Click(sender As Object, e As RoutedEventArgs)
        KonekcijaAPI = TxtIPLocalServer.Text.Trim()
        SetProdavnice = Await DajSetovanja(True)
        lblProdavnica.Content = SetProdavnice.NazivProdavnice
        PrijavljenaProdavnica = SetProdavnice.Prodavnica
    End Sub
End Class

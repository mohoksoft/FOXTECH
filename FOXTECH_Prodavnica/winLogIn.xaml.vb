Imports System.Reflection
Imports FOXTECH_Prodavnica.UpdateApp

Public Class winLogIn
    Private ApiBaseUrl As String = KonekcijaAPI
    Private Const AppName As String = "FOXTECH_Prodavnica"
    Private _updateService As UpdateService = New UpdateService(ApiBaseUrl, AppName)

    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        KonekcijaAPI = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://192.168.10.195:7036/MPLocal")
        KonekcijaWeb = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", "http://185.190.153.249:7270/Maloprodaja")
        Kineski = GetSetting(My.Application.Info.Title, "Settings", "Kineski", False)
        UserName = GetSetting(My.Application.Info.Title, "Settings", "UserName", "admin")
        Password = GetSetting(My.Application.Info.Title, "Settings", "Password", "admin")
        PrijavljenaProdavnica = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", 1)
        ValutaZaNalepnicu = GetSetting(My.Application.Info.Title, "Settings", "ValutaZaNalepnicu", "RSD")
        LozinkaPromet = GetSetting(My.Application.Info.Title, "Settings", "LozinkaPromet", "123")
        EMailZaPromet = GetSetting(My.Application.Info.Title, "Settings", "EMailZaPromet", "")
        EMailZaKnjigovodju = GetSetting(My.Application.Info.Title, "Settings", "EMailZaKnjigovodju", "")
        TerminZaPromet = GetSetting(My.Application.Info.Title, "Settings", "TerminZaPromet", "")
        HelpSQL = GetSetting(My.Application.Info.Title, "Settings", "HelpSQL", False)

        Await CheckForUpdatesAsync()

        Await Recnik.DajRecnikAsync()
        Prevedi()
        lblWait.Visibility = Visibility.Collapsed
    End Sub

    Private Sub Window_Closing(sender As Object, e As ComponentModel.CancelEventArgs)
        Dim mWin As New MainWindow
        mWin.Show()
    End Sub

    Private Sub cmdSrpski_Click(sender As Object, e As RoutedEventArgs)
        Kineski = False
        Prevedi()
    End Sub

    Private Sub cmdKineski_Click(sender As Object, e As RoutedEventArgs)
        Kineski = True
        Prevedi()
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        SaveSetting(My.Application.Info.Title, "Settings", "Kineski", Kineski)
        Close()
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        End
    End Sub

    Sub Prevedi()
        lblLogin.Text = Recnik.DajRec("LogIn", Kineski)
        lblUName.Text = Recnik.DajRec("Korisničko ime", Kineski)
        lblPass.Text = Recnik.DajRec("Lozinka", Kineski)
        lblWait.Content = Recnik.DajRec("Sačekajte...", Kineski)
    End Sub

#Region "Update APplication"
    Private Async Function CheckForUpdatesAsync() As Task

        ApiBaseUrl = "http://185.190.153.249:7270/Maloprodaja/api" 'GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://185.190.153.249:7270/Maloprodaja/api")
        _updateService = New UpdateService(ApiBaseUrl, AppName)
        Try
            Dim version As Version = Assembly.GetExecutingAssembly().GetName().Version
            UpdateResult = Await _updateService.CheckForUpdatesAsync(version)

            If UpdateResult.UpdateAvailable Then
                ' Show update dialog
                Dim dialog = New winUpdate()
                If dialog.ShowDialog() = True Then
                    ' User accepted the update
                    Dim progressDialog = New winProgress()
                    progressDialog.Show()

                    Dim progress = New Progress(Of Double)(Sub(p) progressDialog.ProgressValue = p)
                    Try
                        '_updateService.DownloadReleaseNotes("ftp_user", "Dimitrije32!", AppName)
                        Dim success = Await _updateService.DownloadAndApplyUpdateAsync(UpdateResult, progress)

                        If success Then
                            progressDialog.Close()
                            MessageBox.Show(Recnik.DajRec("Nova verzija instalisana. Restartujte aplikaciju.", Kineski))
                            'App.Current.Shutdown();
                        End If
                    Catch ex As Exception
                        progressDialog.Close()
                        MessageBox.Show(Recnik.DajRec("Greška", Kineski) & ": " & ex.Message)
                        Debug.WriteLine(Recnik.DajRec($"Greska prilikom instalacije nove verzije: {ex.Message}", Kineski))
                    End Try
                ElseIf UpdateResult.IsMandatory Then
                    MessageBox.Show(Recnik.DajRec("Ovo azuriranje je obavezno. Aplikacija ce se zatvoriti.", Kineski))
                    End
                End If
            End If
        Catch ex As Exception
            ' Log error but don't prevent app from running
            Debug.WriteLine(Recnik.DajRec($"Provera nove verzije nije uspela: {ex.Message}", Kineski))
        End Try

        'Dim login = New FrmLogIn()
        ''If login.ShowDialog() = DialogResult.OK Then
        '    ' If login successful, show main form
        '    Dim main = New FrmLogIn()
        '    main.Show()
        'Else
        '    End ' Exit app if login failed
        'End If

    End Function

#End Region
End Class

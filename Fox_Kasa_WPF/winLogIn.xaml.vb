Imports System.Data.SqlClient
Imports System.IO
Imports System.Reflection
Imports Fox_Kasa_WPF.UpdateApp

Public Class winLogIn
    'Private ApiBaseUrl As String = KonekcijaAPI
    'Private Const AppName As String = "Fox_Kasa_WPF"
    'Private _updateService As UpdateService = New UpdateService(ApiBaseUrl, AppName)

    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        KonekcijaAPI = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://192.168.1.11:7040/MPLocal")
        KonekcijaWeb = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", "http://185.190.153.249:7270/Maloprodaja")
        LocalHost = GetSetting(My.Application.Info.Title, "Settings", "LocalHost", False)

        PrijavljenaProdavnica = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", 1)
        PrijavljenaKasaSifra = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaSifra", 0)
        PrijavljenaKasa = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasa", "")
        LozinkaSumaNefiskalizovani = GetSetting(My.Application.Info.Title, "Settings", "LozinkaSumaNefiskalizovani", "")
        Kineski = GetSetting(My.Application.Info.Title, "Settings", "Kineski", False)
        PrijavljenaKasaLozinka = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaLozinka", "")
        DisplayPort = GetSetting(My.Application.Info.Title, "Settings", "DisplayPort", "COM1")

        LogovanjeKasira = GetSetting(My.Application.Info.Title, "Settings", "LogovanjeKasira", False)

        'Await CheckForUpdatesAsync()

        connString = $"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Database=FOXTECH_MP;MultipleActiveResultSets=true"

        Veza = New SqlConnection
        Veza.ConnectionString = connString

        If PrijavljenaKasaSifra = 0 Or PrijavljenaKasa = "" Then
            PrvaPrijava = True
            SetProdavnice = Await DajSetovanja(True)
            txtProdavnica.Text = SetProdavnice.NazivProdavnice
            PrijavljenaProdavnica = SetProdavnice.Prodavnica
            Dim winP As New winPodesavanja
            Dim result As Boolean? = winP.ShowDialog()
            If result = True Then
                SnimiSetovanja(SetProdavnice)
                txtProdavnica.Text = SetProdavnice.NazivProdavnice
                txtKasa.Text = PrijavljenaKasa
                txtLozinka.Text = PrijavljenaKasaLozinka
                txtLozinka.Focus()
            End If
        Else
            cmdOK.Focus()
        End If


        Recnik.DajRecnikAsync()

        SetProdavnice = Await DajSetovanja()
        txtProdavnica.Text = SetProdavnice.NazivProdavnice

        txtKasa.Text = PrijavljenaKasa
        txtLozinka.Text = PrijavljenaKasaLozinka

        If LogovanjeKasira Then
            lblLozinkaKasira.Visibility = Visibility.Visible
            borderLozinkaKasira.Visibility = Visibility.Visible
            txtLozinkaKasira.Focus()
        End If

        IzborJezika()
        Prevod()
        lblWait.Visibility = Visibility.Collapsed
    End Sub

    Private Sub Window_Closing(sender As Object, e As ComponentModel.CancelEventArgs)
        SaveSetting(My.Application.Info.Title, "Settings", "Kineski", Kineski)

        SaveSetting(My.Application.Info.Title, "Settings", "LocalHost", LocalHost)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", KonekcijaWeb)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", KonekcijaAPI)

        SaveSetting(My.Application.Info.Title, "Settings", "DisplayPort", DisplayPort)
        SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", PrijavljenaProdavnica)
        SaveSetting(My.Application.Info.Title, "Settings", "LozinkaSumaNefiskalizovani", LozinkaSumaNefiskalizovani)

        SaveSetting(My.Application.Info.Title, "Settings", "LogovanjeKasira", LogovanjeKasira)

        Dim source = PresentationSource.FromVisual(Me)
        Dim dpiX As Double = 96.0 * source.CompositionTarget.TransformToDevice.M11
        Dim dpiY As Double = 96.0 * source.CompositionTarget.TransformToDevice.M22

        Application.ApiSender.Konekcija = KonekcijaAPI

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

    Private Sub txtLozinkaKasira_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            cmdOK_Click(sender, e)
        End If
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If txtLozinka.Text = "admin" Then
            Dim winP As New winPodesavanja
            Dim result As Boolean? = winP.ShowDialog()
            txtLozinka.Text = ""
        Else
            If PrijavljenaKasaLozinka <> txtLozinka.Text Then
                MessageBox.Show(Recnik.DajRec("Lozinka nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
                txtLozinka.SelectAll()
            Else
                If LogovanjeKasira Then
                    Dim kasir As Kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password)
                    If kasir.Ime Is Nothing Then
                        MessageBox.Show(Recnik.DajRec("Lozinka kasira nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
                        txtLozinkaKasira.Focus()
                        txtLozinkaKasira.SelectAll()
                    Else
                        PrijavljeniKasirSifra = kasir.Sifra
                        PrijavljeniKasirIme = kasir.Ime
                        PrijavljeniKasirLozinka = kasir.Lozinka
                        Close()
                    End If
                Else
                    Close()
                End If
            End If



        End If
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        End
    End Sub

    Sub Prevedi()

        lblProdavnica.Text = Recnik.DajRec("Prodavnica", Kineski)
        lblKasa.Text = Recnik.DajRec("Kasa", Kineski)
        lblLozinka.Text = Recnik.DajRec("Lozinka", Kineski)

    End Sub

    Sub IzborJezika()

        'If Kineski Then
        '    imgSrpski.Source = My.Resources.SERBIA_active
        '    cmdSrpski.SlikaAktivan = My.Resources.SERBIA_active
        '    cmdSrpski.SlikaNeaktivan = My.Resources.SERBIA

        '    cmdKineski.BackgroundImage = My.Resources.CHINA
        '    cmdKineski.SlikaAktivan = My.Resources.CHINA
        '    cmdKineski.SlikaNeaktivan = My.Resources.CHINA_active
        'Else
        '    cmdSrpski.BackgroundImage = My.Resources.SERBIA
        '    cmdSrpski.SlikaAktivan = My.Resources.SERBIA
        '    cmdSrpski.SlikaNeaktivan = My.Resources.SERBIA_active

        '    cmdKineski.BackgroundImage = My.Resources.CHINA_active
        '    cmdKineski.SlikaAktivan = My.Resources.CHINA_active
        '    cmdKineski.SlikaNeaktivan = My.Resources.CHINA
        'End If

    End Sub

    Sub Prevod()

        lblProdavnica.Text = Recnik.DajRec("Prodavnica", Kineski)
        lblKasa.Text = Recnik.DajRec("Kasa", Kineski)
        lblLozinka.Text = Recnik.DajRec("Lozinka", Kineski)

    End Sub


#Region "Update APplication"
    'Private Async Function CheckForUpdatesAsync() As Task

    '    ApiBaseUrl = "http://185.190.153.249:7270/Maloprodaja/api" 'GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://185.190.153.249:7270/Maloprodaja/api")
    '    _updateService = New UpdateService(ApiBaseUrl, AppName)
    '    Try
    '        Dim version As Version = Assembly.GetExecutingAssembly().GetName().Version
    '        UpdateResult = Await _updateService.CheckForUpdatesAsync(version)

    '        If UpdateResult.UpdateAvailable Then

    '            ' Show update dialog
    '            Dim dialog = New winUpdate()
    '            If dialog.ShowDialog() = True Then
    '                If File.Exists("Update_Agent.exe") = False Then
    '                    _updateService.DownloadFile("ftp_user", "Dimitrije32!", "Update_Agent.exe")
    '                End If

    '                Dim startInfo = New ProcessStartInfo With {
    '                                                            .FileName = "Update_Agent.exe",
    '                                                            .UseShellExecute = True,
    '                                                            .Arguments = "--updated" ' Optional flag to handle post-update
    '                                                          }

    '                ' Step 4: Start update_agent
    '                Process.Start(startInfo)


    '                ' User accepted the update
    '                'Dim progressDialog = New winProgress()
    '                'progressDialog.Show()

    '                'Dim progress = New Progress(Of Double)(Sub(p) progressDialog.ProgressValue = p)
    '                'Try
    '                '    '_updateService.DownloadReleaseNotes("ftp_user", "Dimitrije32!", AppName)
    '                '    Dim success = Await _updateService.DownloadAndApplyUpdateAsync(UpdateResult, progress)

    '                '    If success Then
    '                '        progressDialog.Close()
    '                '        MessageBox.Show(Recnik.DajRec("Nova verzija instalisana. Restartujte aplikaciju.", Kineski))
    '                '        'App.Current.Shutdown();
    '                '    End If
    '                'Catch ex As Exception
    '                '    progressDialog.Close()
    '                '    MessageBox.Show(Recnik.DajRec($"Greska: {ex.Message}", Kineski))
    '                '    Debug.WriteLine(Recnik.DajRec($"Greska prilikom instalacije nove verzije: {ex.Message}", Kineski))
    '                'End Try
    '            ElseIf UpdateResult.IsMandatory Then
    '                MessageBox.Show(Recnik.DajRec("Ovo azuriranje je obavezno. Aplikacija ce se zatvoriti.", Kineski))
    '                End
    '            End If
    '        End If
    '    Catch ex As Exception
    '        ' Log error but don't prevent app from running
    '        Debug.WriteLine(Recnik.DajRec($"Provera nove verzije nije uspela: {ex.Message}", Kineski))
    '    End Try

    '    'Dim login = New FrmLogIn()
    '    ''If login.ShowDialog() = DialogResult.OK Then
    '    '    ' If login successful, show main form
    '    '    Dim main = New FrmLogIn()
    '    '    main.Show()
    '    'Else
    '    '    End ' Exit app if login failed
    '    'End If

    'End Function

#End Region


End Class

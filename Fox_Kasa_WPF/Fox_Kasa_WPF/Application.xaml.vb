Imports System.Data
Imports System.Threading.Tasks
Imports System.Windows.Interop
Imports System.Windows.Threading
Imports PdfSharp.Fonts

Class Application


    ' Application-level events, such as Startup, Exit, and DispatcherUnhandledException
    ' can be handled in this file.
    Public Shared ApiSender As ApiBackgroundSender

    ' Globalna obrada gresaka: do sada je svaki neuhvacen izuzetak gasio kasu bez traga u logu.
    ' Kasir ne dobija poruku o gresci - sve ide u log (folder LOG), koji pregleda podrska.

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        ' Prijava pre svega ostalog, da bi i greske pri pokretanju bile upisane
        AddHandler Me.DispatcherUnhandledException, AddressOf App_DispatcherUnhandledException
        AddHandler TaskScheduler.UnobservedTaskException, AddressOf TaskScheduler_UnobservedTaskException
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf CurrentDomain_UnhandledException

        ' Prvi red dana u logu (pravi i folder LOG): verzija programa i racunar, da se u logu korisnika vidi sta je pokrenuto
        Try
            Log($"=== Kasa pokrenuta, verzija {Reflection.Assembly.GetExecutingAssembly().GetName().Version}, racunar {Environment.MachineName}")
        Catch
        End Try
        ' Logovi stariji od 90 dana se brisu u pozadini (ne usporava pokretanje)
        Task.Run(Sub() ObrisiStareLogove(90))

        MyBase.OnStartup(e)
        RenderOptions.ProcessRenderMode = RenderMode.Default

        GlobalFontSettings.UseWindowsFontsUnderWsl2 = True
        GlobalFontSettings.FontResolver = New CustomFontResolver()

        ApiSender = New ApiBackgroundSender()
        ApiSender.Start()
    End Sub

    Protected Overrides Sub OnExit(e As ExitEventArgs)
        If ApiSender IsNot Nothing Then ApiSender.Stop()
        Try
            Log("=== Kasa zatvorena")
        Catch
        End Try
        MyBase.OnExit(e)
    End Sub

#Region "Globalna obrada gresaka"

    ' Greske na UI niti (klikovi, tasteri, Window_Loaded, Async Sub na UI niti).
    ' Kasa nastavlja da radi: kasir ne dobija poruku, detalji idu samo u log (LOG\log_yyyyMMdd.txt).
    Private Sub App_DispatcherUnhandledException(sender As Object, e As DispatcherUnhandledExceptionEventArgs)
        UpisiGresku("Neobradjena greska (UI)", e.Exception)

        ' Operacija koja je pukla mogla je da ostavi globalnu konekciju otvorenu - tada bi svaka
        ' sledeca funkcija koja radi Veza.Open() pucala sa "The connection was not closed".
        ZatvoriGlobalnuKonekciju()

        ' operacija je mogla da pukne dok je kursor bio "pescani sat"
        Try
            Mouse.OverrideCursor = Nothing
        Catch
        End Try
        e.Handled = True
    End Sub

    ' Greske iz Task-ova koje niko nije sacekao (npr. pozadinske petlje). Ne gase program,
    ' ali bez ovoga se nikad ne bi videle.
    Private Sub TaskScheduler_UnobservedTaskException(sender As Object, e As UnobservedTaskExceptionEventArgs)
        UpisiGresku("Neobradjena greska (Task)", e.Exception)
        e.SetObserved()
    End Sub

    ' Greske na pozadinskim nitima (npr. Async Sub pokrenut van UI niti). .NET Framework u tom
    ' slucaju uvek gasi program - ovde se greska bar upisuje u log pre gasenja.
    Private Sub CurrentDomain_UnhandledException(sender As Object, e As UnhandledExceptionEventArgs)
        Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
        If ex IsNot Nothing Then
            UpisiGresku("Neobradjena greska (pozadinska nit)" & If(e.IsTerminating, " - program se gasi", ""), ex)
        Else
            Log("Neobradjena greska (pozadinska nit): " & Convert.ToString(e.ExceptionObject))
        End If
    End Sub

    Private Shared Sub UpisiGresku(naslov As String, ex As Exception)
        Try
            Dim kasa As String = ""
            Try
                kasa = $" [Prodavnica {PrijavljenaProdavnica}, Kasa {PrijavljenaKasaSifra}, Kasir {PrijavljeniKasirSifra}]"
            Catch
            End Try
            ' ex.ToString() sadrzi tip, poruku, unutrasnje greske i stack trace (fajl/linija u Debug buildu)
            Log(naslov & kasa & vbCrLf & ex.ToString())
        Catch
            ' logovanje ne sme da izazove novu gresku
        End Try
    End Sub

    Private Shared Sub ZatvoriGlobalnuKonekciju()
        Try
            If Veza IsNot Nothing AndAlso Veza.State <> ConnectionState.Closed Then Veza.Close()
        Catch ex As Exception
            Log("Zatvaranje konekcije posle greske: " & ex.Message)
        End Try
    End Sub

#End Region

End Class

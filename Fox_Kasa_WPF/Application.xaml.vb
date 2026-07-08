Imports System.Windows.Interop
Imports PdfSharp.Fonts

Class Application


    ' Application-level events, such as Startup, Exit, and DispatcherUnhandledException
    ' can be handled in this file.
    Public Shared ApiSender As ApiBackgroundSender

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        MyBase.OnStartup(e)
        RenderOptions.ProcessRenderMode = RenderMode.Default

        GlobalFontSettings.UseWindowsFontsUnderWsl2 = True
        GlobalFontSettings.FontResolver = New CustomFontResolver()

        ApiSender = New ApiBackgroundSender()
        ApiSender.Start()
    End Sub

    Protected Overrides Sub OnExit(e As ExitEventArgs)
        ApiSender.Stop()
        MyBase.OnExit(e)
    End Sub

End Class

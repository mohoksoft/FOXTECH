Imports System.Windows.Threading

Class Application

    ' Application-level events, such as Startup, Exit, and DispatcherUnhandledException
    ' can be handled in this file.
    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        AddHandler DispatcherUnhandledException, AddressOf OnUnhandledException
        MyBase.OnStartup(e)
    End Sub

    Private Sub OnUnhandledException(sender As Object, e As DispatcherUnhandledExceptionEventArgs)
        MessageBox.Show(e.Exception.ToString(), "ERROR")
        e.Handled = True
    End Sub
End Class

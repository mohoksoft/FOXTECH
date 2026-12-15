'Prozor za unos lozinke sa skrivenim unosom (***) - zamena za InputBox koji prikazuje lozinku
Public Class winLozinka

    'uneta lozinka; prazno ako je korisnik odustao
    Public Property Lozinka As String = ""

    Private ReadOnly _naslov As String

    Public Sub New(Optional naslov As String = "")
        InitializeComponent()
        _naslov = naslov
    End Sub

    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        If _naslov <> "" Then lblNaslov.Text = _naslov
        lblLozinka.Text = Recnik.DajRec("Lozinka:", Kineski)
        cmdOdustani.Content = Recnik.DajRec("Odustani", Kineski)
        txtLozinka.Focus()
    End Sub

    Private Sub Window_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True
            cmdOK_Click(sender, e)
        ElseIf e.Key = Key.Escape Then
            e.Handled = True
            cmdOdustani_Click(sender, e)
        End If
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        Lozinka = txtLozinka.Password
        DialogResult = True
    End Sub

    Private Sub cmdOdustani_Click(sender As Object, e As RoutedEventArgs)
        Lozinka = ""
        DialogResult = False
    End Sub

End Class

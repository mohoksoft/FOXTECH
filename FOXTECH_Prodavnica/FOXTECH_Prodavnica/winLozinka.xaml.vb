' Prozor za unos lozinke (maskiran unos ***) - izgled kao winLogIn.
' Koriscenje: winLozinka.Proveri(owner, naslov, poruka, ispravnaLozinka) -> True ako je lozinka tacna.
Public Class winLozinka

    Private _ispravna As String = ""

    Public Shared Function Proveri(owner As Window, naslov As String, poruka As String, ispravnaLozinka As String) As Boolean
        Dim w As New winLozinka()
        w.Owner = owner
        w._ispravna = If(ispravnaLozinka, "")
        w.lblNaslov.Text = naslov
        w.lblPoruka.Text = poruka
        Dim r = w.ShowDialog()
        Return r.HasValue AndAlso r.Value
    End Function

    Private Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        txtLozinka.Focus()
    End Sub

    Private Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If txtLozinka.Password = "" Then
            txtLozinka.Focus()
            Exit Sub
        End If
        If txtLozinka.Password = _ispravna Then
            DialogResult = True
        Else
            lblGreska.Text = Recnik.DajRec("Pogrešna lozinka!", Kineski)
            txtLozinka.Clear()
            txtLozinka.Focus()
        End If
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        DialogResult = False
    End Sub

    Private Sub txtLozinka_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            e.Handled = True
            cmdOK_Click(sender, e)
        ElseIf e.Key = Key.Escape Then
            e.Handled = True
            DialogResult = False
        End If
    End Sub

    Private Sub txtLozinka_PasswordChanged(sender As Object, e As RoutedEventArgs)
        If txtLozinka.Password <> "" Then lblGreska.Text = ""
    End Sub

    Private Sub Border_MouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        ' Prozor bez okvira - omoguci pomeranje misem
        If e.ButtonState = MouseButtonState.Pressed Then DragMove()
    End Sub

End Class

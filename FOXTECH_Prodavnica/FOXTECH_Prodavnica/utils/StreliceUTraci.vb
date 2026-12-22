' Kretanje izmedju polja gornje trake (sPanel / tbPanel) strelicama levo i desno - za sve module,
' jer svi moduli prave svoja polja u istoj traci. Povezuje se jednom, u MainWindow.Window_Loaded.
'
' - polja: tekst polja, datumi, padajuce liste i kvacice koja se trenutno vide i mogu da se menjaju
'   (polja samo za prikaz se preskacu)
' - redosled: kako se vide na ekranu - po redovima odozgo, u redu sleva nadesno
' - u tekst polju strelica i dalje pomera kursor kroz tekst; na sledece polje prelazi tek kad je kursor
'   na kraju (desno) / pocetku (levo) teksta, ili kad je ceo tekst izabran
' - u polju u koje se predje ceo tekst je izabran: kucanje ga zamenjuje, a sledeca strelica ide dalje
'   (za izmenu kraja teksta: End ili klik misem)
Public Class StreliceUTraci
    Private Const VisinaReda As Double = 20   ' polja cija se gornja ivica razlikuje manje od ovoga su u istom redu

    Public Shared Sub Povezi(traka As Panel)
        AddHandler traka.PreviewKeyDown, Sub(s, e) NaTaster(traka, e)
    End Sub

    Private Shared Sub NaTaster(traka As Panel, e As KeyEventArgs)
        If e.Key <> Key.Left AndAlso e.Key <> Key.Right Then Return
        If Keyboard.Modifiers <> ModifierKeys.None Then Return   ' Shift/Ctrl + strelica ostaju za tekst

        Dim polja As List(Of FrameworkElement) = PoljaURedosledu(traka)
        Dim trenutno As FrameworkElement = PoljeOd(TryCast(e.OriginalSource, DependencyObject), polja)
        If trenutno Is Nothing Then Return

        Dim napred As Boolean = (e.Key = Key.Right)
        If Not NaIvici(e.OriginalSource, trenutno, napred) Then Return

        Dim i As Integer = polja.IndexOf(trenutno) + If(napred, 1, -1)
        If i < 0 OrElse i >= polja.Count Then Return

        e.Handled = True
        Dim sledece As FrameworkElement = polja(i)
        sledece.Focus()
        ' ceo tekst izabran (kao posle Tab-a u vecini polja trake)
        Dim tb As TextBox = TryCast(sledece, TextBox)
        If tb Is Nothing Then tb = TryCast(Keyboard.FocusedElement, TextBox)
        If tb IsNot Nothing Then tb.SelectAll()
    End Sub

    ' Da li strelica treba da izadje iz polja (inace pomera kursor kroz tekst / radi svoje u polju)
    Private Shared Function NaIvici(izvor As Object, polje As FrameworkElement, napred As Boolean) As Boolean
        Dim dp As DatePicker = TryCast(polje, DatePicker)
        If dp IsNot Nothing AndAlso dp.IsDropDownOpen Then Return False
        Dim cb As ComboBox = TryCast(polje, ComboBox)
        If cb IsNot Nothing AndAlso cb.IsDropDownOpen Then Return False

        ' tekst polje (i tekst deo datuma / padajuce liste koja se kuca)
        Dim tb As TextBox = TryCast(izvor, TextBox)
        If tb Is Nothing Then Return True
        Dim duzina As Integer = If(tb.Text, "").Length
        If tb.SelectionLength > 0 Then Return tb.SelectionLength >= duzina   ' ceo tekst izabran
        Return If(napred, tb.CaretIndex >= duzina, tb.CaretIndex = 0)
    End Function

    ' Polje trake u kome je element koji ima fokus (npr. tekst deo datuma pripada datumu)
    Private Shared Function PoljeOd(el As DependencyObject, polja As List(Of FrameworkElement)) As FrameworkElement
        While el IsNot Nothing
            Dim fe = TryCast(el, FrameworkElement)
            If fe IsNot Nothing AndAlso polja.Contains(fe) Then Return fe
            el = If(TypeOf el Is Visual, VisualTreeHelper.GetParent(el), LogicalTreeHelper.GetParent(el))
        End While
        Return Nothing
    End Function

    Private Shared Function PoljaURedosledu(traka As Panel) As List(Of FrameworkElement)
        Dim polja As New List(Of FrameworkElement)
        Sakupi(traka, polja)

        Dim mesto As New Dictionary(Of FrameworkElement, System.Windows.Point)
        For Each p In polja
            Try
                mesto(p) = p.TranslatePoint(New System.Windows.Point(0, 0), traka)
            Catch
                mesto(p) = New System.Windows.Point(Double.MaxValue, Double.MaxValue)
            End Try
        Next
        Return polja.OrderBy(Function(p) Math.Floor(mesto(p).Y / VisinaReda)).ThenBy(Function(p) mesto(p).X).ToList()
    End Function

    Private Shared Sub Sakupi(roditelj As DependencyObject, polja As List(Of FrameworkElement))
        For i As Integer = 0 To VisualTreeHelper.GetChildrenCount(roditelj) - 1
            Dim d = VisualTreeHelper.GetChild(roditelj, i)
            Dim fe = TryCast(d, FrameworkElement)
            If fe Is Nothing Then Continue For
            If Not fe.IsVisible OrElse Not fe.IsEnabled Then Continue For

            If TypeOf fe Is DatePicker OrElse TypeOf fe Is ComboBox Then
                polja.Add(fe)                     ' ceo datum / lista je jedno polje (ne ide se u njegov tekst deo)
            ElseIf TypeOf fe Is TextBox Then
                Dim tb = DirectCast(fe, TextBox)
                If Not tb.IsReadOnly AndAlso tb.IsTabStop AndAlso tb.Focusable Then polja.Add(tb)
            ElseIf TypeOf fe Is CheckBox Then
                If fe.Focusable Then polja.Add(fe)
            Else
                Sakupi(fe, polja)
            End If
        Next
    End Sub
End Class

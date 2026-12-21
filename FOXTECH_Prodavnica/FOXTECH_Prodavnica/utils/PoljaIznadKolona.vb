' Polja forme u gornjoj traci (sPanel) poravnata sa kolonama grida ispod:
' - svako polje stoji tacno iznad svoje kolone i iste je sirine kao kolona, umanjeno za Razmak
'   (izmedju susednih polja ostaje mali razmak)
' - polja prate kolone i kada se kolona razvuce misem, grid pomeri levo-desno ili promeni velicina prozora
' - labele su gore (vrh trake), polja odmah ispod (PoljeGore), a ispod polja red sa rezimom i napomenom
'
' Upotreba: napravi se objekat za panel, polja se vezuju za kolone (Polje / Poravnaj),
' a kad se napravi grid pozove se PratiGrid(grid).
Public Class PoljaIznadKolona
    Public Const PoljeGore As Double = 26     ' vrh polja (ispod labela)
    Public Const DonjiRedGore As Double = 55  ' vrh reda sa rezimom i napomenom (ispod polja)
    Public Const Razmak As Double = 5         ' razmak izmedju susednih polja

    Private ReadOnly panel As Grid
    Private grd As DataGrid
    ' (kolona, kako se element postavlja za levu ivicu x i sirinu w kolone)
    Private ReadOnly veze As New List(Of Tuple(Of Integer, Action(Of Double, Double)))
    Private ReadOnly elementi As New List(Of FrameworkElement)
    Private poslednje As String = ""

    Public Sub New(panel As Grid)
        Me.panel = panel
    End Sub

    ' Od sada polja prate kolone ovog grida. Kad grid nestane sa ekrana (druga forma), pracenje se gasi.
    Public Sub PratiGrid(g As DataGrid)
        grd = g
        poslednje = ""
        AddHandler g.LayoutUpdated, AddressOf Osvezi
        AddHandler g.Unloaded, Sub(s, e) RemoveHandler g.LayoutUpdated, AddressOf Osvezi
    End Sub

    ' Element se vezuje za kolonu: pomak = koliko je od leve ivice kolone (podrazumevano 0),
    ' sirina = sirina elementa za sirinu kolone w (Nothing = sirina se ne menja)
    Public Sub Poravnaj(kolona As Integer, el As FrameworkElement, Optional pomak As Func(Of Double, Double) = Nothing, Optional sirina As Func(Of Double, Double) = Nothing)
        elementi.Add(el)
        veze.Add(Tuple.Create(Of Integer, Action(Of Double, Double))(kolona,
            Sub(x, w)
                Dim levo As Double = x + If(pomak Is Nothing, 0, pomak(w))
                el.Margin = New Thickness(levo, el.Margin.Top, 0, 0)
                If sirina IsNot Nothing Then el.Width = Math.Max(0, sirina(w))
            End Sub))
    End Sub

    ' ---- Uzi ekran (npr. 1366x768) ----
    ' Kad kolone grida + tasteri desno od poslednje kolone (rezervaDesno) ne staju u sirinu grida,
    ' zadate kolone (obicno nazivi) se srazmerno suzavaju, ne ispod MinSirinaKolone. Polja iznad njih
    ' prate kolone, pa se i traka sabija. Na sirokom ekranu kolone ostaju pocetne sirine.
    ' Poziva se kad su kolone vec dodate u grid (posle PratiGrid).
    Public Const MinSirinaKolone As Double = 90
    Private suzive As Integer() = {}
    Private pocetneSirine As Double()
    Private rezervaDesno As Double

    Public Sub SuzavajKolone(rezerva As Double, ParamArray kolone As Integer())
        If grd Is Nothing OrElse kolone Is Nothing OrElse kolone.Length = 0 Then Exit Sub
        rezervaDesno = rezerva
        suzive = kolone
        pocetneSirine = kolone.Select(Function(i) grd.Columns(i).Width.Value).ToArray()
        Dim g As DataGrid = grd
        AddHandler g.SizeChanged, Sub(s, e) If e.WidthChanged AndAlso g Is grd Then PrilagodiKolone()
    End Sub

    Private Sub PrilagodiKolone()
        If grd Is Nothing OrElse grd.ActualWidth <= 0 Then Exit Sub
        Dim kolone = grd.Columns
        ' zauzece ostalih (vidljivih) kolona, kako su trenutno
        Dim ostale As Double = 0
        For i As Integer = 0 To kolone.Count - 1
            If Not suzive.Contains(i) AndAlso kolone(i).Visibility = Visibility.Visible Then ostale += kolone(i).ActualWidth
        Next
        Dim zaglavlje As Double = If(Double.IsNaN(grd.RowHeaderActualWidth), 0, grd.RowHeaderActualWidth)
        Dim dostupno As Double = grd.ActualWidth - grd.BorderThickness.Left - grd.BorderThickness.Right - zaglavlje - rezervaDesno - ostale - 4
        Dim ukupno As Double = pocetneSirine.Sum()
        Dim visak As Double = Math.Max(0, ukupno - dostupno)
        For j As Integer = 0 To suzive.Length - 1
            Dim nova As Double = Math.Max(MinSirinaKolone, pocetneSirine(j) - visak * pocetneSirine(j) / ukupno)
            nova = Math.Min(nova, pocetneSirine(j))
            If Math.Abs(kolone(suzive(j)).ActualWidth - nova) > 0.5 Then kolone(suzive(j)).Width = New DataGridLength(nova)
        Next
    End Sub

    ' Polje preko cele kolone (sirina kolone - razmak)
    Public Sub Polje(kolona As Integer, el As FrameworkElement)
        Poravnaj(kolona, el, Nothing, Function(w) w - Razmak)
    End Sub

    ' Red ispod polja (rezim Novi / Izmena i napomena), od leve ivice prve kolone
    Public Function DonjiRed(ParamArray delovi As UIElement()) As StackPanel
        Dim red As New StackPanel With {
            .Orientation = Orientation.Horizontal,
            .Margin = New Thickness(0, DonjiRedGore, 0, 0),
            .HorizontalAlignment = HorizontalAlignment.Left,
            .VerticalAlignment = VerticalAlignment.Top
        }
        For Each d In delovi
            red.Children.Add(d)
        Next
        Grid.SetRowSpan(red, 2)
        panel.Children.Add(red)
        Poravnaj(0, red, Function(w) Razmak)
        Return red
    End Function

    Private Sub Osvezi(sender As Object, e As EventArgs)
        If grd Is Nothing OrElse Not grd.IsLoaded OrElse elementi.Count = 0 Then Exit Sub
        If elementi(0).Parent IsNot panel Then Exit Sub   ' u traci je sada druga forma
        Dim kolone = grd.Columns
        If kolone.Count = 0 Then Exit Sub

        Dim x0 As Double
        Try
            x0 = grd.TranslatePoint(New System.Windows.Point(0, 0), panel).X
        Catch
            Exit Sub   ' grid i panel jos nisu u istom prozoru
        End Try
        x0 += grd.BorderThickness.Left
        If Not Double.IsNaN(grd.RowHeaderActualWidth) Then x0 += grd.RowHeaderActualWidth
        Dim skrol = PronadjiDete(Of ScrollViewer)(grd)
        If skrol IsNot Nothing Then x0 -= skrol.HorizontalOffset

        ' leva ivica svake kolone, po redosledu prikaza
        Dim levo(kolone.Count - 1) As Double
        Dim x As Double = x0
        For Each k In kolone.OrderBy(Function(c) c.DisplayIndex)
            levo(kolone.IndexOf(k)) = x
            x += k.ActualWidth
        Next

        ' polja se pomeraju samo kad se kolone stvarno promene
        Dim kljuc As String = String.Join(";", Enumerable.Range(0, kolone.Count).Select(Function(i) Math.Round(levo(i), 1) & "/" & Math.Round(kolone(i).ActualWidth, 1)))
        If kljuc = poslednje Then Exit Sub
        poslednje = kljuc

        For Each v In veze
            If v.Item1 < kolone.Count Then v.Item2.Invoke(levo(v.Item1), kolone(v.Item1).ActualWidth)
        Next
    End Sub

    Private Shared Function PronadjiDete(Of T As DependencyObject)(roditelj As DependencyObject) As T
        For i As Integer = 0 To VisualTreeHelper.GetChildrenCount(roditelj) - 1
            Dim d = VisualTreeHelper.GetChild(roditelj, i)
            If TypeOf d Is T Then Return DirectCast(d, T)
            Dim r = PronadjiDete(Of T)(d)
            If r IsNot Nothing Then Return r
        Next
        Return Nothing
    End Function

    ' Enter prebacuje na sledece polje u lancu. Preskacu se polja koja se trenutno ne mogu menjati
    ' (iskljucena ili samo za citanje). Poslednji u lancu je obicno taster Snimi (Enter na njemu snima).
    ' U datumu sa otvorenim kalendarom Enter bira dan, kao i do sada.
    Public Shared Sub EnterLanac(ParamArray lanac As FrameworkElement())
        For i As Integer = 0 To lanac.Length - 2
            Dim izvor As FrameworkElement = lanac(i)
            Dim sledeci As FrameworkElement() = lanac.Skip(i + 1).ToArray()
            AddHandler izvor.PreviewKeyDown, Sub(s, e)
                                                 If e.Key <> Key.Enter Then Exit Sub
                                                 Dim dp = TryCast(izvor, DatePicker)
                                                 If dp IsNot Nothing AndAlso dp.IsDropDownOpen Then Exit Sub
                                                 For Each c In sledeci
                                                     If MozeFokus(c) Then
                                                         e.Handled = True
                                                         c.Focus()
                                                         Exit Sub
                                                     End If
                                                 Next
                                             End Sub
        Next
    End Sub

    Private Shared Function MozeFokus(c As FrameworkElement) As Boolean
        If Not c.IsEnabled OrElse Not c.IsVisible Then Return False
        Dim t = TryCast(c, TextBox)
        Return t Is Nothing OrElse Not t.IsReadOnly
    End Function
End Class

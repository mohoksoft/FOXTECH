' Traka za unos (sPanel) na manjim ekranima (npr. 1366x768).
' Polja i tasteri u traci su postavljeni fiksno (Margin.Left) za siroki ekran. Kad je traka uza od
' sadrzaja, zadata polja (obicno nazivi) se srazmerno suzavaju (ne ispod MinSirina), a sve sto je desno
' od njih pomera se ulevo - tako svi tasteri ostaju vidljivi. Na sirokom ekranu nista se ne menja.
' (Traka Artikala to radi svojom RasporediTraku, sa dodatnim skracivanjem naziva "Broj komada".)
'
' Upotreba: na kraju pravljenja trake
'     SabijanjeTrake.Primeni(sPanel, krajSadrzaja, TxtNaziv1, TxtNaziv2)
' krajSadrzaja = desna ivica poslednjeg elementa trake (pri pocetnim polozajima).
Public Class SabijanjeTrake
    Public Const MinSirina As Double = 80
    Private Const Rezerva As Double = 8

    ' po traci trenutno vazece sabijanje: traku dele svi moduli, a handler se kaci samo jednom
    Private Shared ReadOnly aktivna As New Dictionary(Of Grid, SabijanjeTrake)

    Private ReadOnly traka As Grid
    Private ReadOnly kraj As Double
    Private ReadOnly polja As FrameworkElement()
    Private ReadOnly pocetakPolja As Double()
    Private ReadOnly sirinaPolja As Double()
    Private ReadOnly pocetneX As New Dictionary(Of FrameworkElement, Double)

    Private Sub New(traka As Grid, kraj As Double, polja As FrameworkElement())
        Me.traka = traka
        Me.kraj = kraj
        Me.polja = polja
        pocetakPolja = polja.Select(Function(p) p.Margin.Left).ToArray()
        sirinaPolja = polja.Select(Function(p) p.Width).ToArray()
        For Each el As UIElement In traka.Children
            Dim fe = TryCast(el, FrameworkElement)
            If fe IsNot Nothing Then pocetneX(fe) = fe.Margin.Left
        Next
    End Sub

    Public Shared Sub Primeni(traka As Grid, kraj As Double, ParamArray polja As FrameworkElement())
        If traka Is Nothing OrElse polja Is Nothing OrElse polja.Length = 0 Then Return
        If Not aktivna.ContainsKey(traka) Then
            AddHandler traka.SizeChanged, Sub(s, e)
                                              Dim a As SabijanjeTrake = Nothing
                                              If aktivna.TryGetValue(traka, a) Then a.Rasporedi()
                                          End Sub
        End If
        Dim novo As New SabijanjeTrake(traka, kraj, polja)
        aktivna(traka) = novo
        novo.Rasporedi()
    End Sub

    Private Sub Rasporedi()
        ' u traci je sada druga forma (npr. Artikli) - ona sama rasporedjuje svoja polja
        If polja(0).Parent IsNot traka Then Return
        Dim w As Double = traka.ActualWidth
        If w <= 0 Then Return

        Dim sabij As Double = Math.Max(0, kraj + Rezerva - w)
        Dim ukupno As Double = sirinaPolja.Sum()
        Dim suzenje(polja.Length - 1) As Double
        For i As Integer = 0 To polja.Length - 1
            suzenje(i) = Math.Min(Math.Max(0, sirinaPolja(i) - MinSirina), sabij * sirinaPolja(i) / ukupno)
        Next

        For Each par In pocetneX
            Dim pomak As Double = 0
            For i As Integer = 0 To polja.Length - 1
                ' elementi desno od suzenog polja pomeraju se za njegovo suzenje
                If par.Value >= pocetakPolja(i) + sirinaPolja(i) Then pomak += suzenje(i)
            Next
            Dim m As Thickness = par.Key.Margin
            par.Key.Margin = New Thickness(par.Value - pomak, m.Top, m.Right, m.Bottom)
        Next
        For i As Integer = 0 To polja.Length - 1
            polja(i).Width = sirinaPolja(i) - suzenje(i)
        Next
    End Sub
End Class

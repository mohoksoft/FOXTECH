' Podmeni otvorenog modula u levom meniju (ranije desna traka "modulGrid").
'
' Moduli (ArtikliFront, PrometFront, LojalnostFront...) i dalje pune modulGrid kao ranije:
' modulGrid.Children.Add(...) sa apsolutnim pozicijama (Margin gore = 200, 255, 310...).
' Ovaj panel te pozicije zanemaruje i slaze elemente jedan ispod drugog, redom kojim su dodati,
' pa moduli ne moraju da se menjaju. Veliki naslov modula (Label, font 20) se ne prikazuje,
' jer je naziv vec na tasteru glavnog menija iznad podmenija.
Public Class PodmeniPanel
    Inherits Grid

    ' Javlja glavnom prozoru da se sadrzaj promenio (prazan podmeni se sakriva)
    Public Event SadrzajPromenjen As EventHandler

    Public ReadOnly Property ImaStavki As Boolean
        Get
            For Each c As UIElement In InternalChildren
                ' tokom Children.Clear() kolekcija moze privremeno imati prazna mesta
                If c IsNot Nothing AndAlso c.Visibility <> Visibility.Collapsed Then Return True
            Next
            Return False
        End Get
    End Property

    Private javljanjeZakazano As Boolean

    Protected Overrides Sub OnVisualChildrenChanged(visualAdded As DependencyObject, visualRemoved As DependencyObject)
        MyBase.OnVisualChildrenChanged(visualAdded, visualRemoved)
        Dim fe = TryCast(visualAdded, FrameworkElement)
        If fe IsNot Nothing Then Prilagodi(fe)

        ' Javlja se tek kad modul zavrsi punjenje (ne usred Children.Clear() ili niza Add-ova),
        ' i to jednom za ceo niz izmena.
        If Not javljanjeZakazano Then
            javljanjeZakazano = True
            Dispatcher.BeginInvoke(Sub()
                                       javljanjeZakazano = False
                                       RaiseEvent SadrzajPromenjen(Me, EventArgs.Empty)
                                   End Sub, Threading.DispatcherPriority.Loaded)
        End If
    End Sub

    Private Shared Sub Prilagodi(fe As FrameworkElement)
        fe.VerticalAlignment = VerticalAlignment.Top

        Dim lbl = TryCast(fe, Label)
        If lbl IsNot Nothing Then
            If lbl.FontSize >= 18 Then
                ' naslov modula - vec pise na tasteru glavnog menija
                lbl.Visibility = Visibility.Collapsed
            Else
                ' mali naslov grupe unutar podmenija
                lbl.Margin = New Thickness(4, 8, 0, 2)
                lbl.Padding = New Thickness(0)
            End If
            Return
        End If

        Dim b = TryCast(fe, Border)
        If b IsNot Nothing AndAlso b.Height = 1 Then
            ' razdvojna linija
            b.Width = Double.NaN
            b.HorizontalAlignment = HorizontalAlignment.Stretch
            b.Margin = New Thickness(2, 6, 2, 2)
            Return
        End If

        If TypeOf fe Is Button Then
            ' tasteri zauzimaju celu sirinu podmenija
            fe.Width = Double.NaN
            fe.HorizontalAlignment = HorizontalAlignment.Stretch
            fe.Margin = New Thickness(0, 0, 0, 3)
            Return
        End If

        If TypeOf fe Is Border Then
            ' ugnjezdeni panel (npr. izvestaji izabrane grupe u Prometu): uvucen ispod svoje stavke
            fe.Width = Double.NaN
            fe.HorizontalAlignment = HorizontalAlignment.Stretch
            fe.Margin = New Thickness(10, 0, 0, 6)
            Return
        End If

        ' ostalo (npr. polje za broj komada): zadrzava svoju sirinu, poravnato levo
        fe.HorizontalAlignment = HorizontalAlignment.Left
        fe.Margin = New Thickness(4, 0, 0, 6)
    End Sub

    ' Slaganje jedan ispod drugog (kao StackPanel), bez obzira na Margin gore koji je modul zadao
    Protected Overrides Function MeasureOverride(constraint As Size) As Size
        Dim sirina As Double = constraint.Width
        Dim visina As Double = 0
        Dim najsira As Double = 0
        For Each c As UIElement In InternalChildren
            If c.Visibility = Visibility.Collapsed Then Continue For
            c.Measure(New Size(sirina, Double.PositiveInfinity))
            visina += c.DesiredSize.Height
            najsira = Math.Max(najsira, c.DesiredSize.Width)
        Next
        Return New Size(If(Double.IsInfinity(sirina), najsira, sirina), visina)
    End Function

    Protected Overrides Function ArrangeOverride(arrangeSize As Size) As Size
        Dim y As Double = 0
        For Each c As UIElement In InternalChildren
            If c.Visibility = Visibility.Collapsed Then Continue For
            c.Arrange(New Rect(0, y, arrangeSize.Width, c.DesiredSize.Height))
            y += c.DesiredSize.Height
        Next
        Return arrangeSize
    End Function
End Class

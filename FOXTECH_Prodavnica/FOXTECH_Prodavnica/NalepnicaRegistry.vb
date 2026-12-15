Module NalepnicaRegistry
    Public XNaziv As Integer = 10
    Public YNaziv As Integer = 0
    Public XBarCod As Integer = 10
    Public YBarCod As Integer = 17
    Public BCSirina As Integer = 270
    Public BCVisina As Integer = 80
    Public XBCTTekst As Integer = 10
    Public YBCTekst As Integer = 46
    Public XLokacija As Integer = 128
    Public YLokacija As Integer = 0
    Public XValuta As Integer = 128
    Public YValuta As Integer = 47
    Public XCena As Integer = 128
    Public YCena As Integer = 53
    Public XNazivKineski As Integer = 10
    Public YNazivKineski As Integer = 55

    Public XDatum As Integer = 55
    Public YDatum As Integer = 80
    Public FontDatum As Integer = 8

    Public HorizontalGap As Integer = 137
    Public DeltaGap As Double = 0
    Public VerticalGap As Integer = 70
    Public SirinaNalepnice_mm As Integer = 33
    Public VisinaNalepnice_mm As Integer = 19

    Public FontNazivKineski As Integer = 10
    Public FontNaziv As Integer = 12
    Public FontBCTekst As Integer = 8
    Public FontLokacija As Integer = 10
    Public FontValuta As Integer = 8
    Public FontCena As Integer = 16

    Public GapNazivSrpskiLokacija As Integer = 2
    Public GapNazivKineskiCena As Integer = 2

    Public XNaziv_B As Integer = 10
    Public YNaziv_B As Integer = 0
    Public XBarCod_B As Integer = 10
    Public YBarCod_B As Integer = 35
    Public BCSirina_B As Integer = 270
    Public BCVisina_B As Integer = 80
    Public XBCTTekst_B As Integer = 10
    Public YBCTekst_B As Integer = 65
    Public XLokacija_B As Integer = 80
    Public YLokacija_B As Integer = 0
    Public XValuta_B As Integer = 10
    Public YValuta_B As Integer = 47
    Public XCena_B As Integer = 55
    Public YCena_B As Integer = 53
    Public XNazivKineski_B As Integer = 10
    Public YNazivKineski_B As Integer = 55

    Public XDatum_B As Integer = 55
    Public YDatum_B As Integer = 80
    Public FontDatum_B As Integer = 8

    Public XSifra_B As Integer = 10
    Public YSifra_B As Integer = 80
    Public FontSifra_B As Integer = 8

    Public HorizontalGap_B As Integer = 137
    Public DeltaGap_B As Double = 0
    Public VerticalGap_B As Integer = 70
    Public SirinaNalepnice_mm_B As Integer = 33
    Public VisinaNalepnice_mm_B As Integer = 19

    Public FontNazivKineski_B As Integer = 10
    Public FontNaziv_B As Integer = 12
    Public FontBCTekst_B As Integer = 8
    Public FontLokacija_B As Integer = 10
    Public FontValuta_B As Integer = 8
    Public FontCena_B As Integer = 16

    Public GapNazivSrpskiLokacija_B As Integer = 2
    Public GapNazivKineskiCena_B As Integer = 2

    Public XNaziv_C As Integer = 5
    Public YNaziv_C As Integer = 10
    Public XBarCod_C As Integer = 20
    Public YBarCod_C As Integer = 80
    Public BCSirina_C As Integer = 120
    Public BCVisina_C As Integer = 50
    Public XBCTekst_C As Integer = 10
    Public YBCTekst_C As Integer = 65
    Public XLokacija_C As Integer = 128
    Public YLokacija_C As Integer = 20
    Public XValuta_C As Integer = 115
    Public YValuta_C As Integer = 115
    Public XCena_C As Integer = 115
    Public YCena_C As Integer = 123
    Public XNazivKineski_C As Integer = 5
    Public YNazivKineski_C As Integer = 120

    Public XDatum_C As Integer = 55
    Public YDatum_C As Integer = 80
    Public FontDatum_C As Integer = 8

    Public XSifra_C As Integer = 10
    Public YSifra_C As Integer = 80
    Public FontSifra_C As Integer = 8

    Public HorizontalGap_C As Integer = 130
    Public DeltaGap_C As Double = 0
    Public VerticalGap_C As Integer = 35
    Public SirinaNalepnice_mm_C As Integer = 50
    Public VisinaNalepnice_mm_C As Integer = 40

    Public FontNazivKineski_C As Integer = 15
    Public FontNaziv_C As Integer = 15
    Public FontBCTekst_C As Integer = 12
    Public FontLokacija_C As Integer = 10
    Public FontValuta_C As Integer = 8
    Public FontCena_C As Integer = 20

    Public GapNazivSrpskiLokacija_C As Integer = 2
    Public GapNazivKineskiCena_C As Integer = 2
End Module

Public Class Polje
    Public Property Tekst As String
    Public Property X As Single
    Public Property Y As Single
    Public Property FontSize As Integer
    Public Property Poravnanje As HorizontalAlignment  'Left, Center, Right
    Public Property Sirina As Integer
    Public Property Visina As Integer
End Class



Public Class NalepnicaPrint
    Public Property Sifra As Polje
    Public Property Naziv As Polje
    Public Property NazivKineski As Polje
    Public Property Lokacija As Polje
    Public Property BarCode As Polje
    Public Property BCTekst As Polje
    Public Property Valuta As Polje
    Public Property Cena As Polje
    Public Property Datum As Polje
End Class

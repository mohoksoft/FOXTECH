Public Class FiskalniRacun
    Implements IApiMessage
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Datum As String
    Public Property VrstaRacuna As Integer
    Public Property Transakcija As Integer
    Public Property ReferentniDokument As String
    Public Property ReferentnoVreme As String
    Public Property VrstaIdentifikacije As Integer
    Public Property Identifikacija As String
    Public Property VremeFiskalizacije As String
    Public Property Fiskalizovano As Boolean
    Public Property Stavke As List(Of FiskalniRacunStavka) = New List(Of FiskalniRacunStavka)
    Public Property Iznos As Double = 0.0F
    Public Property Bekap As Boolean
    Public Property Kasir As Integer
End Class
Public Class FiskalniRacunStavka
    Implements IApiMessage
    Implements System.ComponentModel.INotifyPropertyChanged

    ' IzvorRabata i Rabat javljaju promenu - grid stavki odmah menja oznaku akcijske stavke i tekst VrstaRabataOpis
    Public Event PropertyChanged As System.ComponentModel.PropertyChangedEventHandler Implements System.ComponentModel.INotifyPropertyChanged.PropertyChanged
    Private Sub Javi(naziv As String)
        RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(naziv))
    End Sub
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Rbr As Integer
    Public Property SifraArtikla As Integer
    Public Property NazivArtikla As String
    Public Property JedinicaMere As String
    Public Property PDVTarifa As Integer
    Public Property Kolicina As Single
    Private _rabat As Single
    Public Property Rabat As Single
        Get
            Return _rabat
        End Get
        Set(value As Single)
            If _rabat = value Then Return
            _rabat = value
            Javi(NameOf(Rabat))
        End Set
    End Property
    Public Property Cena As Single
    Public Property ProdajnaCena As Single
    Public Property Iznos As Single
    Public Property VremeUnosa As String
    Public Property Brisanje As Boolean = False
    Public Property Bekap As Boolean = False
    ' Odakle je rabat na stavci (kolona IzvorRabata, nvarchar(20)) - jedna od konstanti ispod
    Private _izvorRabata As String = IzvorRabataBezPopusta
    Public Property IzvorRabata As String
        Get
            Return _izvorRabata
        End Get
        Set(value As String)
            If _izvorRabata = value Then Return
            _izvorRabata = value
            Javi(NameOf(IzvorRabata))
            Javi(NameOf(VrstaRabataOpis))
        End Set
    End Property

    ' Tekst kada se misem predje preko stavke u gridu: samo vrsta rabata
    ' (Akcija, Lojalnost, Rabat (ručni), Rabat na sve, Vaučer).
    ' Stavka bez popusta nema tekst (Nothing = ne prikazuje se nista). Ne serijalizuje se.
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property VrstaRabataOpis As String
        Get
            If String.IsNullOrEmpty(_izvorRabata) OrElse _izvorRabata = IzvorRabataBezPopusta Then Return Nothing
            If _izvorRabata = IzvorRabataRucni Then Return Recnik.DajRec("Rabat (ručni)", Kineski)
            Return Recnik.DajRec(_izvorRabata, Kineski)
        End Get
    End Property

    Public Const IzvorRabataBezPopusta As String = "Bez popusta"   ' redovna cena
    Public Const IzvorRabataAkcija As String = "Akcija"            ' fiksni popust iz ArtikliPopust
    Public Const IzvorRabataRucni As String = "Rabat"              ' kasir rucno uneo rabat ili cenu
    Public Const IzvorRabataNaSve As String = "Rabat na sve"       ' rabat na ceo racun
    Public Const IzvorRabataVaucer As String = "Vaučer"            ' vaucer rasporedjen na stavke
    Public Const IzvorRabataLojalnost As String = "Lojalnost"      ' popust kupca iz loyalty programa (nivo)

    ' Izvor za rucnu izmenu: ako na stavci ostane popust -> "Rabat", inace "Bez popusta"
    Public Shared Function IzvorZaRucniRabat(rabat As Double, cena As Double, prodajnaCena As Double) As String
        If rabat > 0 OrElse prodajnaCena < cena Then Return IzvorRabataRucni
        Return IzvorRabataBezPopusta
    End Function

    ' Stavke sa akcijom i loyalty popustom zadrzavaju svoj popust ("Rabat na sve" i vaucer ih preskacu)
    Public Shared Function ZadrzavaPopust(izvor As String) As Boolean
        Return izvor = IzvorRabataAkcija OrElse izvor = IzvorRabataLojalnost
    End Function
End Class

' ---------- Lojalnost ----------
' Kasa ima iste tabele kao server prodavnice (LoyaltyPeriodi, LoyaltyNivoi, LoyaltyKupci, LoyaltyRacuni),
' preuzima ih kao ArtikliPopust (SinhronizujLoyalty u MainWindow) i sama racuna tokene, nivo i popust kupca,
' pa radi i kada server nije dostupan.

' Kupac vezan za racun (tabela LoyaltyRacuni). Iznos i Tokeni racuna racuna kasa iz stavki;
' red se salje serveru preko ApiSender-a pri svakoj promeni.
' Refundacija: Transakcija = 2, kupac sa originalnog racuna, Tokeni negativni.
' Brisanje = True (nije kolona): kasir je uklonio kupca sa racuna - red se brise i na serveru.
Public Class LoyaltyRacun
    Implements IApiMessage
    Public Property Prodavnica As Integer
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property KupacId As Integer
    Public Property LoyaltyKod As String
    Public Property LoyaltyNivo As String       ' nivo kupca u trenutku kupovine (Nothing = bez nivoa)
    Public Property LoyaltyPopust As Decimal?
    Public Property Datum As Date?              ' datum izrade racuna (odredjuje obracunski period)
    Public Property Transakcija As Integer = 1  ' 1 = prodaja, 2 = refundacija
    Public Property Iznos As Decimal
    Public Property Tokeni As Integer
    Public Property Kasir As Integer?           ' sifra kasira
    Public Property Brisanje As Boolean = False

    <Newtonsoft.Json.JsonIgnore>
    Public Property KupacNaziv As String        ' samo za prikaz na kasi (iz LoyaltyKupci)

    <Newtonsoft.Json.JsonIgnore>
    Public Property BrisanjeId As Integer       ' red u LoyaltyRacuniBrisanja (kasa) - brise se kad server primi brisanje

    ' kopija za slanje (red za slanje ne sme da deli objekat sa racunom koji se i dalje menja)
    Public Function Kopija() As LoyaltyRacun
        Return CType(Me.MemberwiseClone(), LoyaltyRacun)
    End Function
End Class

' Red tabele LoyaltyKupci
Public Class LoyaltyKupacKasa
    Public Property Id As Integer
    Public Property Prodavnica As Integer
    Public Property LoyaltyKod As String
    Public Property Ime As String
    Public Property Prezime As String
    Public Property Telefon As String
    Public Property Email As String
    Public Property DatumRegistracije As Date?
    Public Property SaglasnostDatum As Date?
    Public Property SaglasnostVerzija As String
    Public Property Aktivan As Boolean
    Public Property Anonimizovan As Boolean
    Public Property Korisnik As String
    Public Property VremeIzmene As Date?        ' verzija reda
End Class

' Red tabele LoyaltyPeriodi
Public Class LoyaltyPeriodKasa
    Public Property Id As Integer
    Public Property Prodavnica As Integer
    Public Property DatumOd As Date
    Public Property DatumDo As Date
    Public Property Korisnik As String
    Public Property VremeUnosa As Date
    Public Property VremeIzmene As Date?
End Class

' Red tabele LoyaltyNivoi (sve verzije; vazi verzija sa najvecim VaziOd za period)
Public Class LoyaltyNivoKasa
    Public Property Id As Integer
    Public Property Prodavnica As Integer
    Public Property PeriodId As Integer
    Public Property Redosled As Integer
    Public Property Naziv As String
    Public Property PragTokena As Integer
    Public Property Popust As Decimal
    Public Property VaziOd As Date
    Public Property Aktivan As Boolean
    Public Property Korisnik As String
    Public Property VremeUnosa As Date
End Class

' Ono sto kasa jos nije preuzela (dajloyaltypodatkezakasu) i potvrda preuzimanja (ista struktura).
' Verzija = Nothing: periodi i nivoi nisu menjani (liste su prazne).
Public Class LoyaltyPodaciZaKasu
    Public Property Verzija As String
    Public Property Periodi As New List(Of LoyaltyPeriodKasa)
    Public Property Nivoi As New List(Of LoyaltyNivoKasa)
    Public Property Kupci As New List(Of LoyaltyKupacKasa)
    Public Property Racuni As New List(Of LoyaltyRacun)
    Public Property Obrisani As New List(Of LoyaltyRacun)   ' racuni sa kojih je kupac uklonjen - brisu se i na kasi (samo kljuc)
End Class

' Racun kupca za prikaz na kasi (taster "Kupovine" na traci kupca)
Public Class LoyaltyKupovinaKasa
    Public Property Datum As Date?
    Public Property Kasa As Integer
    Public Property Broj As Integer
    Public Property Transakcija As Integer
    Public Property Iznos As Decimal
    Public Property Tokeni As Integer
    Public Property LoyaltyNivo As String
    Public Property LoyaltyPopust As Decimal?
    Public Property Kasir As String
    Public Property TekuciRacun As Boolean      ' racun koji je trenutno otvoren na kasi

    Public ReadOnly Property VrstaPrikaz As String
        Get
            Return If(Transakcija = 2, "Refundacija", "Prodaja")
        End Get
    End Property
    Public ReadOnly Property NivoPrikaz As String
        Get
            If String.IsNullOrEmpty(LoyaltyNivo) Then Return "-"
            Return LoyaltyNivo & If(LoyaltyPopust.HasValue, " " & LoyaltyPopust.Value.ToString("0.##") & "%", "")
        End Get
    End Property
End Class

' Stanje kupca izracunato na kasi (tokeni tekuceg perioda -> nivo i popust)
Public Class LoyaltyStanjeKupca
    Public Property TokeniTekuci As Integer
    Public Property Nivo As String              ' Nothing = bez nivoa
    Public Property Popust As Decimal
    Public Property SledeciNivo As String
    Public Property DoSledecegNivoa As Integer
    Public Property PostojiPeriod As Boolean    ' False = danas nije ni u jednom obracunskom periodu
End Class

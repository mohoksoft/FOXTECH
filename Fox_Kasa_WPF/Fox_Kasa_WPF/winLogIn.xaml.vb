Imports System.Data.SqlClient
Imports System.IO
Imports System.Reflection
Imports Fox_Kasa_WPF.UpdateApp

Public Class winLogIn
    'Private ApiBaseUrl As String = KonekcijaAPI
    'Private Const AppName As String = "Fox_Kasa_WPF"
    'Private _updateService As UpdateService = New UpdateService(ApiBaseUrl, AppName)

    Private Async Sub Window_Loaded(sender As Object, e As RoutedEventArgs)
        KonekcijaAPI = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://192.168.1.11:7040/MPLocal")
        KonekcijaWeb = GetSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", "http://185.190.153.249:7270/Maloprodaja")
        LocalHost = GetSetting(My.Application.Info.Title, "Settings", "LocalHost", False)

        PrijavljenaProdavnica = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", 1)
        PrijavljenaKasaSifra = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaSifra", 0)
        PrijavljenaKasa = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasa", "")
        LozinkaSumaNefiskalizovani = GetSetting(My.Application.Info.Title, "Settings", "LozinkaSumaNefiskalizovani", "")
        Kineski = GetSetting(My.Application.Info.Title, "Settings", "Kineski", False)
        PrijavljenaKasaLozinka = GetSetting(My.Application.Info.Title, "Settings", "PrijavljenaKasaLozinka", "")
        DisplayPort = GetSetting(My.Application.Info.Title, "Settings", "DisplayPort", "COM1")

        LogovanjeKasira = GetSetting(My.Application.Info.Title, "Settings", "LogovanjeKasira", False)
        PIB = GetSetting(My.Application.Info.Title, "Settings", "PIB", "PIB")

        'Await CheckForUpdatesAsync()

        connString = $"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;Database=FOXTECH_MP;MultipleActiveResultSets=true"

        Veza = New SqlConnection
        Veza.ConnectionString = connString

        If PrijavljenaKasaSifra = 0 Or PrijavljenaKasa = "" Then
            PrvaPrijava = True
            SetProdavnice = Await DajSetovanja(True)
            txtProdavnica.Text = SetProdavnice.NazivProdavnice
            PrijavljenaProdavnica = SetProdavnice.Prodavnica
            Dim winP As New winPodesavanja
            Dim result As Boolean? = winP.ShowDialog()
            If result = True Then
                SnimiSetovanja(SetProdavnice)
                txtProdavnica.Text = SetProdavnice.NazivProdavnice
                txtKasa.Text = PrijavljenaKasa
                txtLozinka.Text = PrijavljenaKasaLozinka
                txtLozinka.Focus()
            End If
        Else
            cmdOK.Focus()
        End If


        Recnik.DajRecnikAsync()

        SetProdavnice = Await DajSetovanja()
        txtProdavnica.Text = SetProdavnice.NazivProdavnice

        txtKasa.Text = PrijavljenaKasa
        txtLozinka.Text = PrijavljenaKasaLozinka

        If LogovanjeKasira Then
            lblLozinkaKasira.Visibility = Visibility.Visible
            borderLozinkaKasira.Visibility = Visibility.Visible
            txtLozinkaKasira.Focus()
        End If

        IzborJezika()
        Prevod()

        ProveriIKreirajTabelu()

        lblWait.Visibility = Visibility.Collapsed
    End Sub

    ' True tek kad su lozinka kase (i kasira, ako je ukljuceno logovanje kasira) proverene.
    ' Zatvaranje prozora na drugi nacin (X, Alt+F4) ne sme da otvori kasu.
    Private prijavaUspesna As Boolean = False

    Private Sub Window_Closing(sender As Object, e As ComponentModel.CancelEventArgs)
        If Not prijavaUspesna Then
            End
        End If

        SaveSetting(My.Application.Info.Title, "Settings", "Kineski", Kineski)

        SaveSetting(My.Application.Info.Title, "Settings", "LocalHost", LocalHost)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaWeb", KonekcijaWeb)
        SaveSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", KonekcijaAPI)

        SaveSetting(My.Application.Info.Title, "Settings", "DisplayPort", DisplayPort)
        SaveSetting(My.Application.Info.Title, "Settings", "PrijavljenaProdavnica", PrijavljenaProdavnica)
        SaveSetting(My.Application.Info.Title, "Settings", "LozinkaSumaNefiskalizovani", LozinkaSumaNefiskalizovani)

        SaveSetting(My.Application.Info.Title, "Settings", "LogovanjeKasira", LogovanjeKasira)

        Dim source = PresentationSource.FromVisual(Me)
        Dim dpiX As Double = 96.0 * source.CompositionTarget.TransformToDevice.M11
        Dim dpiY As Double = 96.0 * source.CompositionTarget.TransformToDevice.M22

        Application.ApiSender.Konekcija = KonekcijaAPI

        Dim mWin As New MainWindow
        mWin.Show()

    End Sub

    Private Sub cmdSrpski_Click(sender As Object, e As RoutedEventArgs)
        Kineski = False
        Prevedi()
    End Sub

    Private Sub cmdKineski_Click(sender As Object, e As RoutedEventArgs)
        Kineski = True
        Prevedi()
    End Sub

    Private Sub txtLozinkaKasira_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter Then
            cmdOK_Click(sender, e)
        End If
    End Sub

    Private proveraUToku As Boolean = False

    Private Async Sub cmdOK_Click(sender As Object, e As RoutedEventArgs)
        If proveraUToku Then Return
        If txtLozinka.Text = "admin" Then
            Dim winP As New winPodesavanja
            Dim result As Boolean? = winP.ShowDialog()
            txtLozinka.Text = ""
        Else
            If PrijavljenaKasaLozinka <> txtLozinka.Text Then
                MessageBox.Show(Recnik.DajRec("Lozinka nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
                txtLozinka.SelectAll()
            Else
                If LogovanjeKasira Then
                    Dim visestruka As Boolean = False
                    Dim kasir As Kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password, visestruka)
                    If Not visestruka AndAlso kasir.Ime Is Nothing Then
                        ' mozda je kasir upravo unet u Prodavnici, a kasa ga jos nije preuzela
                        proveraUToku = True
                        Try
                            If Await PreuzmiNoveKasireZaPrijavu() > 0 Then
                                kasir = DajKasira(PrijavljenaProdavnica, txtLozinkaKasira.Password, visestruka)
                            End If
                        Finally
                            proveraUToku = False
                        End Try
                    End If
                    If visestruka Then
                        MessageBox.Show(Recnik.DajRec("Više kasira ima istu lozinku. Obratite se administratoru.", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
                        txtLozinkaKasira.Focus()
                        txtLozinkaKasira.SelectAll()
                    ElseIf kasir.Ime Is Nothing Then
                        MessageBox.Show(Recnik.DajRec("Lozinka kasira nije ispravna", Kineski), "LogIn", MessageBoxButton.OK, MessageBoxImage.Error)
                        txtLozinkaKasira.Focus()
                        txtLozinkaKasira.SelectAll()
                    Else
                        PrijavljeniKasirSifra = kasir.Sifra
                        PrijavljeniKasirIme = kasir.Ime
                        PrijavljeniKasirLozinka = kasir.Lozinka
                        prijavaUspesna = True
                        Close()
                    End If
                Else
                    prijavaUspesna = True
                    Close()
                End If
            End If



        End If
    End Sub

    Private Sub cmdCancel_Click(sender As Object, e As RoutedEventArgs)
        End
    End Sub

    Sub Prevedi()

        lblProdavnica.Text = Recnik.DajRec("Prodavnica", Kineski)
        lblKasa.Text = Recnik.DajRec("Kasa", Kineski)
        lblLozinka.Text = Recnik.DajRec("Lozinka", Kineski)

    End Sub

    Sub IzborJezika()

        'If Kineski Then
        '    imgSrpski.Source = My.Resources.SERBIA_active
        '    cmdSrpski.SlikaAktivan = My.Resources.SERBIA_active
        '    cmdSrpski.SlikaNeaktivan = My.Resources.SERBIA

        '    cmdKineski.BackgroundImage = My.Resources.CHINA
        '    cmdKineski.SlikaAktivan = My.Resources.CHINA
        '    cmdKineski.SlikaNeaktivan = My.Resources.CHINA_active
        'Else
        '    cmdSrpski.BackgroundImage = My.Resources.SERBIA
        '    cmdSrpski.SlikaAktivan = My.Resources.SERBIA
        '    cmdSrpski.SlikaNeaktivan = My.Resources.SERBIA_active

        '    cmdKineski.BackgroundImage = My.Resources.CHINA_active
        '    cmdKineski.SlikaAktivan = My.Resources.CHINA_active
        '    cmdKineski.SlikaNeaktivan = My.Resources.CHINA
        'End If

    End Sub

    Sub Prevod()

        lblProdavnica.Text = Recnik.DajRec("Prodavnica", Kineski)
        lblKasa.Text = Recnik.DajRec("Kasa", Kineski)
        lblLozinka.Text = Recnik.DajRec("Lozinka", Kineski)

    End Sub

    ' Pri pokretanju dodaje tabele, kolone i indekse koji nedostaju u lokalnoj bazi kase.
    ' Nijedna greska ovde ne sme da zaustavi pokretanje kase: svaki korak se izvrsava posebno
    ' i greska se samo upisuje u log, a veza se uvek zatvara.
    Public Sub ProveriIKreirajTabelu()
        Dim otvorena As Boolean = False
        Try
            If Veza.State <> System.Data.ConnectionState.Open Then
                Veza.Open()
                otvorena = True
            End If
            ProveriIKreirajTabeluKoraci()
        Catch ex As Exception
            Log("ProveriIKreirajTabelu: " & ex.Message)
        Finally
            Try
                If otvorena Then Veza.Close()
            Catch
            End Try
        End Try
    End Sub

    ' Jedan korak provere baze: greska se upisuje u log, ostali koraci se izvrsavaju dalje.
    Private Sub IzvrsiPriPokretanju(opis As String, sql As String)
        Try
            Using command As New SqlCommand(sql, Veza)
                command.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            Log("ProveriIKreirajTabelu - " & opis & ": " & ex.Message)
        End Try
    End Sub

    Private Sub ProveriIKreirajTabeluKoraci()

        Dim createTableSQL As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FiskalniRacunPFR' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[FiskalniRacunPFR](
	                        [Prodavnica] [int] NULL,
	                        [Kasa] [int] NULL,
	                        [Broj] [int] NULL,
	                        [field] [nvarchar](250) NULL,
	                        [error] [nvarchar](250) NULL,
	                        [InvoiceNumber] [nvarchar](50) NULL,
	                        [sdcDateTime] [nvarchar](50) NULL,
	                        [invoiceCounter] [nvarchar](50) NULL,
	                        [verificationUrl] [nvarchar](max) NULL,
	                        [Status] [nvarchar](50) NULL,
	                        [Iznos] [decimal](10, 2) NULL,
                            [Refundacija] [bit] NULL,
	                        [Bekap] [bit] NULL)
            END"

        IzvrsiPriPokretanju("createTableSQL", createTableSQL)

        Dim createTableSQLKupci As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SifarnikKomitenti' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[SifarnikKomitenti](
	                        [Prodavnica] [int] NULL,
	                        [Sifra] [int] NULL,
	                        [Naziv] [nvarchar](250) NULL,
	                        [Adresa] [nvarchar](250) NULL,
	                        [Mesto] [nvarchar](250) NULL,
	                        [PIB] [nvarchar](50) NULL,
                            [StatusKupac] [bit] NULL,
                            [StatusDobavljac] [bit] NULL,
                            [Pasivan] [bit] NULL,
	                        [Bekap] [bit] NULL)
            END"

        IzvrsiPriPokretanju("createTableSQLKupci", createTableSQLKupci)

        Dim createTableKasiri As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'SifarnikKasira' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[SifarnikKasira](
	                        [Prodavnica] [int] NULL,
	                        [Sifra] [int] NULL,
	                        [Ime] [nvarchar](100) NULL,
	                        [Lozinka] [nvarchar](20) NULL,
	                        [Pasivan] [bit] NULL)
            END"

        IzvrsiPriPokretanju("createTableKasiri", createTableKasiri)

        ' Fiksni popusti artikala - lokalna kopija tabele ArtikliPopust iz baze prodavnice,
        ' ista polja kao u glavnoj bazi. Na kasi VremeSinhronizacije = kada je kasa preuzela popust.
        Dim createTableArtikliPopust As String = "IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ArtikliPopust' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE [dbo].[ArtikliPopust](
	                        [Prodavnica] [int] NOT NULL,
	                        [SifraArtikla] [int] NOT NULL,
	                        [Cena] [decimal](10, 2) NULL,
	                        [Rabat] [decimal](10, 2) NULL,
	                        [ProdajnaCena] [decimal](10, 2) NULL,
	                        [Aktivacija] [datetime] NULL,
	                        [Aktivan] [bit] NOT NULL DEFAULT (0),
	                        [VremeSinhronizacije] [datetime] NULL,
	                        CONSTRAINT [PK_ArtikliPopust] PRIMARY KEY ([Prodavnica], [SifraArtikla]))
            END"

        IzvrsiPriPokretanju("createTableArtikliPopust", createTableArtikliPopust)

        ' Uskladjivanje ranije napravljene tabele sa glavnom bazom:
        ' ProdCena -> ProdajnaCena, bez kolone Id, decimal(10,2).
        ' Greska ovde ne sme da zaustavi pokretanje kase - samo se upisuje u log.
        Dim uskladiArtikliPopust As String = "
            IF COL_LENGTH('dbo.ArtikliPopust', 'ProdCena') IS NOT NULL AND COL_LENGTH('dbo.ArtikliPopust', 'ProdajnaCena') IS NULL
                EXEC sp_rename 'dbo.ArtikliPopust.ProdCena', 'ProdajnaCena', 'COLUMN';

            IF COL_LENGTH('dbo.ArtikliPopust', 'Id') IS NOT NULL
                ALTER TABLE dbo.ArtikliPopust DROP COLUMN Id;

            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.ArtikliPopust')
                       AND name = 'Cena' AND (precision <> 10 OR scale <> 2))
                ALTER TABLE dbo.ArtikliPopust ALTER COLUMN Cena decimal(10, 2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.ArtikliPopust')
                       AND name = 'Rabat' AND (precision <> 10 OR scale <> 2))
                ALTER TABLE dbo.ArtikliPopust ALTER COLUMN Rabat decimal(10, 2) NULL;
            IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.ArtikliPopust')
                       AND name = 'ProdajnaCena' AND (precision <> 10 OR scale <> 2))
                ALTER TABLE dbo.ArtikliPopust ALTER COLUMN ProdajnaCena decimal(10, 2) NULL;"

        Try
            Using command As New SqlCommand(uskladiArtikliPopust, Veza)
                command.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            Log("Uskladjivanje tabele ArtikliPopust: " & ex.Message)
        End Try

        Dim kreirajKolonu As String = "IF NOT EXISTS ( SELECT 1 FROM sys.columns c INNER JOIN sys.tables t ON c.object_id = t.object_id
								INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
								WHERE t.name = 'FiskalniRacun'
								AND s.name = 'dbo'
								AND c.name = 'Kasir' )
                BEGIN
								ALTER TABLE [dbo].[FiskalniRacun]
								ADD [Kasir] INT NULL DEFAULT (0);

								END"

        IzvrsiPriPokretanju("kreirajKolonu", kreirajKolonu)

        Dim updateKasira As String = "UPDATE [dbo].[FiskalniRacun]
                                SET [Kasir] = 0
                                WHERE [Kasir] IS NULL"

        IzvrsiPriPokretanju("updateKasira", updateKasira)

        Dim updatePIB As String = $"UPDATE [dbo].[SifarnikVrstaIdentifikacije]
                                SET [Naziv] = '{PIB}' WHERE [Sifra] = 10"

        IzvrsiPriPokretanju("updatePIB", updatePIB)

        ' Izvor rabata na stavci, tekst: Bez popusta / Akcija / Rabat / Rabat na sve / Vaučer (kasnije lojalnost)
        ' Ista kolona kao u bazi prodavnice (skript 03). Stara brojcana kolona (0/1) se prevodi u tekst.
        Dim kreirajIzvorRabata As String = "IF COL_LENGTH('dbo.FiskalniRacunStavke', 'IzvorRabata') IS NULL
                ALTER TABLE dbo.FiskalniRacunStavke
                    ADD IzvorRabata nvarchar(20) NOT NULL CONSTRAINT DF_FiskalniRacunStavke_IzvorRabata DEFAULT (N'Bez popusta') WITH VALUES;
            ELSE IF EXISTS (SELECT 1 FROM sys.columns c INNER JOIN sys.types ty ON c.user_type_id = ty.user_type_id
                            WHERE c.object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND c.name = 'IzvorRabata' AND ty.name <> 'nvarchar')
            BEGIN
                DECLARE @df sysname;
                SELECT @df = dc.name FROM sys.default_constraints dc
                    INNER JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
                    WHERE dc.parent_object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND c.name = 'IzvorRabata';
                IF @df IS NOT NULL EXEC('ALTER TABLE dbo.FiskalniRacunStavke DROP CONSTRAINT [' + @df + ']');
                EXEC('ALTER TABLE dbo.FiskalniRacunStavke ALTER COLUMN IzvorRabata nvarchar(20) NOT NULL');
                EXEC('UPDATE dbo.FiskalniRacunStavke SET IzvorRabata = CASE IzvorRabata WHEN ''1'' THEN N''Akcija'' ELSE N''Bez popusta'' END');
                EXEC('ALTER TABLE dbo.FiskalniRacunStavke ADD CONSTRAINT DF_FiskalniRacunStavke_IzvorRabata DEFAULT (N''Bez popusta'') FOR IzvorRabata');
            END"

        Try
            Using command As New SqlCommand(kreirajIzvorRabata, Veza)
                command.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            Log("Uskladjivanje kolone IzvorRabata: " & ex.Message)
        End Try

        ' Lojalnost: iste tabele kao u bazi prodavnice (skriptovi 04-07), da kasa radi i bez servera.
        ' ID-jevi dolaze sa servera (bez IDENTITY). Popunjava ih SinhronizujLoyalty; LoyaltyRacuni puni i sama kasa.
        ' Starija LoyaltyRacuni (13.11.2026 bez Tokeni, ili prva verzija od 14.11. bez Kasir) se dopunjuje kolonama
        ' koje nedostaju. Ranije se tabela brisala i pravila ponovo, pa su se gubili racuni koje server jos nije primio
        ' (Bekap = 0) i racuni ove kase (sinhronizacija ih ne vraca ako vec postoje lokalno).
        ' Kasir: podrazumevano 0 (kao u FiskalniRacun), nikad NULL.
        Dim uskladiLoyaltyRacuni As String = "SET XACT_ABORT ON;
            IF OBJECT_ID('dbo.LoyaltyRacuni', 'U') IS NOT NULL
            BEGIN
                BEGIN TRANSACTION;
                DECLARE @preracunaj bit = 0;

                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Datum') IS NULL
                    ALTER TABLE dbo.LoyaltyRacuni ADD Datum date NULL;
                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Bekap') IS NULL
                    ALTER TABLE dbo.LoyaltyRacuni ADD Bekap bit NOT NULL CONSTRAINT DF_LoyaltyRacuni_Bekap DEFAULT (0);
                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Transakcija') IS NULL
                BEGIN
                    ALTER TABLE dbo.LoyaltyRacuni ADD Transakcija int NOT NULL CONSTRAINT DF_LoyaltyRacuni_Transakcija DEFAULT (1);
                    SET @preracunaj = 1;
                END
                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Iznos') IS NULL
                BEGIN
                    ALTER TABLE dbo.LoyaltyRacuni ADD Iznos decimal(18,2) NOT NULL CONSTRAINT DF_LoyaltyRacuni_Iznos DEFAULT (0);
                    SET @preracunaj = 1;
                END
                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Tokeni') IS NULL
                BEGIN
                    ALTER TABLE dbo.LoyaltyRacuni ADD Tokeni int NOT NULL CONSTRAINT DF_LoyaltyRacuni_Tokeni DEFAULT (0);
                    SET @preracunaj = 1;
                END

                IF COL_LENGTH('dbo.LoyaltyRacuni', 'Kasir') IS NULL
                    ALTER TABLE dbo.LoyaltyRacuni ADD Kasir int NOT NULL CONSTRAINT DF_LoyaltyRacuni_Kasir DEFAULT (0);
                ELSE IF COLUMNPROPERTY(OBJECT_ID('dbo.LoyaltyRacuni'), 'Kasir', 'AllowsNull') = 1
                BEGIN
                    EXEC('UPDATE dbo.LoyaltyRacuni SET Kasir = 0 WHERE Kasir IS NULL');
                    IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID('dbo.LoyaltyRacuni')
                                   AND parent_column_id = COLUMNPROPERTY(OBJECT_ID('dbo.LoyaltyRacuni'), 'Kasir', 'ColumnId'))
                        EXEC('ALTER TABLE dbo.LoyaltyRacuni ADD CONSTRAINT DF_LoyaltyRacuni_Kasir DEFAULT (0) FOR Kasir');
                    EXEC('ALTER TABLE dbo.LoyaltyRacuni ALTER COLUMN Kasir int NOT NULL');
                END

                -- nove kolone su dobile podrazumevane vrednosti: iznos i tokeni racuna ove kase se racunaju iz
                -- lokalnih stavki (isto pravilo kao IzracunajTokeneRacuna) i ponovo salju serveru (Bekap = 0).
                -- Racune drugih kasa sinhronizacija ionako upisuje preko postojecih.
                IF @preracunaj = 1
                    EXEC('UPDATE lr SET
                            Transakcija = CASE WHEN fr.Transakcija = 2 THEN 2 ELSE lr.Transakcija END,
                            Iznos = CASE WHEN fr.Transakcija = 2 OR lr.Transakcija = 2 THEN ABS(s.Iznos) ELSE s.Iznos END,
                            Tokeni = CASE WHEN ISNULL(fr.VrstaRacuna, 1) <> 1 OR ISNULL(fr.Fiskalizovano, 0) = 0 THEN 0
                                          WHEN fr.Transakcija = 2 OR lr.Transakcija = 2 THEN -CAST(FLOOR(ABS(s.Iznos)) AS int)
                                          ELSE CAST(SIGN(s.Iznos) * FLOOR(ABS(s.Iznos)) AS int) END,
                            Bekap = 0
                        FROM dbo.LoyaltyRacuni lr
                        CROSS APPLY (SELECT TOP 1 f.Transakcija, f.VrstaRacuna, f.Fiskalizovano FROM dbo.FiskalniRacun f
                                     WHERE f.Prodavnica = lr.Prodavnica AND f.Kasa = lr.Kasa AND f.Broj = lr.Broj) fr
                        CROSS APPLY (SELECT CAST(ISNULL(SUM(st.Iznos), 0) AS decimal(18,2)) AS Iznos FROM dbo.FiskalniRacunStavke st
                                     WHERE st.Prodavnica = lr.Prodavnica AND st.Kasa = lr.Kasa AND st.Broj = lr.Broj AND st.Brisanje = 0) s');

                COMMIT TRANSACTION;
            END"

        Try
            Using command As New SqlCommand(uskladiLoyaltyRacuni, Veza)
                command.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            Log("Uskladjivanje tabele LoyaltyRacuni: " & ex.Message)
        End Try

        Dim kreirajLoyalty As String = "IF OBJECT_ID('dbo.LoyaltyRacuni', 'U') IS NULL
                CREATE TABLE dbo.LoyaltyRacuni (
                    Prodavnica     int           NOT NULL,
                    Kasa           int           NOT NULL,
                    Broj           int           NOT NULL,
                    KupacID        int           NOT NULL,
                    LoyaltyKod     nvarchar(20)  NULL,
                    LoyaltyNivo    nvarchar(20)  NULL,
                    LoyaltyPopust  decimal(5,2)  NULL,
                    Bekap          bit           NOT NULL CONSTRAINT DF_LoyaltyRacuni_Bekap DEFAULT (0),
                    Datum          date          NULL,
                    Transakcija    int           NOT NULL CONSTRAINT DF_LoyaltyRacuni_Transakcija DEFAULT (1),
                    Iznos          decimal(18,2) NOT NULL CONSTRAINT DF_LoyaltyRacuni_Iznos DEFAULT (0),
                    Tokeni         int           NOT NULL CONSTRAINT DF_LoyaltyRacuni_Tokeni DEFAULT (0),
                    Kasir          int           NOT NULL CONSTRAINT DF_LoyaltyRacuni_Kasir DEFAULT (0),
                    CONSTRAINT PK_LoyaltyRacuni PRIMARY KEY (Prodavnica, Kasa, Broj)
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyRacuni') AND name = 'IX_LoyaltyRacuni_Kupac')
                CREATE INDEX IX_LoyaltyRacuni_Kupac ON dbo.LoyaltyRacuni (KupacID, Datum);
            -- samo na kasi: kupac uklonjen sa racuna, a server to jos nije primio (salje se ponovo pri startu)
            IF OBJECT_ID('dbo.LoyaltyRacuniBrisanja', 'U') IS NULL
                CREATE TABLE dbo.LoyaltyRacuniBrisanja (
                    ID          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyRacuniBrisanja PRIMARY KEY,
                    Prodavnica  int           NOT NULL,
                    Kasa        int           NOT NULL,
                    Broj        int           NOT NULL,
                    LoyaltyKod  nvarchar(20)  NULL,
                    Vreme       datetime      NOT NULL CONSTRAINT DF_LoyaltyRacuniBrisanja_Vreme DEFAULT (GETDATE())
                );
            IF OBJECT_ID('dbo.LoyaltyPeriodi', 'U') IS NULL
                CREATE TABLE dbo.LoyaltyPeriodi (
                    ID          int           NOT NULL CONSTRAINT PK_LoyaltyPeriodi PRIMARY KEY,
                    Prodavnica  int           NOT NULL,
                    DatumOd     date          NOT NULL,
                    DatumDo     date          NOT NULL,
                    Korisnik    nvarchar(50)  NULL,
                    VremeUnosa  datetime      NOT NULL CONSTRAINT DF_LoyaltyPeriodi_VremeUnosa DEFAULT (GETDATE()),
                    VremeIzmene datetime      NULL,
                    Bekap       bit           NOT NULL CONSTRAINT DF_LoyaltyPeriodi_Bekap DEFAULT (0)
                );
            IF OBJECT_ID('dbo.LoyaltyNivoi', 'U') IS NULL
                CREATE TABLE dbo.LoyaltyNivoi (
                    ID          int           NOT NULL CONSTRAINT PK_LoyaltyNivoi PRIMARY KEY,
                    Prodavnica  int           NOT NULL,
                    PeriodID    int           NULL,
                    Redosled    tinyint       NOT NULL,
                    Naziv       nvarchar(20)  NOT NULL,
                    PragTokena  int           NOT NULL,
                    Popust      decimal(5,2)  NOT NULL,
                    VaziOd      datetime      NOT NULL,
                    Aktivan     bit           NOT NULL CONSTRAINT DF_LoyaltyNivoi_Aktivan DEFAULT (1),
                    Korisnik    nvarchar(50)  NULL,
                    VremeUnosa  datetime      NOT NULL CONSTRAINT DF_LoyaltyNivoi_VremeUnosa DEFAULT (GETDATE()),
                    Bekap       bit           NOT NULL CONSTRAINT DF_LoyaltyNivoi_Bekap DEFAULT (0)
                );
            IF OBJECT_ID('dbo.LoyaltyKupci', 'U') IS NULL
                CREATE TABLE dbo.LoyaltyKupci (
                    ID                 int           NOT NULL CONSTRAINT PK_LoyaltyKupci PRIMARY KEY,
                    Prodavnica         int           NOT NULL,
                    LoyaltyKod         nvarchar(20)  NOT NULL,
                    Ime                nvarchar(50)  NULL,
                    Prezime            nvarchar(50)  NULL,
                    Telefon            nvarchar(30)  NULL,
                    Email              nvarchar(100) NULL,
                    DatumRegistracije  datetime      NOT NULL CONSTRAINT DF_LoyaltyKupci_DatumRegistracije DEFAULT (GETDATE()),
                    SaglasnostDatum    datetime      NULL,
                    SaglasnostVerzija  nvarchar(20)  NULL,
                    Aktivan            bit           NOT NULL CONSTRAINT DF_LoyaltyKupci_Aktivan DEFAULT (1),
                    Anonimizovan       bit           NOT NULL CONSTRAINT DF_LoyaltyKupci_Anonimizovan DEFAULT (0),
                    Korisnik           nvarchar(50)  NULL,
                    VremeIzmene        datetime      NULL,
                    Bekap              bit           NOT NULL CONSTRAINT DF_LoyaltyKupci_Bekap DEFAULT (0)
                );
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyKupci') AND name = 'IX_LoyaltyKupci_LoyaltyKod')
                CREATE INDEX IX_LoyaltyKupci_LoyaltyKod ON dbo.LoyaltyKupci (LoyaltyKod);"
        Try
            Using command As New SqlCommand(kreirajLoyalty, Veza)
                command.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            Log("Kreiranje loyalty tabela: " & ex.Message)
        End Try

        'indeksiranje tabela
        Dim IndexSifarnikArtikli As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.SifarnikArtikli') AND ic.key_ordinal = 1 AND c.name = 'Sifra') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX SifarnikArtikli_Sifra 
                                ON dbo.SifarnikArtikli (Sifra)
                                END"

        IzvrsiPriPokretanju("IndexSifarnikArtikli", IndexSifarnikArtikli)

        Dim IndexLager As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.Lager') AND ic.key_ordinal = 1 AND c.name = 'SifraArtikla') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX Lager_SifraArtikla 
                                ON dbo.Lager (SifraArtikla)
                                END"

        IzvrsiPriPokretanju("IndexLager", IndexLager)

        Dim IndexFiskalniRacun As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacun') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacun_Broj 
                                ON dbo.FiskalniRacun (Broj)
                                END"

        IzvrsiPriPokretanju("IndexFiskalniRacun", IndexFiskalniRacun)

        Dim IndexFiskalniRacunStavkeBroj As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunStavke_Broj 
                                ON dbo.FiskalniRacunStavke (Broj)
                                END"

        IzvrsiPriPokretanju("IndexFiskalniRacunStavkeBroj", IndexFiskalniRacunStavkeBroj)

        Dim IndexFiskalniRacunStavkeSifra As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunStavke') AND ic.key_ordinal = 1 AND c.name = 'SifraArtikla') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunStavke_SifraArtikla 
                                ON dbo.FiskalniRacunStavke (SifraArtikla)
                                END"

        IzvrsiPriPokretanju("IndexFiskalniRacunStavkeSifra", IndexFiskalniRacunStavkeSifra)

        Dim IndexFiskalniRacunPFR As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunPFR') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunPFR_Broj 
                                ON dbo.FiskalniRacunPFR (Broj)
                                END"

        IzvrsiPriPokretanju("IndexFiskalniRacunPFR", IndexFiskalniRacunPFR)

        Dim IndexFiskalniRacunVrstePlacanja As String = "IF NOT EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic 
                                ON i.object_id = ic.object_id AND i.index_id = ic.index_id 
                                INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id 
                                WHERE i.object_id = OBJECT_ID('dbo.FiskalniRacunVrstePlacanja') AND ic.key_ordinal = 1 AND c.name = 'Broj') 
                BEGIN 
                                CREATE NONCLUSTERED INDEX FiskalniRacunVrstePlacanja_Broj 
                                ON dbo.FiskalniRacunVrstePlacanja (Broj)
                                END"

        IzvrsiPriPokretanju("IndexFiskalniRacunVrstePlacanja", IndexFiskalniRacunVrstePlacanja)
    End Sub


#Region "Update APplication"
    'Private Async Function CheckForUpdatesAsync() As Task

    '    ApiBaseUrl = "http://185.190.153.249:7270/Maloprodaja/api" 'GetSetting(My.Application.Info.Title, "Settings", "KonekcijaAPI", "http://185.190.153.249:7270/Maloprodaja/api")
    '    _updateService = New UpdateService(ApiBaseUrl, AppName)
    '    Try
    '        Dim version As Version = Assembly.GetExecutingAssembly().GetName().Version
    '        UpdateResult = Await _updateService.CheckForUpdatesAsync(version)

    '        If UpdateResult.UpdateAvailable Then

    '            ' Show update dialog
    '            Dim dialog = New winUpdate()
    '            If dialog.ShowDialog() = True Then
    '                If File.Exists("Update_Agent.exe") = False Then
    '                    _updateService.DownloadFile("ftp_user", "Dimitrije32!", "Update_Agent.exe")
    '                End If

    '                Dim startInfo = New ProcessStartInfo With {
    '                                                            .FileName = "Update_Agent.exe",
    '                                                            .UseShellExecute = True,
    '                                                            .Arguments = "--updated" ' Optional flag to handle post-update
    '                                                          }

    '                ' Step 4: Start update_agent
    '                Process.Start(startInfo)


    '                ' User accepted the update
    '                'Dim progressDialog = New winProgress()
    '                'progressDialog.Show()

    '                'Dim progress = New Progress(Of Double)(Sub(p) progressDialog.ProgressValue = p)
    '                'Try
    '                '    '_updateService.DownloadReleaseNotes("ftp_user", "Dimitrije32!", AppName)
    '                '    Dim success = Await _updateService.DownloadAndApplyUpdateAsync(UpdateResult, progress)

    '                '    If success Then
    '                '        progressDialog.Close()
    '                '        MessageBox.Show(Recnik.DajRec("Nova verzija instalisana. Restartujte aplikaciju.", Kineski))
    '                '        'App.Current.Shutdown();
    '                '    End If
    '                'Catch ex As Exception
    '                '    progressDialog.Close()
    '                '    MessageBox.Show(Recnik.DajRec($"Greska: {ex.Message}", Kineski))
    '                '    Debug.WriteLine(Recnik.DajRec($"Greska prilikom instalacije nove verzije: {ex.Message}", Kineski))
    '                'End Try
    '            ElseIf UpdateResult.IsMandatory Then
    '                MessageBox.Show(Recnik.DajRec("Ovo azuriranje je obavezno. Aplikacija ce se zatvoriti.", Kineski))
    '                End
    '            End If
    '        End If
    '    Catch ex As Exception
    '        ' Log error but don't prevent app from running
    '        Debug.WriteLine(Recnik.DajRec($"Provera nove verzije nije uspela: {ex.Message}", Kineski))
    '    End Try

    '    'Dim login = New FrmLogIn()
    '    ''If login.ShowDialog() = DialogResult.OK Then
    '    '    ' If login successful, show main form
    '    '    Dim main = New FrmLogIn()
    '    '    main.Show()
    '    'Else
    '    '    End ' Exit app if login failed
    '    'End If

    'End Function

#End Region


End Class

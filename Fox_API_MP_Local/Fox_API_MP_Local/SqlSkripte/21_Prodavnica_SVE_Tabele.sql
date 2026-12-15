-- FOX 4.0.0 - BAZA PRODAVNICE (FOXTECH_MP): SVE nove tabele, kolone, pogledi i trigeri u jednom skriptu.
-- Spojeni skriptovi 00, 01, 02, 03, 04, 05, 06, 07, 08 i 12, tim redom, bez izmena (svaki je poseban blok, odvojen sa GO).
-- Posle ovoga pustiti 20_Prevodi_SVI_Prodavnica.sql.
-- VAZNO: skript sadrzi nasa slova - pustiti iz SSMS-a ili sa sqlcmd -f 65001 (UTF-8).
-- Pravi samo ono sto nedostaje - moze da se pusti vise puta, i na bazi gde su neki od skriptova vec pusteni.
-- U SSMS-u prvo izabrati bazu prodavnice (skript nema USE).

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ====================================================================================================
-- ===== 00_ArtikliPopust.sql
-- ====================================================================================================
PRINT '>>> 00_ArtikliPopust.sql';
GO
-- FOX lojalnost - BAZA PRODAVNICE (FOXTECH_MP): tabela fiksnih popusta artikala (Akcije artikala).
-- Pusta se PRVI, pre skripta 01. U razvojnoj bazi tabelu je rucno napravila korisnica (06.11.2026),
-- pa za nju do sada nije bilo skripta - u novom okruzenju bez ovoga Akcije artikala i popusti na kasama ne rade.
-- Kolone su iste kao u razvojnoj bazi i na kasi (Kasa pravi svoju kopiju sama).
-- Kljuc je Prodavnica + SifraArtikla (jedan red po artiklu, zapisi se ne brisu - iskljucuju se kolonom Aktivan).
-- Ako tabela vec postoji, skript je NE menja. Moze da se pusti vise puta.

SET NOCOUNT ON;

IF OBJECT_ID('dbo.ArtikliPopust', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ArtikliPopust (
        Prodavnica           int            NOT NULL,
        SifraArtikla         int            NOT NULL,
        Cena                 decimal(10, 2) NULL,
        Rabat                decimal(10, 2) NULL,
        ProdajnaCena         decimal(10, 2) NULL,
        Aktivacija           datetime       NULL,
        Aktivan              bit            NOT NULL CONSTRAINT DF_ArtikliPopust_Aktivan DEFAULT (0),
        VremeSinhronizacije  datetime       NULL,
        CONSTRAINT PK_ArtikliPopust PRIMARY KEY (Prodavnica, SifraArtikla)
    );
    PRINT 'Tabela ArtikliPopust napravljena.';
END
ELSE
    PRINT 'Tabela ArtikliPopust vec postoji - nije menjana.';
GO

-- ====================================================================================================
-- ===== 01_ArtikliPopustIstorija.sql
-- ====================================================================================================
PRINT '>>> 01_ArtikliPopustIstorija.sql';
GO
-- Istorija izmena fiksnog popusta (tabela ArtikliPopust)
-- Jedan red za svaku izmenu: kreiranje, izmena vrednosti, ukljucivanje / iskljucivanje.
-- Cuvaju se vrednosti posle izmene i vrednosti pre izmene (Stara*), da bi se kasnije mogla napraviti nivelacija.
-- Upisuje je MPLocal API u istoj transakciji u kojoj menja ArtikliPopust.

IF OBJECT_ID('dbo.ArtikliPopustIstorija', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.ArtikliPopustIstorija (
		ID                  int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ArtikliPopustIstorija PRIMARY KEY,
		Prodavnica          int           NOT NULL,
		SifraArtikla        int           NOT NULL,
		VremeIzmene         datetime      NOT NULL CONSTRAINT DF_ArtikliPopustIstorija_VremeIzmene DEFAULT (GETDATE()),
		VrstaIzmene         nvarchar(20)  NOT NULL,   -- KREIRANJE, IZMENA, UKLJUCEN, ISKLJUCEN
		Korisnik            nvarchar(50)  NULL,

		-- vrednosti posle izmene
		Cena                decimal(10,2) NULL,
		Rabat               decimal(10,2) NULL,
		ProdajnaCena        decimal(10,2) NULL,
		Aktivacija          datetime      NULL,
		Aktivan             bit           NOT NULL,

		-- vrednosti pre izmene (NULL kod kreiranja)
		StaraCena           decimal(10,2) NULL,
		StariRabat          decimal(10,2) NULL,
		StaraProdajnaCena   decimal(10,2) NULL,
		StaraAktivacija     datetime      NULL,
		StariAktivan        bit           NULL
	);

	CREATE INDEX IX_ArtikliPopustIstorija_Artikal
		ON dbo.ArtikliPopustIstorija (Prodavnica, SifraArtikla, VremeIzmene DESC);
END
GO
GO

-- ====================================================================================================
-- ===== 02_PreuzetiArtikliPopust.sql
-- ====================================================================================================
PRINT '>>> 02_PreuzetiArtikliPopust.sql';
GO
-- FOX lojalnost - korak 3: sinhronizacija popusta na kase
-- Baza prodavnice (FOXTECH_MP na serveru prodavnice, ne na kasi).
-- Evidencija koja kasa je preuzela koji popust (po uzoru na PreuzetiNoviArtikli).
-- Kad se popust izmeni (ArtikliPopust), API brise potvrde za taj artikal,
-- pa ga sve kase ponovo preuzimaju.

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'PreuzetiArtikliPopust' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE dbo.PreuzetiArtikliPopust (
        Prodavnica       int      NOT NULL,
        SifraArtikla     int      NOT NULL,
        Kasa             int      NOT NULL,
        VremePreuzimanja datetime NOT NULL CONSTRAINT DF_PreuzetiArtikliPopust_Vreme DEFAULT (GETDATE()),
        CONSTRAINT PK_PreuzetiArtikliPopust PRIMARY KEY (Prodavnica, SifraArtikla, Kasa)
    );
END
GO
GO

-- ====================================================================================================
-- ===== 03_FiskalniRacunStavke_IzvorRabata.sql
-- ====================================================================================================
PRINT '>>> 03_FiskalniRacunStavke_IzvorRabata.sql';
GO
-- FOX lojalnost - korak 4: primena fiksnog popusta na racunu
-- Baza prodavnice (FOXTECH_MP). Kolona postoji i na lokalnoj bazi kase (Kasa je sama dodaje / uskladjuje).
-- IzvorRabata (nvarchar(20)) - odakle je rabat na stavci:
--   'Bez popusta'  - redovna cena
--   'Akcija'       - fiksni popust iz ArtikliPopust
--   'Rabat'        - kasir rucno uneo rabat ili cenu
--   'Rabat na sve' - rabat na ceo racun
--   'Vaučer'       - vaucer rasporedjen na stavke
--   kasnije: lojalnost
-- Napomena: API (Fox_API_MP_Local) pri pokretanju sam dodaje ovu kolonu ako ne postoji,
-- skript je ovde da bi izmena baze bila zabelezena i mogla da se pusti rucno.
-- Ako kolona vec postoji kao broj (prva verzija: 0 = nema, 1 = akcija), skript je prevodi u tekst.

IF COL_LENGTH('dbo.FiskalniRacunStavke', 'IzvorRabata') IS NULL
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
END
GO
GO

-- ====================================================================================================
-- ===== 04_LoyaltyNivoi.sql
-- ====================================================================================================
PRINT '>>> 04_LoyaltyNivoi.sql';
GO
-- FOX lojalnost - Faza 2, korak 1: obracunski periodi i nivoi lojalnosti (SILVER / GOLD / PLATINUM)
-- Baza prodavnice (FOXTECH_MP).
--
-- LoyaltyPeriodi: obracunski periodi prodavnice (DatumOd - DatumDo, bez preklapanja).
--   Podrazumevano dva perioda godisnje: 01.01-30.06 i 01.07-31.12. API ih sam pravi kad za tekucu
--   godinu nema nijednog perioda (nivoi se prepisuju iz poslednjeg perioda).
--   Pravila izmene (potvrdila korisnica 13.11.2026): zavrsen period je zakljucan; tekucem periodu moze
--   da se promeni samo DatumDo (ne pre danasnjeg dana); buduci period moze da se menja i brise.
--
-- LoyaltyNivoi: nivoi za period. Jedan red = jedan nivo u jednoj verziji pravila za period.
--   Promena ne menja postojece redove: API upisuje novu verziju (sva tri nivoa) sa istim VaziOd.
--   Vazeci nivoi perioda = verzija sa najvecim VaziOd za taj PeriodID.
--
-- Pravilo vazenja nivoa (izmena korisnice 14.11.2026): tokeni vaze samo u tekucem periodu (na kraju
--   perioda se vracaju na nulu); nivo i popust zavise samo od tokena tekuceg perioda i vaze odmah po
--   prelasku praga, do kraja perioda. (13.11.2026 je vazilo "bolji od nivoa proslog i tekuceg perioda".)

IF OBJECT_ID('dbo.LoyaltyPeriodi', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyPeriodi (
		ID          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyPeriodi PRIMARY KEY,
		Prodavnica  int           NOT NULL,
		DatumOd     date          NOT NULL,
		DatumDo     date          NOT NULL,
		Korisnik    nvarchar(50)  NULL,
		VremeUnosa  datetime      NOT NULL CONSTRAINT DF_LoyaltyPeriodi_VremeUnosa DEFAULT (GETDATE()),
		VremeIzmene datetime      NULL,
		Bekap       bit           NOT NULL CONSTRAINT DF_LoyaltyPeriodi_Bekap DEFAULT (0),
		CONSTRAINT CK_LoyaltyPeriodi_Datumi CHECK (DatumOd <= DatumDo)
	);

	CREATE INDEX IX_LoyaltyPeriodi_Prodavnica_DatumOd
		ON dbo.LoyaltyPeriodi (Prodavnica, DatumOd);
END
GO

IF OBJECT_ID('dbo.LoyaltyNivoi', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyNivoi (
		ID          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyNivoi PRIMARY KEY,
		Prodavnica  int           NOT NULL,
		PeriodID    int           NULL,       -- LoyaltyPeriodi.ID
		Redosled    tinyint       NOT NULL,   -- 1 = SILVER, 2 = GOLD, 3 = PLATINUM
		Naziv       nvarchar(20)  NOT NULL,
		PragTokena  int           NOT NULL,   -- 1 token = 1 dinar placen
		Popust      decimal(5,2)  NOT NULL,   -- procenat
		VaziOd      datetime      NOT NULL,   -- vreme snimanja verzije
		Aktivan     bit           NOT NULL CONSTRAINT DF_LoyaltyNivoi_Aktivan DEFAULT (1),
		Korisnik    nvarchar(50)  NULL,
		VremeUnosa  datetime      NOT NULL CONSTRAINT DF_LoyaltyNivoi_VremeUnosa DEFAULT (GETDATE()),
		Bekap       bit           NOT NULL CONSTRAINT DF_LoyaltyNivoi_Bekap DEFAULT (0)
	);
END
GO

-- Starija verzija tabele (13.11.2026 pre podne) nije imala PeriodID
IF COL_LENGTH('dbo.LoyaltyNivoi', 'PeriodID') IS NULL
	ALTER TABLE dbo.LoyaltyNivoi ADD PeriodID int NULL;
GO

IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoyaltyNivoi_Prodavnica_VaziOd' AND object_id = OBJECT_ID('dbo.LoyaltyNivoi'))
	DROP INDEX IX_LoyaltyNivoi_Prodavnica_VaziOd ON dbo.LoyaltyNivoi;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_LoyaltyNivoi_PeriodID_VaziOd' AND object_id = OBJECT_ID('dbo.LoyaltyNivoi'))
	CREATE INDEX IX_LoyaltyNivoi_PeriodID_VaziOd ON dbo.LoyaltyNivoi (PeriodID, VaziOd DESC, Redosled);
GO

-- Prebacivanje nivoa snimljenih bez perioda:
-- prodavnica dobija dva perioda godine u kojoj su nivoi snimljeni, i ti nivoi vaze za oba perioda.
IF EXISTS (SELECT 1 FROM dbo.LoyaltyNivoi WHERE PeriodID IS NULL)
BEGIN
	SET XACT_ABORT ON;
	BEGIN TRAN;

	DECLARE @Prodavnice TABLE (Prodavnica int, Godina int);
	INSERT INTO @Prodavnice
	SELECT Prodavnica, YEAR(MAX(VaziOd)) FROM dbo.LoyaltyNivoi WHERE PeriodID IS NULL GROUP BY Prodavnica;

	-- dva perioda godine (ako prodavnica nema nijedan period u toj godini)
	INSERT INTO dbo.LoyaltyPeriodi (Prodavnica, DatumOd, DatumDo, Korisnik)
	SELECT p.Prodavnica, x.Od, x.Do, N'SISTEM'
	FROM @Prodavnice p
	CROSS APPLY (VALUES (DATEFROMPARTS(p.Godina, 1, 1), DATEFROMPARTS(p.Godina, 6, 30)),
	                    (DATEFROMPARTS(p.Godina, 7, 1), DATEFROMPARTS(p.Godina, 12, 31))) x(Od, Do)
	WHERE NOT EXISTS (SELECT 1 FROM dbo.LoyaltyPeriodi lp WHERE lp.Prodavnica = p.Prodavnica
	                    AND lp.DatumOd <= DATEFROMPARTS(p.Godina, 12, 31) AND lp.DatumDo >= DATEFROMPARTS(p.Godina, 1, 1));

	-- poslednja verzija nivoa bez perioda kopira se u svaki period te godine koji jos nema nivoe
	INSERT INTO dbo.LoyaltyNivoi (Prodavnica, PeriodID, Redosled, Naziv, PragTokena, Popust, VaziOd, Aktivan, Korisnik, VremeUnosa, Bekap)
	SELECT n.Prodavnica, lp.ID, n.Redosled, n.Naziv, n.PragTokena, n.Popust, n.VaziOd, n.Aktivan, n.Korisnik, n.VremeUnosa, 0
	FROM dbo.LoyaltyNivoi n
	INNER JOIN @Prodavnice p ON p.Prodavnica = n.Prodavnica
	INNER JOIN dbo.LoyaltyPeriodi lp ON lp.Prodavnica = n.Prodavnica
	      AND lp.DatumOd <= DATEFROMPARTS(p.Godina, 12, 31) AND lp.DatumDo >= DATEFROMPARTS(p.Godina, 1, 1)
	WHERE n.PeriodID IS NULL
	  AND n.VaziOd = (SELECT MAX(VaziOd) FROM dbo.LoyaltyNivoi WHERE Prodavnica = n.Prodavnica AND PeriodID IS NULL)
	  AND NOT EXISTS (SELECT 1 FROM dbo.LoyaltyNivoi x WHERE x.PeriodID = lp.ID);

	DELETE FROM dbo.LoyaltyNivoi WHERE PeriodID IS NULL;

	COMMIT;
END
GO
GO

-- ====================================================================================================
-- ===== 05_LoyaltyKupci.sql
-- ====================================================================================================
PRINT '>>> 05_LoyaltyKupci.sql';
GO
-- FOX lojalnost - Faza 2, korak 2: kupci lojalnosti
-- Baza prodavnice (FOXTECH_MP).
--
-- LoyaltyKupci: jedan red = jedan kupac. Ne brise se: deaktiviran kupac ne dobija popust, ali racuni ostaju vezani.
--   LoyaltyKod = sadrzaj QR koda koji se skenira na kasi: FXK + sifra prodavnice (3 cifre) + ID (7 cifara),
--   npr. FXK0010000001. Bez slova Y i Z i bez specijalnih znakova (skener radi kao tastatura).
--   Obavezno: ime, prezime i telefon ili e-mail. Telefon i e-mail su jedinstveni u prodavnici
--   (API telefon cuva samo kao cifre, sa + na pocetku ako je unet; e-mail malim slovima).
--   Saglasnost (ZZPL): datum i verzija pristanka - obavezna pri unosu kupca.
--   Anonimizovan: za kasnije (brisanje licnih podataka na zahtev kupca, kupac i racuni ostaju).
--
-- LoyaltyKupciIstorija: svaka izmena kupca (kreiranje, izmena podataka, aktivacija, deaktivacija).
--   Upisuje je MPLocal API u istoj transakciji u kojoj menja LoyaltyKupci.
--   Opis sadrzi stare i nove vrednosti - pri anonimizaciji kupca brise se i Opis.

-- filtrirani indeksi (jedinstven telefon / e-mail) zahtevaju ova podesavanja
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.LoyaltyKupci', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyKupci (
		ID                 int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyKupci PRIMARY KEY,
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
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyKupci') AND name = 'UX_LoyaltyKupci_LoyaltyKod')
	CREATE UNIQUE INDEX UX_LoyaltyKupci_LoyaltyKod ON dbo.LoyaltyKupci (LoyaltyKod);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyKupci') AND name = 'UX_LoyaltyKupci_Telefon')
	CREATE UNIQUE INDEX UX_LoyaltyKupci_Telefon ON dbo.LoyaltyKupci (Prodavnica, Telefon) WHERE Telefon IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyKupci') AND name = 'UX_LoyaltyKupci_Email')
	CREATE UNIQUE INDEX UX_LoyaltyKupci_Email ON dbo.LoyaltyKupci (Prodavnica, Email) WHERE Email IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyKupci') AND name = 'IX_LoyaltyKupci_Prezime')
	CREATE INDEX IX_LoyaltyKupci_Prezime ON dbo.LoyaltyKupci (Prodavnica, Prezime, Ime);
GO

IF OBJECT_ID('dbo.LoyaltyKupciIstorija', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyKupciIstorija (
		ID           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyKupciIstorija PRIMARY KEY,
		KupacID      int           NOT NULL,   -- LoyaltyKupci.ID
		Prodavnica   int           NOT NULL,
		VremeIzmene  datetime      NOT NULL CONSTRAINT DF_LoyaltyKupciIstorija_VremeIzmene DEFAULT (GETDATE()),
		VrstaIzmene  nvarchar(20)  NOT NULL,   -- KREIRANJE, IZMENA, AKTIVIRAN, DEAKTIVIRAN
		Opis         nvarchar(1000) NULL,
		Korisnik     nvarchar(50)  NULL
	);

	CREATE INDEX IX_LoyaltyKupciIstorija_Kupac ON dbo.LoyaltyKupciIstorija (KupacID, VremeIzmene DESC);
END
GO
GO

-- ====================================================================================================
-- ===== 06_LoyaltyRacuni.sql
-- ====================================================================================================
PRINT '>>> 06_LoyaltyRacuni.sql';
GO
-- FOX lojalnost - Faza 2, korak 3: veza kupca i racuna, obracun tokena
-- Baza prodavnice (FOXTECH_MP).
--
-- LoyaltyRacuni: koji kupac je vezan za koji racun. Kljuc je isti kao u FiskalniRacun:
--   Prodavnica + Kasa + Broj (veza postoji i pre fiskalizacije i ostaje posle nje).
--   Pamti i nivo i popust kupca u trenutku kupovine (za kontrolu i reklamacije).
--   Upisuje je kasa kada se skenira kupac (Faza 3). FiskalniRacun se ne menja.
--
-- vLoyaltyTokeni: tokeni po racunu, racunaju se uvek iz samih racuna (ne prepisuju se), pa ne mogu da
--   se raziđu sa racunima. Pravila (potvrdila korisnica 13.11.2026):
--   - tokene donose samo racuni VrstaRacuna = 1 (Promet), Transakcija 1 = Prodaja (+) i 2 = Refundacija (-),
--     i fiskalizovani i nefiskalizovani; avans, kopija, predracun i obuka ne donose tokene
--   - 1 token = 1 dinar placen: FLOOR(zbir Iznos neobrisanih stavki racuna), posle svih popusta;
--     prodaja sa negativnim zbirom (storno unutar racuna) oduzima tokene
--   - refundacija: kupac i datum obracuna se uzimaju sa originalnog racuna (ReferentniDokument =
--     fiskalni broj originala, FiskalniRacunPFR.InvoiceNumber), pa se tokeni oduzimaju od perioda
--     u kom je roba kupljena; ako original nije pronadjen, koristi se kupac upisan na samoj refundaciji
--   - DatumObracuna odredjuje obracunski period (LoyaltyPeriodi)

IF OBJECT_ID('dbo.LoyaltyRacuni', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyRacuni (
		Prodavnica     int           NOT NULL,
		Kasa           int           NOT NULL,
		Broj           int           NOT NULL,
		KupacID        int           NOT NULL,   -- LoyaltyKupci.ID
		LoyaltyKod     nvarchar(20)  NULL,       -- kod kupca u trenutku kupovine
		LoyaltyNivo    nvarchar(20)  NULL,       -- nivo kupca u trenutku kupovine (NULL = bez nivoa)
		LoyaltyPopust  decimal(5,2)  NULL,       -- popust kupca u trenutku kupovine
		VremeUnosa     datetime      NOT NULL CONSTRAINT DF_LoyaltyRacuni_VremeUnosa DEFAULT (GETDATE()),
		Korisnik       nvarchar(50)  NULL,
		Bekap          bit           NOT NULL CONSTRAINT DF_LoyaltyRacuni_Bekap DEFAULT (0),
		CONSTRAINT PK_LoyaltyRacuni PRIMARY KEY (Prodavnica, Kasa, Broj)
	);

	CREATE INDEX IX_LoyaltyRacuni_Kupac ON dbo.LoyaltyRacuni (KupacID);
END
GO

-- (CREATE + ALTER umesto CREATE OR ALTER, da radi i na SQL Serveru starijem od 2016 SP1)
IF OBJECT_ID('dbo.vLoyaltyTokeni', 'V') IS NULL
	EXEC('CREATE VIEW dbo.vLoyaltyTokeni AS SELECT 1 AS Privremeno');
GO

ALTER VIEW dbo.vLoyaltyTokeni
AS
WITH Iznosi AS (
	SELECT Prodavnica, Kasa, Broj, SUM(Iznos) AS Iznos
	FROM dbo.FiskalniRacunStavke
	WHERE Brisanje = 0
	GROUP BY Prodavnica, Kasa, Broj
)
-- prodaje vezane za kupca (racun sa negativnim zbirom - storno unutar racuna - oduzima tokene)
SELECT lr.KupacID, f.Prodavnica, f.Kasa, f.Broj, f.Datum, f.Datum AS DatumObracuna,
       f.Transakcija, f.Fiskalizovano,
       CAST(ISNULL(i.Iznos, 0) AS decimal(18,2)) AS Iznos,
       CAST(SIGN(ISNULL(i.Iznos, 0)) * FLOOR(ABS(ISNULL(i.Iznos, 0))) AS int) AS Tokeni,
       lr.LoyaltyNivo, lr.LoyaltyPopust,
       CAST(NULL AS int) AS OriginalKasa, CAST(NULL AS int) AS OriginalBroj
FROM dbo.LoyaltyRacuni lr
INNER JOIN dbo.FiskalniRacun f ON f.Prodavnica = lr.Prodavnica AND f.Kasa = lr.Kasa AND f.Broj = lr.Broj
LEFT JOIN Iznosi i ON i.Prodavnica = f.Prodavnica AND i.Kasa = f.Kasa AND i.Broj = f.Broj
WHERE f.VrstaRacuna = 1 AND f.Transakcija = 1

UNION ALL

-- refundacije: kupac i period sa originalnog racuna
SELECT COALESCE(lo.KupacID, lr.KupacID) AS KupacID, f.Prodavnica, f.Kasa, f.Broj, f.Datum,
       COALESCE(fo.Datum, f.Datum) AS DatumObracuna,
       f.Transakcija, f.Fiskalizovano,
       CAST(ABS(ISNULL(i.Iznos, 0)) AS decimal(18,2)) AS Iznos,
       -CAST(FLOOR(ABS(ISNULL(i.Iznos, 0))) AS int) AS Tokeni,
       lr.LoyaltyNivo, lr.LoyaltyPopust,
       fo.Kasa AS OriginalKasa, fo.Broj AS OriginalBroj
FROM dbo.FiskalniRacun f
LEFT JOIN Iznosi i ON i.Prodavnica = f.Prodavnica AND i.Kasa = f.Kasa AND i.Broj = f.Broj
OUTER APPLY (SELECT TOP 1 p.Prodavnica, p.Kasa, p.Broj
             FROM dbo.FiskalniRacunPFR p
             WHERE ISNULL(f.ReferentniDokument, '') <> '' AND p.InvoiceNumber = f.ReferentniDokument
             ORDER BY CASE WHEN p.Prodavnica = f.Prodavnica THEN 0 ELSE 1 END) pfr
LEFT JOIN dbo.FiskalniRacun fo ON fo.Prodavnica = pfr.Prodavnica AND fo.Kasa = pfr.Kasa AND fo.Broj = pfr.Broj
LEFT JOIN dbo.LoyaltyRacuni lo ON lo.Prodavnica = fo.Prodavnica AND lo.Kasa = fo.Kasa AND lo.Broj = fo.Broj
LEFT JOIN dbo.LoyaltyRacuni lr ON lr.Prodavnica = f.Prodavnica AND lr.Kasa = f.Kasa AND lr.Broj = f.Broj
WHERE f.VrstaRacuna = 1 AND f.Transakcija = 2
  AND COALESCE(lo.KupacID, lr.KupacID) IS NOT NULL;
GO
GO

-- ====================================================================================================
-- ===== 07_LoyaltyKasaSinhronizacija.sql
-- ====================================================================================================
PRINT '>>> 07_LoyaltyKasaSinhronizacija.sql';
GO
-- FOX lojalnost - Faza 2, korak 5: loyalty podaci na kasi (rad bez servera prodavnice)
-- Baza prodavnice (FOXTECH_MP). Pustiti posle skripta 06.
--
-- Kasa cuva iste tabele kao server (LoyaltyPeriodi, LoyaltyNivoi, LoyaltyKupci, LoyaltyRacuni) i sama
-- racuna tokene, nivo i popust kupca. Preuzima ih kao ArtikliPopust: samo ono sto jos nema, pa potvrdi.
-- Odluke korisnice (14.11.2026):
--   - iznos i tokeni racuna se upisuju u LoyaltyRacuni; upisuje ih KASA (ima stavke racuna)
--   - tokeni vaze samo u tekucem periodu (na kraju perioda se vracaju na nulu);
--     nivo i popust kupca zavise samo od tokena tekuceg perioda; period se odredjuje po Datum
--   - kasa preuzima racune sa svih kasa prodavnice iz tekuceg perioda
--   - kupac se na kasi uvek trazi u lokalnoj bazi
--
-- LoyaltyRacuni (konacan izgled):
--   Prodavnica, Kasa, Broj   kljuc, isti kao u FiskalniRacun
--   KupacID, LoyaltyKod      kupac
--   LoyaltyNivo, LoyaltyPopust  nivo i popust kupca u trenutku kupovine
--   Datum                    datum izrade racuna (odredjuje obracunski period)
--   Transakcija              1 = prodaja, 2 = refundacija (kupac sa originalnog racuna)
--   Iznos, Tokeni            iznos racuna i tokeni (prodaja +, refundacija -; predracun/obuka = 0)
--   Kasir                    sifra kasira (kao FiskalniRacun.Kasir)
--   Bekap
-- Kada kasir ukloni kupca sa racuna, red se brise.
--
-- Potvrde preuzimanja (kao PreuzetiArtikliPopust):
--   PreuzetiLoyaltyPeriodi  jedna potvrda po kasi za sve periode i nivoe prodavnice (Verzija)
--   PreuzetiLoyaltyKupci    po kupcu i kasi (verzija = LoyaltyKupci.VremeIzmene)
--   PreuzetiLoyaltyRacuni   po racunu i kasi (RacunKasa + Broj = racun, Kasa = kasa koja je preuzela).
--     Pri svakoj izmeni racuna API brise potvrde tog racuna; kasa potvrdjuje samo ako se vrednosti poklapaju.
--     Potvrda za racun koji vise ne postoji = kasa treba da ga obrise (kupac uklonjen sa racuna).
--
-- Skript radi i nad tabelom iz skripta 06 i nad prvom verzijom ovog skripta (sa kolonama
-- DatumObracuna, OriginalKasa, OriginalBroj, Obrisan, VremeIzmene) - suvisne kolone uklanja.

-- Potrebno zbog filtriranih indeksa na LoyaltyKupci (skript 05): SSMS ovo ima ukljuceno,
-- a sqlcmd NE - bez ovoga skript iz sqlcmd-a pada (greska 1934, 08.12.2026).
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

-- 1. nove kolone
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Datum') IS NULL
	ALTER TABLE dbo.LoyaltyRacuni ADD Datum date NULL;
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Transakcija') IS NULL
	ALTER TABLE dbo.LoyaltyRacuni ADD Transakcija int NOT NULL CONSTRAINT DF_LoyaltyRacuni_Transakcija DEFAULT (1) WITH VALUES;
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Iznos') IS NULL
	ALTER TABLE dbo.LoyaltyRacuni ADD Iznos decimal(18,2) NOT NULL CONSTRAINT DF_LoyaltyRacuni_Iznos DEFAULT (0) WITH VALUES;
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Tokeni') IS NULL
	ALTER TABLE dbo.LoyaltyRacuni ADD Tokeni int NOT NULL CONSTRAINT DF_LoyaltyRacuni_Tokeni DEFAULT (0) WITH VALUES;
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Kasir') IS NULL
	ALTER TABLE dbo.LoyaltyRacuni ADD Kasir int NULL;
GO

-- 2. postojeci redovi iz skripta 06: iznos i tokeni iz racuna (pogled jos racuna iz stavki),
--    refundacije loyalty racuna kao posebni redovi
IF OBJECT_DEFINITION(OBJECT_ID('dbo.vLoyaltyTokeni')) LIKE '%FiskalniRacunStavke%'
BEGIN
	SET XACT_ABORT ON;
	BEGIN TRAN;

	UPDATE lr SET Datum = t.Datum, Transakcija = t.Transakcija, Iznos = t.Iznos, Tokeni = t.Tokeni
	FROM dbo.LoyaltyRacuni lr
	INNER JOIN dbo.vLoyaltyTokeni t ON t.Prodavnica = lr.Prodavnica AND t.Kasa = lr.Kasa AND t.Broj = lr.Broj
	WHERE lr.Datum IS NULL;

	INSERT INTO dbo.LoyaltyRacuni (Prodavnica, Kasa, Broj, KupacID, LoyaltyKod, LoyaltyNivo, LoyaltyPopust, Bekap, Datum, Transakcija, Iznos, Tokeni)
	SELECT t.Prodavnica, t.Kasa, t.Broj, t.KupacID, k.LoyaltyKod, NULL, NULL, 0, t.Datum, 2, t.Iznos, t.Tokeni
	FROM dbo.vLoyaltyTokeni t
	LEFT JOIN dbo.LoyaltyKupci k ON k.ID = t.KupacID
	WHERE t.Transakcija = 2
	  AND NOT EXISTS (SELECT 1 FROM dbo.LoyaltyRacuni x WHERE x.Prodavnica = t.Prodavnica AND x.Kasa = t.Kasa AND x.Broj = t.Broj);

	COMMIT;
END
GO

-- 3. prva verzija ovog skripta: obrisani redovi se brisu, Datum iz DatumObracuna nije potreban (isti je)
IF COL_LENGTH('dbo.LoyaltyRacuni', 'Obrisan') IS NOT NULL
	EXEC('DELETE FROM dbo.LoyaltyRacuni WHERE Obrisan = 1');
IF COL_LENGTH('dbo.LoyaltyRacuni', 'VremeUnosa') IS NOT NULL
	EXEC('UPDATE dbo.LoyaltyRacuni SET Datum = CAST(VremeUnosa AS date) WHERE Datum IS NULL');
UPDATE dbo.LoyaltyRacuni SET Datum = CAST(GETDATE() AS date) WHERE Datum IS NULL;
UPDATE lr SET Kasir = f.Kasir
FROM dbo.LoyaltyRacuni lr
INNER JOIN dbo.FiskalniRacun f ON f.Prodavnica = lr.Prodavnica AND f.Kasa = lr.Kasa AND f.Broj = lr.Broj
WHERE lr.Kasir IS NULL;
-- kupci: VremeIzmene je verzija reda za kase
UPDATE dbo.LoyaltyKupci SET VremeIzmene = DatumRegistracije WHERE VremeIzmene IS NULL;
GO

-- 4. pogled: tokeni po racunu iz LoyaltyRacuni (upisuje ih kasa); za refundaciju originalni racun
--    se trazi preko fiskalnog broja (ReferentniDokument), samo za prikaz u Prodavnici
ALTER VIEW dbo.vLoyaltyTokeni
AS
SELECT lr.KupacID, lr.Prodavnica, lr.Kasa, lr.Broj,
       CAST(lr.Datum AS datetime) AS Datum, CAST(lr.Datum AS datetime) AS DatumObracuna,
       lr.Transakcija, CAST(ISNULL(f.Fiskalizovano, 0) AS bit) AS Fiskalizovano,
       lr.Iznos, lr.Tokeni, lr.LoyaltyNivo, lr.LoyaltyPopust,
       pfr.Kasa AS OriginalKasa, pfr.Broj AS OriginalBroj
FROM dbo.LoyaltyRacuni lr
LEFT JOIN dbo.FiskalniRacun f ON f.Prodavnica = lr.Prodavnica AND f.Kasa = lr.Kasa AND f.Broj = lr.Broj
OUTER APPLY (SELECT TOP 1 p.Kasa, p.Broj
             FROM dbo.FiskalniRacunPFR p
             WHERE lr.Transakcija = 2 AND ISNULL(f.ReferentniDokument, '') <> '' AND p.InvoiceNumber = f.ReferentniDokument
             ORDER BY CASE WHEN p.Prodavnica = lr.Prodavnica THEN 0 ELSE 1 END) pfr
WHERE lr.KupacID > 0;
GO

-- 5. suvisne kolone (sa podrazumevanim vrednostima)
DECLARE @Kolona sysname, @Df sysname, @Sql nvarchar(400);
DECLARE kolone CURSOR LOCAL FAST_FORWARD FOR
	SELECT c.name, dc.name
	FROM sys.columns c
	LEFT JOIN sys.default_constraints dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
	WHERE c.object_id = OBJECT_ID('dbo.LoyaltyRacuni')
	  AND c.name IN ('DatumObracuna', 'OriginalKasa', 'OriginalBroj', 'Obrisan', 'VremeIzmene', 'VremeUnosa', 'Korisnik');
OPEN kolone;
FETCH NEXT FROM kolone INTO @Kolona, @Df;
WHILE @@FETCH_STATUS = 0
BEGIN
	IF @Df IS NOT NULL
	BEGIN
		SET @Sql = N'ALTER TABLE dbo.LoyaltyRacuni DROP CONSTRAINT ' + QUOTENAME(@Df);
		EXEC(@Sql);
	END
	IF EXISTS (SELECT 1 FROM sys.indexes i INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
	           INNER JOIN sys.columns c2 ON c2.object_id = ic.object_id AND c2.column_id = ic.column_id
	           WHERE i.object_id = OBJECT_ID('dbo.LoyaltyRacuni') AND i.name = 'IX_LoyaltyRacuni_DatumObracuna' AND c2.name = @Kolona)
		DROP INDEX IX_LoyaltyRacuni_DatumObracuna ON dbo.LoyaltyRacuni;
	SET @Sql = N'ALTER TABLE dbo.LoyaltyRacuni DROP COLUMN ' + QUOTENAME(@Kolona);
	EXEC(@Sql);
	FETCH NEXT FROM kolone INTO @Kolona, @Df;
END
CLOSE kolone;
DEALLOCATE kolone;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.LoyaltyRacuni') AND name = 'IX_LoyaltyRacuni_Datum')
	CREATE INDEX IX_LoyaltyRacuni_Datum ON dbo.LoyaltyRacuni (Prodavnica, Datum);
GO

-- 6. potvrde preuzimanja
IF OBJECT_ID('dbo.PreuzetiLoyaltyPeriodi', 'U') IS NULL
	CREATE TABLE dbo.PreuzetiLoyaltyPeriodi (
		Prodavnica        int           NOT NULL,
		Kasa              int           NOT NULL,
		Verzija           nvarchar(100) NOT NULL,
		VremePreuzimanja  datetime      NOT NULL CONSTRAINT DF_PreuzetiLoyaltyPeriodi_Vreme DEFAULT (GETDATE()),
		CONSTRAINT PK_PreuzetiLoyaltyPeriodi PRIMARY KEY (Prodavnica, Kasa)
	);

IF OBJECT_ID('dbo.PreuzetiLoyaltyKupci', 'U') IS NULL
	CREATE TABLE dbo.PreuzetiLoyaltyKupci (
		Prodavnica        int       NOT NULL,
		KupacID           int       NOT NULL,
		Kasa              int       NOT NULL,
		VremeIzmene       datetime  NOT NULL,   -- verzija kupca koju je kasa preuzela
		VremePreuzimanja  datetime  NOT NULL CONSTRAINT DF_PreuzetiLoyaltyKupci_Vreme DEFAULT (GETDATE()),
		CONSTRAINT PK_PreuzetiLoyaltyKupci PRIMARY KEY (Prodavnica, KupacID, Kasa)
	);

-- prva verzija tabele je imala VremeIzmene (verzija reda) - potvrde se prave ponovo
IF COL_LENGTH('dbo.PreuzetiLoyaltyRacuni', 'VremeIzmene') IS NOT NULL
	DROP TABLE dbo.PreuzetiLoyaltyRacuni;
IF OBJECT_ID('dbo.PreuzetiLoyaltyRacuni', 'U') IS NULL
	CREATE TABLE dbo.PreuzetiLoyaltyRacuni (
		Prodavnica        int       NOT NULL,
		RacunKasa         int       NOT NULL,
		Broj              int       NOT NULL,
		Kasa              int       NOT NULL,
		VremePreuzimanja  datetime  NOT NULL CONSTRAINT DF_PreuzetiLoyaltyRacuni_Vreme DEFAULT (GETDATE()),
		CONSTRAINT PK_PreuzetiLoyaltyRacuni PRIMARY KEY (Prodavnica, RacunKasa, Broj, Kasa)
	);
GO
GO

-- ====================================================================================================
-- ===== 08_LoyaltyPromo.sql
-- ====================================================================================================
PRINT '>>> 08_LoyaltyPromo.sql';
GO
-- FOX lojalnost - Faza 2: Promo (sadrzaj za aplikaciju na telefonu)
-- Baza prodavnice (FOXTECH_MP). Kasnije se prenosi na centralni server, odakle ga cita aplikacija.
-- VAZNO: skript sadrzi nasa slova (š, č, ć, ž, đ) - pustiti iz SSMS-a ili sa sqlcmd -f 65001 (UTF-8).
-- Odluke korisnice (17.11.2026):
--   - slike reklama se cuvaju u bazi (smanjene na 800 px sirine, JPEG)
--   - reklama ima period prikazivanja (od - do, oba nisu obavezna), Aktivan (prikazi / sakrij) i redosled
--   - uputstva su odeljci (naslov, tekst, redosled, prikazi / sakrij); odeljak sa nivoima aplikacija
--     sama dodaje iz Lojalnost -> Nivoi
--   - saglasnost ima verzije: tekst verzije se ne menja kada je bar jedan kupac pristao na nju,
--     za izmenu se pravi nova verzija; vazi verzija sa najvecim VaziOd koji je vec nastupio
--
-- LoyaltyPromo:        reklamne strane (strana "Novosti" u aplikaciji)
-- LoyaltyUputstva:     odeljci strane "Uputstva" u aplikaciji
-- LoyaltySaglasnosti:  tekstovi saglasnosti za obradu podataka o licnosti (ZZPL), po verzijama;
--                      LoyaltyKupci.SaglasnostVerzija = verzija na koju je kupac pristao

IF OBJECT_ID('dbo.LoyaltyPromo', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyPromo (
		ID           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyPromo PRIMARY KEY,
		Prodavnica   int            NOT NULL,
		Naslov       nvarchar(100)  NOT NULL,
		Opis         nvarchar(500)  NULL,
		Slika        varbinary(max) NOT NULL,
		SlikaTip     nvarchar(30)   NOT NULL CONSTRAINT DF_LoyaltyPromo_SlikaTip DEFAULT (N'image/jpeg'),
		Sirina       int            NULL,
		Visina       int            NULL,
		Redosled     int            NOT NULL,   -- manji broj = prikazuje se prvi
		VaziOd       date           NULL,       -- NULL = odmah
		VaziDo       date           NULL,       -- NULL = bez kraja
		Aktivan      bit            NOT NULL CONSTRAINT DF_LoyaltyPromo_Aktivan DEFAULT (1),
		Korisnik     nvarchar(50)   NULL,
		VremeUnosa   datetime       NOT NULL CONSTRAINT DF_LoyaltyPromo_VremeUnosa DEFAULT (GETDATE()),
		VremeIzmene  datetime       NULL,
		Bekap        bit            NOT NULL CONSTRAINT DF_LoyaltyPromo_Bekap DEFAULT (0),
		CONSTRAINT CK_LoyaltyPromo_Datumi CHECK (VaziOd IS NULL OR VaziDo IS NULL OR VaziOd <= VaziDo)
	);
	CREATE INDEX IX_LoyaltyPromo_Prodavnica ON dbo.LoyaltyPromo (Prodavnica, Redosled);
END
GO

IF OBJECT_ID('dbo.LoyaltyUputstva', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltyUputstva (
		ID           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyUputstva PRIMARY KEY,
		Prodavnica   int            NOT NULL,
		Naslov       nvarchar(100)  NOT NULL,
		Tekst        nvarchar(max)  NOT NULL,
		Redosled     int            NOT NULL,
		Aktivan      bit            NOT NULL CONSTRAINT DF_LoyaltyUputstva_Aktivan DEFAULT (1),
		Korisnik     nvarchar(50)   NULL,
		VremeUnosa   datetime       NOT NULL CONSTRAINT DF_LoyaltyUputstva_VremeUnosa DEFAULT (GETDATE()),
		VremeIzmene  datetime       NULL,
		Bekap        bit            NOT NULL CONSTRAINT DF_LoyaltyUputstva_Bekap DEFAULT (0)
	);
	CREATE INDEX IX_LoyaltyUputstva_Prodavnica ON dbo.LoyaltyUputstva (Prodavnica, Redosled);
END
GO

IF OBJECT_ID('dbo.LoyaltySaglasnosti', 'U') IS NULL
BEGIN
	CREATE TABLE dbo.LoyaltySaglasnosti (
		ID           int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltySaglasnosti PRIMARY KEY,
		Prodavnica   int            NOT NULL,
		Verzija      nvarchar(20)   NOT NULL,
		Naslov       nvarchar(200)  NOT NULL,
		Tekst        nvarchar(max)  NOT NULL,
		VaziOd       datetime       NOT NULL,
		Korisnik     nvarchar(50)   NULL,
		VremeUnosa   datetime       NOT NULL CONSTRAINT DF_LoyaltySaglasnosti_VremeUnosa DEFAULT (GETDATE()),
		VremeIzmene  datetime       NULL,
		Bekap        bit            NOT NULL CONSTRAINT DF_LoyaltySaglasnosti_Bekap DEFAULT (0),
		CONSTRAINT UX_LoyaltySaglasnosti_Verzija UNIQUE (Prodavnica, Verzija)
	);
END
GO

-- Pocetni sadrzaj za prodavnice koje vec koriste lojalnost (tekst iz prototipa - proveriti i doraditi):
-- saglasnost 1.0 (na nju su pristali kupci uneti pre ovog skripta) i tri odeljka uputstava.
INSERT INTO dbo.LoyaltySaglasnosti (Prodavnica, Verzija, Naslov, Tekst, VaziOd, Korisnik)
SELECT p.Prodavnica, N'1.0', N'Saglasnost za obradu podataka o ličnosti',
	N'Saglasan/saglasna sam da prodavnica obrađuje moje podatke o ličnosti (ime, prezime, broj telefona i/ili e-mail adresu i istoriju kupovina u ovoj prodavnici) radi učešća u programu lojalnosti: vođenja tokena, nivoa i popusta i obaveštavanja o pogodnostima.' + CHAR(13) + CHAR(10) +
	N'Podaci se ne ustupaju trećim licima. Saglasnost mogu da povučem u svakom trenutku i da zahtevam brisanje svojih podataka u prodavnici; povlačenje saglasnosti ne utiče na zakonitost obrade pre povlačenja.',
	ISNULL((SELECT MIN(k.SaglasnostDatum) FROM dbo.LoyaltyKupci k WHERE k.Prodavnica = p.Prodavnica), GETDATE()), N'SISTEM'
FROM (SELECT Prodavnica FROM dbo.LoyaltyPeriodi UNION SELECT Prodavnica FROM dbo.LoyaltyKupci) p
WHERE NOT EXISTS (SELECT 1 FROM dbo.LoyaltySaglasnosti s WHERE s.Prodavnica = p.Prodavnica);

INSERT INTO dbo.LoyaltyUputstva (Prodavnica, Naslov, Tekst, Redosled, Aktivan, Korisnik)
SELECT p.Prodavnica, x.Naslov, x.Tekst, x.Redosled, 1, N'SISTEM'
FROM (SELECT Prodavnica FROM dbo.LoyaltyPeriodi UNION SELECT Prodavnica FROM dbo.LoyaltyKupci) p
CROSS APPLY (VALUES
	(1, N'Kako funkcioniše', N'Svaki dinar potrošen u našoj prodavnici donosi jedan token. Tokeni se skupljaju u obračunskom periodu i na kraju perioda se vraćaju na nulu. Pokažite svoj kod na kasi pre plaćanja.'),
	(2, N'Popust', N'Popust važi za artikle na računu, osim za artikle koji su već na akciji. Povraćaj robe umanjuje tokene.'),
	(3, N'Privatnost', N'Čuvamo ime, prezime, telefon i/ili e-mail i istoriju kupovina u ovoj prodavnici. Saglasnost možete povući i tražiti brisanje podataka u prodavnici.')
) x(Redosled, Naslov, Tekst)
WHERE NOT EXISTS (SELECT 1 FROM dbo.LoyaltyUputstva u WHERE u.Prodavnica = p.Prodavnica);
GO
GO

-- ====================================================================================================
-- ===== 12_Prodavnica_LoyaltySinhronizacija.sql
-- ====================================================================================================
PRINT '>>> 12_Prodavnica_LoyaltySinhronizacija.sql';
GO
-- FOX lojalnost - uskladjivanje PRODAVNICA <-> CENTRALA (strana prodavnice)
-- Baza prodavnice (FOXTECH_MP). Pusta se posle skriptova 04-08. Moze da se pusti vise puta.
-- VAZNO: skript sadrzi nasa slova - pustiti iz SSMS-a ili sa sqlcmd -f 65001 (UTF-8).
--
-- API prodavnice (LoyaltySinhronizacijaServis) svakog minuta salje centrali sve sto se promenilo
-- u loyalty tabelama, a od centrale preuzima kupce registrovane u aplikaciji za telefon.
--   - RV (rowversion): SQL Server ga sam menja pri svakom upisu i izmeni reda, pa se izmene
--     prepoznaju bez obzira na to ko ih je napravio (Prodavnica, kasa, API)
--   - LoyaltyBrisanja: okidaci (trigger) upisuju svaki obrisan red, da bi se obrisao i na centrali
--   - LoyaltySinhronizacija: dokle je sta poslato (poslednji RV po tabeli, poslednje brisanje)

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

-- ===== RV kolone =====
IF COL_LENGTH('dbo.LoyaltyPeriodi', 'RV') IS NULL      ALTER TABLE dbo.LoyaltyPeriodi ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltyNivoi', 'RV') IS NULL        ALTER TABLE dbo.LoyaltyNivoi ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltySaglasnosti', 'RV') IS NULL  ALTER TABLE dbo.LoyaltySaglasnosti ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltyUputstva', 'RV') IS NULL     ALTER TABLE dbo.LoyaltyUputstva ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltyPromo', 'RV') IS NULL        ALTER TABLE dbo.LoyaltyPromo ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltyKupci', 'RV') IS NULL        ALTER TABLE dbo.LoyaltyKupci ADD RV rowversion;
IF COL_LENGTH('dbo.LoyaltyRacuni', 'RV') IS NULL       ALTER TABLE dbo.LoyaltyRacuni ADD RV rowversion;
GO

-- ===== Obrisani redovi =====
IF OBJECT_ID('dbo.LoyaltyBrisanja', 'U') IS NULL
CREATE TABLE dbo.LoyaltyBrisanja (
	ID          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_LoyaltyBrisanja PRIMARY KEY,
	Tabela      nvarchar(50)  NOT NULL,
	Prodavnica  int           NOT NULL,
	Kljuc       nvarchar(50)  NOT NULL,   -- ID, LoyaltyKod ili Prodavnica|Kasa|Broj za racune
	Vreme       datetime      NOT NULL CONSTRAINT DF_LoyaltyBrisanja_Vreme DEFAULT (GETDATE())
);

-- ===== Dokle je poslato =====
IF OBJECT_ID('dbo.LoyaltySinhronizacija', 'U') IS NULL
CREATE TABLE dbo.LoyaltySinhronizacija (
	Tabela       nvarchar(50) NOT NULL CONSTRAINT PK_LoyaltySinhronizacija PRIMARY KEY,
	PoslednjiRV  binary(8)    NOT NULL CONSTRAINT DF_LoyaltySinhronizacija_RV DEFAULT (0x0000000000000000),
	VremeSlanja  datetime     NULL
);
-- red 'Brisanja' pamti poslednji poslat ID iz LoyaltyBrisanja (u PoslednjiRV kao broj)
GO

-- ===== Okidaci za brisanje =====
CREATE OR ALTER TRIGGER dbo.trLoyaltyPeriodi_Brisanje ON dbo.LoyaltyPeriodi AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltyPeriodi', Prodavnica, CAST(ID AS nvarchar(50)) FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltyNivoi_Brisanje ON dbo.LoyaltyNivoi AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltyNivoi', Prodavnica, CAST(ID AS nvarchar(50)) FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltySaglasnosti_Brisanje ON dbo.LoyaltySaglasnosti AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltySaglasnosti', Prodavnica, CAST(ID AS nvarchar(50)) FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltyUputstva_Brisanje ON dbo.LoyaltyUputstva AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltyUputstva', Prodavnica, CAST(ID AS nvarchar(50)) FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltyPromo_Brisanje ON dbo.LoyaltyPromo AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltyPromo', Prodavnica, CAST(ID AS nvarchar(50)) FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltyKupci_Brisanje ON dbo.LoyaltyKupci AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc) SELECT 'LoyaltyKupci', Prodavnica, LoyaltyKod FROM deleted;
END
GO
CREATE OR ALTER TRIGGER dbo.trLoyaltyRacuni_Brisanje ON dbo.LoyaltyRacuni AFTER DELETE AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.LoyaltyBrisanja (Tabela, Prodavnica, Kljuc)
	SELECT 'LoyaltyRacuni', Prodavnica, CONCAT(Prodavnica, '|', Kasa, '|', Broj) FROM deleted;
END
GO

PRINT 'Uskladjivanje loyalty podataka sa centralom je pripremljeno u bazi ' + DB_NAME() + '.';
GO

PRINT '>>> Gotovo: sve tabele baze prodavnice su proverene / napravljene.';
GO

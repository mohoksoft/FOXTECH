-- Sačuvani AI izveštaji (stranica "AI pitanja"). Izvršiti jednom nad centralnom bazom ChainShop.
-- Svaki red pripada jednom korisniku (SifarnikVlasnika.Sifra; administrator ima šifru -1) i važi za sve njegove prodavnice.
-- Upit je SQL koji je AI napravio i koji je uspešno izvršen; aplikacija ga pri svakom pokretanju ponovo proverava.

IF OBJECT_ID(N'dbo.AiIzvestaji', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AiIzvestaji
    (
        Id                  int IDENTITY(1, 1) NOT NULL CONSTRAINT PK_AiIzvestaji PRIMARY KEY,
        Korisnik            int            NOT NULL,
        Naziv               nvarchar(200)  NOT NULL,
        Pitanje             nvarchar(1000) NOT NULL,
        Upit                nvarchar(max)  NOT NULL,
        Kreiran             datetime       NOT NULL CONSTRAINT DF_AiIzvestaji_Kreiran DEFAULT (GETDATE()),
        PoslednjePokretanje datetime       NULL,
        BrojPokretanja      int            NOT NULL CONSTRAINT DF_AiIzvestaji_BrojPokretanja DEFAULT (0)
    );

    CREATE INDEX IX_AiIzvestaji_Korisnik ON dbo.AiIzvestaji (Korisnik);
END
GO

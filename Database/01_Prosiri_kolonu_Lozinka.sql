-- Proširuje kolonu Lozinka da bi mogla da primi heš lozinke (PasswordHasher V3 = 84 znaka).
-- Pokrenuti jednom nad bazom ChainShop pre puštanja nove aplikacije u rad.
-- Postojeće lozinke u čistom tekstu aplikacija automatski prevodi u heš pri prvoj uspešnoj prijavi.

USE ChainShop;
GO

DECLARE @duzina int = COL_LENGTH('dbo.SifarnikVlasnika', 'Lozinka');  -- u bajtovima (nvarchar = 2 bajta po znaku)

IF @duzina IS NOT NULL AND @duzina <> -1 AND @duzina < 400
BEGIN
    DECLARE @tip sysname = (
        SELECT t.name
        FROM sys.columns c
        JOIN sys.types t ON t.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID('dbo.SifarnikVlasnika') AND c.name = 'Lozinka');

    DECLARE @nullable bit = (
        SELECT is_nullable FROM sys.columns
        WHERE object_id = OBJECT_ID('dbo.SifarnikVlasnika') AND name = 'Lozinka');

    DECLARE @sql nvarchar(400) =
        N'ALTER TABLE dbo.SifarnikVlasnika ALTER COLUMN Lozinka '
        + CASE WHEN @tip IN ('varchar', 'char') THEN N'varchar(200)' ELSE N'nvarchar(200)' END
        + CASE WHEN @nullable = 1 THEN N' NULL' ELSE N' NOT NULL' END;

    EXEC sp_executesql @sql;
    PRINT 'Kolona Lozinka proširena: ' + @sql;
END
ELSE
    PRINT 'Kolona Lozinka je već dovoljno velika.';
GO

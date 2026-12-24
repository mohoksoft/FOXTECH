-- Daje pravo IIS app poolu da pristupa bazama kada je u konekcionom stringu "Integrated Security=True".
-- Pokrenuti na SQL Serveru (kao sysadmin). Pre pokretanja upisati tačan naziv app poola
-- (IIS Manager -> Application Pools; za sajt: Basic Settings -> Application pool).

DECLARE @appPool sysname = N'IIS APPPOOL\Fox_Web_Shop_App_Blazor';   -- <== PROMENITI ako se pool drugačije zove

DECLARE @sql nvarchar(max);

-- 1) Login na serveru
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @appPool)
BEGIN
    SET @sql = N'CREATE LOGIN ' + QUOTENAME(@appPool) + N' FROM WINDOWS;';
    EXEC (@sql);
END

-- 2) ChainShop: čitanje + upis (heš lozinki i registracija)
SET @sql = N'USE ChainShop;
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @p)
    EXEC (''CREATE USER '' + QUOTENAME(@p) + '' FOR LOGIN '' + QUOTENAME(@p));
EXEC (''ALTER ROLE db_datareader ADD MEMBER '' + QUOTENAME(@p));
EXEC (''ALTER ROLE db_datawriter ADD MEMBER '' + QUOTENAME(@p));';
EXEC sp_executesql @sql, N'@p sysname', @p = @appPool;

-- 3) Baze svih prodavnica (iz SifarnikProdavnica.NazivBaze): samo čitanje + izvršavanje funkcija (ProdajaZaPeriod)
DECLARE @baza sysname;
DECLARE baze CURSOR LOCAL FAST_FORWARD FOR
    SELECT DISTINCT p.NazivBaze
    FROM ChainShop.dbo.SifarnikProdavnica p
    WHERE p.NazivBaze IS NOT NULL AND DB_ID(p.NazivBaze) IS NOT NULL;

OPEN baze;
FETCH NEXT FROM baze INTO @baza;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'USE ' + QUOTENAME(@baza) + N';
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @p)
    EXEC (''CREATE USER '' + QUOTENAME(@p) + '' FOR LOGIN '' + QUOTENAME(@p));
EXEC (''ALTER ROLE db_datareader ADD MEMBER '' + QUOTENAME(@p));
EXEC (''GRANT SELECT ON SCHEMA::dbo TO '' + QUOTENAME(@p));';
    EXEC sp_executesql @sql, N'@p sysname', @p = @appPool;
    PRINT 'Prava dodeljena u bazi ' + @baza;
    FETCH NEXT FROM baze INTO @baza;
END
CLOSE baze;
DEALLOCATE baze;

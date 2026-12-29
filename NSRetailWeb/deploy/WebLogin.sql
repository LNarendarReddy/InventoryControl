-- Creates the separate SQL login of the web app. Run it after 1-Dashboard.sql. Run as sysadmin, and again after an update that adds reports or a new financial year.
-- It can read the data and run only the procedures that the web app uses. It cannot change data or tables directly.
-- The procedures that change data are USP_U_PASSWORD (own password) and, only in NSRetail, those of User Access and Admin.
-- Enter a long password here before the first run. Do not save it in this file.
DECLARE @Password nvarchar(128) = N'';

SET NOCOUNT ON;
IF SUSER_ID(N'nsretail_web') IS NULL
BEGIN
    IF LEN(@Password) < 14 THROW 51000, 'Enter a password of at least 14 characters at the top of this script.', 1;
    IF SERVERPROPERTY('IsIntegratedSecurityOnly') = 1 THROW 51000, 'This server accepts only Windows logins. SQL logins must be allowed first.', 1;
    DECLARE @Login nvarchar(max) = N'CREATE LOGIN nsretail_web WITH PASSWORD = N' + QUOTENAME(@Password, '''') + N', DEFAULT_DATABASE = NSRetail;';
    EXEC (@Login);
END;

-- The current database and the older financial years.
DECLARE @Name sysname, @Sql nvarchar(max);
DECLARE Databases CURSOR LOCAL FAST_FORWARD FOR
    SELECT name FROM sys.databases
    WHERE state = 0 AND is_read_only = 0 AND (name = N'NSRetail' OR name IN (SELECT DATABASENAME FROM NSRetail.dbo.CONNECTIONINFO));
OPEN Databases;
FETCH NEXT FROM Databases INTO @Name;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Sql = N'USE ' + QUOTENAME(@Name) + N';
        IF USER_ID(N''nsretail_web'') IS NULL CREATE USER nsretail_web FOR LOGIN nsretail_web;
        ALTER USER nsretail_web WITH LOGIN = nsretail_web;
        ALTER ROLE db_datareader ADD MEMBER nsretail_web;
        DECLARE @Grant nvarchar(max) = N'''';
        SELECT @Grant += N''GRANT EXECUTE ON dbo.'' + QUOTENAME(name) + N'' TO nsretail_web;''
        FROM sys.procedures
        WHERE schema_id = SCHEMA_ID(N''dbo'') AND name IN (
            N''USP_R_BRANCH'', N''USP_R_CATEGORY'', N''USP_R_DASHBOARD'', N''USP_R_DASHBOARDGROUPS'', N''USP_R_DASHBOARDITEMS'',
            N''USP_R_DASHBOARDSTATUS'', N''USP_R_DASHBOARDTODAY'', N''USP_R_DEALER'', N''USP_R_ITEMCODES'',
            N''USP_R_USERACCESSINFO'', N''USP_R_USERLOGIN'', N''USP_RPT_CREFUND'', N''USP_RPT_DAYSALE_BY_MOP'',
            N''USP_RPT_DISPATCH'', N''USP_RPT_PURCHASES'', N''USP_RPT_SALES'', N''USP_RPT_STOCK_ASOFDATE_BRANCH_V2'',
            N''USP_RPT_STOCK_ASOFDATE_DW_V2'', N''USP_RPT_STOCK_ASOFDATE_WH_V2'', N''USP_RPT_STOCK_REGISTER_BRANCH_V2'', N''USP_RPT_STOCK_REGISTER_LOCATION_V2'',
            N''USP_RPT_STOCKADJUSTMENT'', N''USP_RPT_STORE_BREFUND_REGISTER'', N''USP_RPT_STORE_STOCK_INWARD'', N''USP_RPT_SUPPLIER_RETURNS_REGISTER'',
            N''USP_RPT_WAREHOUSE_BREFUND_RECEIPT'', N''USP_U_PASSWORD'')
            OR DB_NAME() = N''NSRetail'' AND schema_id = SCHEMA_ID(N''dbo'') AND name IN (
            N''USP_C_HASACCESS'', N''USP_CU_USER'', N''USP_D_USER'', N''USP_R_HASACCESS'', N''USP_R_ROLE'', N''USP_R_SUBCATEGORY'', N''USP_R_USER'',
            N''USP_U_CHANGEPASSWORD'',
            N''USP_CU_BRANCH'', N''USP_CU_BRANCHCOUNTER'', N''USP_CU_BRANCHCOUNTER_MOPCONFIG'', N''USP_CU_DEALER'', N''USP_CU_GST'', N''USP_CU_MOP'',
            N''USP_CU_PRINTERSETTINGS'', N''USP_CU_SUPPLIERSKUMAP'', N''USP_CU_UOM'', N''USP_D_BRANCH'', N''USP_D_BRANCHCOUNTER'', N''USP_D_DEALER'',
            N''USP_D_GST'', N''USP_D_MOP'', N''USP_D_SUPPLIERITEM'', N''USP_D_UOM'', N''USP_P_CLEARPROCEDURECACHE'', N''USP_P_LEFTSALEDISPATCH'',
            N''USP_R_BRANCHCOUNTER_LEGACY'', N''USP_R_BRANCHCOUNTERMOP'', N''USP_R_DEALER_METADATA'', N''USP_R_GST'', N''USP_R_MOP'',
            N''USP_R_PRINTERSETTINGS'', N''USP_R_SUPPLIER_ITEMS'', N''USP_R_UOM'', N''USP_U_INITIATESTOCKCOUNTING'', N''USP_U_STOCKDISPATCHSTATUS'',
            N''USP_UD_DEALER'');
        IF DB_NAME() = N''NSRetail'' AND TYPE_ID(N''dbo.BRANCHCOUNTERMOPTYPE'') IS NOT NULL
            SET @Grant += N''GRANT EXECUTE ON TYPE::dbo.BRANCHCOUNTERMOPTYPE TO nsretail_web;'';
        EXEC (@Grant);';
    EXEC (@Sql);
    PRINT @Name + N': ready';
    FETCH NEXT FROM Databases INTO @Name;
END;
CLOSE Databases;
DEALLOCATE Databases;

-- Creates the SQL login that the web app uses in the cloud database (the one the counters synchronise with). Run it as sysadmin on
-- the server of that database. If the database has another name than NSRetail_Cloud, change it in the two places marked below.
-- The login can run only the six procedures of Admin: stock counting, sync status, POS releases and Clear HDD SNo. It cannot read or
-- change any table directly. It changes nothing else, and it can be run again.
-- Enter a long password here before the first run. Do not save it in this file.
DECLARE @Password nvarchar(128) = N'';

SET NOCOUNT ON;
IF DB_ID(N'NSRetail_Cloud') IS NULL THROW 51000, 'NSRetail_Cloud is not on this server. Connect to the server of the cloud database.', 1; -- name
IF SUSER_ID(N'nsretail_web_cloud') IS NULL
BEGIN
    IF LEN(@Password) < 14 THROW 51000, 'Enter a password of at least 14 characters at the top of this script.', 1;
    IF SERVERPROPERTY('IsIntegratedSecurityOnly') = 1 THROW 51000, 'This server accepts only Windows logins. SQL logins must be allowed first.', 1;
    DECLARE @Login nvarchar(max) = N'CREATE LOGIN nsretail_web_cloud WITH PASSWORD = N' + QUOTENAME(@Password, '''') + N';';
    EXEC (@Login);
END;
GO
USE NSRetail_Cloud; -- name
GO
IF USER_ID(N'nsretail_web_cloud') IS NULL CREATE USER nsretail_web_cloud FOR LOGIN nsretail_web_cloud;
ALTER USER nsretail_web_cloud WITH LOGIN = nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_U_INITIATESTOCKCOUNTING TO nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_R_SHOWSYNC TO nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_D_SYNCSTATUS TO nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_R_POS_RELEASEMANAGEMENT TO nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_U_POS_RELEASEBUILD TO nsretail_web_cloud;
GRANT EXECUTE ON dbo.USP_CLR_HDDSNO TO nsretail_web_cloud;
GRANT EXECUTE ON TYPE::dbo.BRANCHCOUNTERIDTYPE TO nsretail_web_cloud;
PRINT DB_NAME() + N': ready';
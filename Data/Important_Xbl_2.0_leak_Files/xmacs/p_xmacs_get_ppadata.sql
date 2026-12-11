IF NOT EXISTS (SELECT name 
               FROM   sysobjects 
               WHERE  type = 'P' and 
                      name = 'p_xmacs_get_ppadata')
BEGIN 
    EXEC('CREATE PROCEDURE p_xmacs_get_ppadata AS RAISERROR(''Empty Stored Procedure!!'', 16, 1) WITH SETERROR')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure p_xmacs_get_ppadata.'
    ELSE
    BEGIN 
        PRINT 'FAILED to create stored procedure p_xmacs_get_ppadata.'
    END
END  
GO

ALTER PROCEDURE dbo.p_xmacs_get_ppadata
    @vc_last        VARCHAR(30) = NULL,
    @i_more_rows    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON

    IF @vc_last IS NOT NULL
    BEGIN
        DECLARE @dt_last DATETIME
        SELECT @dt_last = @vc_last

        SELECT TOP 10000
            SerialNumber,
            PPA2,
            SPPA1,
            CONVERT(VARCHAR(30), og.LastUpdated, 121) AS LastUpdated,
            og.LastUpdated
        FROM
            dbo.OnlineGaming og
        WHERE
            og.LastUpdated >= @dt_last
        ORDER BY
            og.LastUpdated ASC

        SELECT @i_more_rows = CASE WHEN @@ROWCOUNT = 10000 THEN 1 ELSE 0 END
    END
    ELSE
    BEGIN
        SELECT TOP 10000
            SerialNumber,
            PPA2,
            SPPA1,
            CONVERT(VARCHAR(30), og.LastUpdated, 121) AS LastUpdated,
            og.LastUpdated
        FROM
            dbo.OnlineGaming og
        ORDER BY
            og.LastUpdated ASC

        SELECT @i_more_rows = CASE WHEN @@ROWCOUNT = 10000 THEN 1 ELSE 0 END
    END

END
GO

IF EXISTS (SELECT name FROM sysobjects 
           WHERE  type = 'P' AND 
                  name = 'p_xmacs_get_ppadata')
    PRINT 'Successfully altered stored procedure p_xmacs_get_ppadata.'
ELSE
    PRINT 'FAILED to create stored procedure p_xmacs_get_ppadata.'
PRINT '******************************************************************************'
GO


---
IF NOT EXISTS (SELECT name 
               FROM   sysobjects 
               WHERE  type = 'P' and 
                      name = 'p_xmacs_get_ppadata')
BEGIN 
    EXEC('CREATE PROCEDURE p_xmacs_get_ppadata AS RAISERROR(''Empty Stored Procedure!!'', 16, 1) WITH SETERROR')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure p_xmacs_get_ppadata.'
    ELSE
    BEGIN 
        PRINT 'FAILED to create stored procedure p_xmacs_get_ppadata.'
    END
END  
GO

ALTER PROCEDURE dbo.p_xmacs_get_ppadata
    @vc_last        VARCHAR(30) = NULL,
    @i_more_rows    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON

    IF @vc_last IS NOT NULL
    BEGIN
        DECLARE @dt_last DATETIME
        SELECT @dt_last = @vc_last

        SELECT TOP 10000
            SerialNumber,
            PPA2,
            SPPA1,
            CONVERT(VARCHAR(30), LastUpdated, 121) AS LastUpdatedStr,
            LastUpdated
        FROM
            dbo.OnlineGaming
        WHERE
            LastUpdated >= @dt_last
        ORDER BY
            LastUpdated ASC

        SELECT @i_more_rows = CASE WHEN @@ROWCOUNT = 10000 THEN 1 ELSE 0 END
    END
    ELSE
    BEGIN
        SELECT TOP 10000
            SerialNumber,
            PPA2,
            SPPA1,
            CONVERT(VARCHAR(30), LastUpdated, 121) AS LastUpdatedStr,
            LastUpdated
        FROM
            dbo.OnlineGaming
        ORDER BY
            LastUpdated ASC

        SELECT @i_more_rows = CASE WHEN @@ROWCOUNT = 10000 THEN 1 ELSE 0 END
    END

END
GO

GRANT EXECUTE ON dbo.p_xmacs_get_ppadata TO generole
GO

IF EXISTS (SELECT name FROM sysobjects 
           WHERE  type = 'P' AND 
                  name = 'p_xmacs_get_ppadata')
    PRINT 'Successfully altered stored procedure p_xmacs_get_ppadata.'
ELSE
    PRINT 'FAILED to create stored procedure p_xmacs_get_ppadata.'
PRINT '******************************************************************************'
GO

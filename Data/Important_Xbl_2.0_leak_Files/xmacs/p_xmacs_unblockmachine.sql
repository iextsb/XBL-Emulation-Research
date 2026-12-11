IF (OBJECT_ID(N'[dbo].[p_xmacs_unblockmachine]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_unblockmachine] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_unblockmachine].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_unblockmachine].'
END
GO

ALTER procedure [dbo].[p_xmacs_unblockmachine](@puid bigint)
as

SET NOCOUNT ON

UPDATE dbo.t_machines set dt_blocked_date = '9999-12-31 0:0:0.0', dt_Change_datetime = GETUTCDATE() where bi_machine_puid = @puid
IF (@@rowcount = 1)
     return 0
ELSE
    return -1
GO

IF (OBJECT_ID(N'[dbo].[p_xmacs_machinelookup]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_machinelookup] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_machinelookup].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_machinelookup].'
END
GO

ALTER procedure [dbo].[p_xmacs_machinelookup]( @machinepuid bigint, @blockdate datetime out, @resetdate datetime out)
as

SET NOCOUNT ON

SELECT  @blockdate = u.dt_blocked_date,
        @resetdate = u.dt_reset_date
  FROM  dbo.t_machines u
  WHERE u.bi_machine_puid = @machinepuid
GO

IF (OBJECT_ID(N'[dbo].[p_xmacs_machinenamelookup]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_machinenamelookup] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_machinenamelookup].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_machinenamelookup].'
END
GO

ALTER procedure [dbo].[p_xmacs_machinenamelookup](@name nvarchar(100), @machinepuid bigint out)
as

SET NOCOUNT ON

SELECT  @machinepuid  = bi_user_puid 
  FROM  t_user_names
  WHERE vc_gamertag = @name
GO

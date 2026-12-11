IF (OBJECT_ID(N'[dbo].[p_xmacs_serialtopuid]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_serialtopuid] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_serialtopuid].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_serialtopuid].'
END
GO

ALTER procedure [dbo].[p_xmacs_serialtopuid](@serial nvarchar(15), @machinepuid bigint out)
as

SET NOCOUNT ON

SELECT  @machinepuid  = bi_machine_puid 
  FROM  t_machines
  WHERE vc_serial_num = @serial

if @@ROWCOUNT = 0
	return -1
else
	return 0
GO

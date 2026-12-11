IF (OBJECT_ID(N'[dbo].[p_xmacs_update_serial]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_update_serial] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_update_serial].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_update_serial].'
END
GO

ALTER procedure [dbo].[p_xmacs_update_serial](@puid bigint, @serial varchar(15))
as

SET NOCOUNT ON

UPDATE t_machines SET vc_serial_num = @serial WHERE bi_machine_puid = @puid

if @@rowcount <> 1
  return 1
else
  return 0
GO

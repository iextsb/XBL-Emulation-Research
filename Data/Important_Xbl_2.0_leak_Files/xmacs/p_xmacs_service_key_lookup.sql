IF (OBJECT_ID(N'[dbo].[p_xmacs_service_key_lookup]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_service_key_lookup] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_service_key_lookup].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_service_key_lookup].'
END
GO

ALTER procedure [dbo].[p_xmacs_service_key_lookup]( @i_keyType int, @i_keyVersion int, @i_master_key_version int OUT, @bin_key varbinary(256) OUT,@vc_environment nvarchar(64) = NULL )
as
-- Do not modify. Build Info - !!Version=9.1.15.0

SET NOCOUNT ON

IF @vc_environment IS NULL
BEGIN
    SELECT @vc_environment = vc_environment FROM t_environments WHERE b_current = 1
END

SELECT TOP 1 @i_master_key_version = tsk.i_master_key_version, @bin_key = tsk.bin_key
FROM	dbo.t_service_keys tsk
WHERE
	tsk.i_key_type = @i_keyType AND
	tsk.i_key_version = @i_keyVersion AND
    tsk.vc_environment = @vc_environment
ORDER BY tsk.i_master_key_version desc
GO

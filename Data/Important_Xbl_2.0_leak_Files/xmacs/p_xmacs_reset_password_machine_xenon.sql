IF (OBJECT_ID(N'[dbo].[p_xmacs_reset_password_machine_xenon]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_reset_password_machine_xenon] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_reset_password_machine_xenon].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_reset_password_machine_xenon].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_reset_password_machine_xenon]
    @vc_console_id         nvarchar(16),
    @bin_cert_hash         binary(20),
    @bi_machine_puid       bigint,
    @i_key_enc_key_version int,
    @i_key_version         int,
    @bin_iv                binary(16),
    @bin_key               binary(16),
    @si_hash_bucket        SMALLINT
AS
BEGIN
    SET NOCOUNT ON

    -- Note: Unlike p_xmacs_resetpassord, we don't have do the delete
    -- and then insert because we aren't changing a value in the 
    -- primary key.   
    UPDATE
        [dbo].[t_machine_xenon_keys]
    SET
        i_key_enc_key_version = @i_key_enc_key_version,
        i_key_version         = @i_key_version,
        bin_iv                = @bin_iv,
        bin_key               = @bin_key,
        dt_change_datetime    = getutcdate()
    WHERE
        vc_console_id         = @vc_console_id AND
        bin_cert_hash         = @bin_cert_hash

END
GO

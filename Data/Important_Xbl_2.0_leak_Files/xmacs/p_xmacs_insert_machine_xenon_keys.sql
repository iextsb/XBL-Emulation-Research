IF (OBJECT_ID(N'[dbo].[p_xmacs_insert_machine_xenon_keys]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_insert_machine_xenon_keys] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_insert_machine_xenon_keys].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_insert_machine_xenon_keys].'
END
GO

ALTER  PROCEDURE [dbo].[p_xmacs_insert_machine_xenon_keys](
    @vc_console_id         nvarchar(16), 
    @bin_cert_hash         binary(20),
    @bi_machine_puid       bigint, 
    @i_key_enc_key_version int,
    @i_key_version         int,
    @bin_iv                binary(16),
    @bin_key               binary(16),
    @si_hash_bucket        smallint
    )
    
AS
BEGIN

    SET NOCOUNT ON

    INSERT INTO [dbo].[t_machine_xenon_keys] ( 
        vc_console_id,
        bin_cert_hash,
        bi_machine_puid, 
        i_key_enc_key_version,
        i_key_version,
        bin_iv,
        bin_key,
        si_hash_bucket,
        dt_Change_datetime
    ) VALUES (
        @vc_console_id,
        @bin_cert_hash,
        @bi_machine_puid,
        @i_key_enc_key_version,
        @i_key_version,
        @bin_iv,
        @bin_key,
        @si_hash_bucket,
        GETUTCDATE()
    )

    RETURN 0

END
GO

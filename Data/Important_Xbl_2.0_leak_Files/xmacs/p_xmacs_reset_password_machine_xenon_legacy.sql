IF (OBJECT_ID(N'[dbo].[p_xmacs_reset_password_machine_xenon_legacy]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_reset_password_machine_xenon_legacy] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_reset_password_machine_xenon_legacy].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_reset_password_machine_xenon_legacy].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_reset_password_machine_xenon_legacy]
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

    --
    -- Note: This is the API that is called when the machine has a row in the
    -- legacy tables but does not have a row in the new tables
    --
    BEGIN tran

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

    IF @@rowcount <> 1
    BEGIN
        ROLLBACK tran
        RETURN 1
    END

    DELETE 
    FROM 
        [dbo].[t_user_keys]
    WHERE
        vc_gamertag = @vc_console_id

    IF @@rowcount <> 1
    BEGIN
        ROLLBACK tran
        RETURN 2
    END

    DELETE
    FROM
        [dbo].[t_user_names]
    WHERE
        vc_gamertag = @vc_console_id

    IF @@rowcount < 1
    BEGIN
        ROLLBACK tran
        RETURN 3
    END

    COMMIT tran
    RETURN 0
END
GO

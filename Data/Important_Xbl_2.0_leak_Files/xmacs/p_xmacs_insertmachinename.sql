IF (OBJECT_ID(N'[dbo].[p_xmacs_insertmachinename]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_insertmachinename] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_insertmachinename].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_insertmachinename].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_insertmachinename]
    @name nvarchar(64), 
    @machinepuid bigint, 
    @keyenckeyversion int,
    @keyversion int,
    @iv binary(16),
    @password binary(16),
	@ppa2 binary(8),
	@sppa1 binary(20),
    @si_hash_bucket smallint
AS
BEGIN
    SET NOCOUNT ON

    -- TODO: this should really be transacted

    INSERT INTO dbo.t_user_names ( 
        vc_gamertag, 
        bi_user_puid, 
        si_hash_bucket,
        dt_Change_datetime
    ) VALUES (
        @name,
        @machinepuid,
        @si_hash_bucket,
        GETUTCDATE()
    )

    INSERT INTO dbo.t_user_keys (
        vc_gamertag,
        i_key_enc_key_version,
        i_key_version,
        bin_iv,
        bin_key,
        bin_ppa2,
        bin_sppa1,
        si_hash_bucket,
        dt_Change_datetime
    ) VALUES (
        @name,
	    @keyenckeyversion,
		@keyversion,
		@iv,
		@password,
		@ppa2,
		@sppa1,
		@si_hash_bucket,
		getutcdate()
    )

END
GO

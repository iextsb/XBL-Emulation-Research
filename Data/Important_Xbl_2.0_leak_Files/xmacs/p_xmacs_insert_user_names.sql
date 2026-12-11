IF (OBJECT_ID(N'[dbo].[p_xmacs_insert_user_names]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_insert_user_names] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_insert_user_names].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_insert_user_names].'
END
GO

ALTER  PROCEDURE [dbo].[p_xmacs_insert_user_names](
    @name nvarchar(64), 
    @machinepuid bigint, 
    @keyenckeyversion int,
    @keyversion int,
    @iv binary(16),
    @password binary(16),
    @ppa2 binary(8),
    @sppa1 binary(20),
    @si_hash_bucket smallint
    )

AS
BEGIN

    SET NOCOUNT ON

    --block xbox360 calls so that old versions of MachineBan will fail rather than creating ambiguous machine accounts
    if (@machinepuid & cast(0xffff000000000000 as bigint)) = cast(0xfa00000000000000 as bigint)
    begin
        return 3
    end

    --add the name and key atomically
    begin tran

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

    if @@rowcount <> 1
    begin
        rollback tran
        return 1
    end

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

    if @@rowcount <> 1
    begin
        rollback tran
        return 2
    end

    commit tran
    return 0

END
GO

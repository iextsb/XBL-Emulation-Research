IF (OBJECT_ID(N'[dbo].[p_xmacs_reset_password_machine_pc]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_reset_password_machine_pc] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_reset_password_machine_pc].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_reset_password_machine_pc].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_reset_password_machine_pc]
    @vc_console_id         nvarchar(16),
    @bi_machine_puid       bigint,
    @i_key_enc_key_version int,
    @i_key_version         int,
    @bin_iv                binary(16),
    @bin_key               binary(16),
    @bin_ppa2              binary(8),
    @bin_sppa1             binary(20),
    @si_hash_bucket        smallint
AS
-- NOTE:
--
-- Webstore has issues with its replication stored procedures in that any UPDATEs that change
-- a column which is part of the primary key cause the Webstore replication to fail.  Because
-- of this, UPDATEs to t_user_keys and t_xenon_user_keys which changed primary key column(s)
-- have been replaced with a DELETE and subsequent INSERT.
--
-- A key version of 0 is invalid, but the refurb tool will create machine accounts with this 
-- version. We need to "auto-reset" these accounts without affecting any previous, but valid,
-- key versions.
--

BEGIN
    SET NOCOUNT ON

    -- Only do work if this is a PC machine account
    if (@bi_machine_puid & cast(0xFFFF000000000000 as bigint)) <> cast(0xFB00000000000000 as bigint)
    begin
        return 3   
    end

    begin tran

    -- make sure that the row exists in t_user_names first
    if not exists( select null from dbo.t_user_names where vc_gamertag = @vc_console_id )
    begin
        insert into dbo.t_user_names(
            vc_gamertag,
            bi_user_puid,
            si_hash_bucket,
            dt_Change_datetime
        ) values (
            @vc_console_id,
            @bi_machine_puid,
            @si_hash_bucket,
            GETUTCDATE()
        )
        
        if @@rowcount <> 1
        begin
            rollback tran
            return 1
        end
    end    
    
    -- remove the old row(s)
    delete from dbo.t_user_keys
    where
        vc_gamertag = @vc_console_id
        AND 
        (
            i_key_version = @i_key_version OR 
            i_key_version = 0
        )

    -- insert the row with the new primary key
    insert into dbo.t_user_keys (
        vc_gamertag,
        bin_key,
        bin_iv,
        i_key_version,
        i_key_enc_key_version,
        bin_sppa1,
        bin_ppa2,
        si_hash_bucket
    ) values (
        @vc_console_id,
        @bin_key,
        @bin_iv,
        @i_key_version,
        @i_key_enc_key_version,
        @bin_sppa1,
        @bin_ppa2,
        @si_hash_bucket
    )
    if @@rowcount <> 1
    begin
        rollback tran
        return 2
    end
    
    commit TRAN

END
GO

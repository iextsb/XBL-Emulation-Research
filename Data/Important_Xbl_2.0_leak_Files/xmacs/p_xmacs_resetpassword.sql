IF (OBJECT_ID(N'[dbo].[p_xmacs_resetpassword]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_resetpassword] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_resetpassword].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_resetpassword].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_resetpassword]
    @name nvarchar(64),
    @keyenckeyversion int,
    @keyversion int,
    @iv binary(16),
    @password binary(16),
    @ppa2 binary(8),
    @sppa1 binary(20)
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

    DECLARE @si_hash_bucket SMALLINT

    BEGIN TRAN

    -- find the hash bucket
    SELECT
        @si_hash_bucket = si_hash_bucket
    FROM
        dbo.t_user_keys WITH (UPDLOCK)
    WHERE
        vc_gamertag = @name
        AND (
            i_key_version = @keyversion OR 
            i_key_version = 0
        )

    -- @@@ what to do if @si_hash_bucket is null?  should be invalid, but stranger things 
    -- have happened.

    -- remove the old row
    DELETE FROM dbo.t_user_keys
    WHERE
        vc_gamertag = @name
        AND (
            i_key_version = @keyversion OR 
            i_key_version = 0
        )

    -- insert the row with the new primary key
    INSERT INTO dbo.t_user_keys (
        vc_gamertag,
        bin_key,
        bin_iv,
        i_key_version,
        i_key_enc_key_version,
        bin_sppa1,
        bin_ppa2,
        si_hash_bucket
    ) VALUES (
        @name,
        @password,
        @iv,
        @keyversion,
        @keyenckeyversion,
        @sppa1,
        @ppa2,
        @si_hash_bucket
    )

    COMMIT TRAN

END
GO

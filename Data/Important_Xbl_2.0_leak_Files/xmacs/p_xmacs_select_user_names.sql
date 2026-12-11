IF (OBJECT_ID(N'[dbo].[p_xmacs_select_user_names]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_select_user_names] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_select_user_names].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_select_user_names].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_select_user_names]
    @name nvarchar(64), 
    @machinepuid bigint out, 
    @keyenckeyversion int out,
    @keyversion int out,
    @iv binary(16) out,
    @password binary(16) out,
	@ppa2 binary(8) out,
	@sppa1 binary(20) out,
    @si_hash_bucket smallint out
AS
BEGIN


    SET NOCOUNT ON

    select 
        @machinepuid = bi_user_puid, 
	@si_hash_bucket = si_hash_bucket
	FROM dbo.t_user_names 
	WHERE vc_gamertag = @name

if @@rowcount <> 1
begin
	return 1
end


    select 
        @keyenckeyversion = i_key_enc_key_version,
        @keyversion = i_key_version,
        @iv = bin_iv,
        @password = bin_key,
        @ppa2 = bin_ppa2,
        @sppa1 = bin_sppa1
 	FROM dbo.t_user_keys
	WHERE vc_gamertag = @name

if @@rowcount <> 1
begin
	return 2
end

return 0

END
GO

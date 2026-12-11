IF (OBJECT_ID(N'[dbo].[p_xmacs_token_from_pc_puid]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_token_from_pc_puid] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_token_from_pc_puid].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_token_from_pc_puid].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_token_from_pc_puid](@puid BIGINT)
as
BEGIN
SET NOCOUNT ON

SELECT bin_voucher_hash FROM dbo.t_pc_accounts WHERE bi_machine_puid = @puid

END
GO

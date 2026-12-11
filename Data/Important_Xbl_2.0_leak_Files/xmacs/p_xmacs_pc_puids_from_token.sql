IF (OBJECT_ID(N'[dbo].[p_xmacs_pc_puids_from_token]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_pc_puids_from_token] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_pc_puids_from_token].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_pc_puids_from_token].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_pc_puids_from_token](@token BINARY(20))
as
BEGIN
SET NOCOUNT ON

SELECT bi_machine_puid FROM dbo.t_pc_accounts WHERE bin_voucher_hash = @token

END
GO

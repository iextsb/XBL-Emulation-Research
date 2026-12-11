IF (OBJECT_ID(N'[dbo].[p_xmacs_set_voucher_status]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_set_voucher_status] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_set_voucher_status].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_set_voucher_status].'
END
GO

ALTER procedure [dbo].[p_xmacs_set_voucher_status](@bin_voucher_hash binary(20), @i_voucher_status_id int)
as
SET NOCOUNT ON

UPDATE dbo.t_vouchers set i_voucher_status_id = @i_voucher_status_id WHERE bin_voucher_hash = @bin_voucher_hash
IF (@@rowcount = 1)
     return 0
ELSE
    return -1
GO

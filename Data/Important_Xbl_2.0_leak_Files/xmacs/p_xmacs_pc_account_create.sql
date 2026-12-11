IF (OBJECT_ID(N'[dbo].[p_xmacs_pc_account_create]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_pc_account_create] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_pc_account_create].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_pc_account_create].'
END
GO

ALTER procedure [dbo].[p_xmacs_pc_account_create] (
    @bin_voucher_hash binary(20),
    @b_pc_id          binary(8),
    @bi_machine_puid  bigint,
    @si_hash_bucket   smallint,
    @bi_passport_puid bigint = 0     -- default for ZDT only
)
as
begin
    set nocount on
    
    -- Insert account
    insert into dbo.t_pc_accounts (
        bin_voucher_hash,
        b_pc_id,
        bi_machine_puid,
        si_hash_bucket,
        dt_Change_datetime,
        bi_passport_puid
    )
    values (
        @bin_voucher_hash,
        @b_pc_id,
        @bi_machine_puid,
        @si_hash_bucket,
        GetUtcDate(),
        @bi_passport_puid
    )

    if @@error <> 0
    begin
        return -1
    end

    return 0x0
end
GO

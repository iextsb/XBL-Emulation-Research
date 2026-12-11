IF (OBJECT_ID(N'[dbo].[p_xmacs_pc_account_lookup]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_pc_account_lookup] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_pc_account_lookup].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_pc_account_lookup].'
END
GO

ALTER procedure [dbo].[p_xmacs_pc_account_lookup] (
    @voucherXml	      nvarchar(max),
    @bin_voucher_hash binary(20),
	@b_pc_id          binary(8),
    @bi_machine_puid  bigint output 
)
as
--validates the offers passed and returns the codes appropriately
--<vouchers>
--  <voucher bi_offer_id="1" i_use_count="1" i_voucher_status_id="1" />
--</vouchers>
begin
    set nocount on
    
    -- Verify voucher
    declare @voucher_xml xml
	declare @i_voucher_status_id int
    declare @i_use_count int
	declare @tempVoucher table
    (
        bi_offer_id bigint primary key,
        i_use_count int,
        i_voucher_status_id int
    )

	set @voucher_xml=convert(xml,@voucherXml)
	--insert xml into temporary table for subsequent join operations
    insert into @tempVoucher 
    select		
             T.c.value('@bi_offer_id','bigint')
            ,T.c.value('@i_use_count','int')
            ,T.c.value('@i_voucher_status_id','int')
    from @voucher_xml.nodes('vouchers/voucher') T(c)	
    
    select 
        @i_voucher_status_id = tempVoucher.i_voucher_status_id,
        @i_use_count = tempVoucher.i_use_count
    from @tempVoucher tempVoucher
    inner join dbo.t_offers o on (o.bi_offer_id = tempVoucher.bi_offer_id)
    where 
    o.i_offer_type_id = 0x00040000 -- PcAccountCreationOffer
    
    if @i_voucher_status_id is null or @i_voucher_status_id = 1
    begin
        return 1 -- Invalid voucher
    end

    if @i_voucher_status_id = 2
    begin
        return 2 -- Voucher banned
    end

    if @i_voucher_status_id <> 0
    begin
        return -1
    end
    
    -- Look for machine account given token and pc-id

    select @bi_machine_puid = bi_machine_puid
    from dbo.t_pc_accounts
    where
        bin_voucher_hash = @bin_voucher_hash
        and b_pc_id = @b_pc_id

    if @bi_machine_puid is null
    begin
        -- Machine account was not found. Check whether the voucher can still be used. If 
        -- the voucher's i_use_count is -1, the voucher has unlimited use. Otherwise it 
        -- determines how many times the voucher can be used.

        if @i_use_count <> -1
        begin
            -- Count how many accounts were created with the voucher

            declare @uses int
            select @uses = count(*)
            from dbo.t_pc_accounts
            where bin_voucher_hash = @bin_voucher_hash

            if @uses >= @i_use_count
            begin
                return 4 -- Voucher usage exceeded
            end
        end
        
        return 3 -- account was not found
    end

    return 0
end
GO

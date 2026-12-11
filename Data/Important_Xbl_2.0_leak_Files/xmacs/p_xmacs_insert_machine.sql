IF (OBJECT_ID(N'[dbo].[p_xmacs_insert_machine]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_insert_machine] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_insert_machine].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_insert_machine].'
END
GO

ALTER procedure [dbo].[p_xmacs_insert_machine](
    @vc_console_id          nvarchar(15), 
    @bi_machine_puid        bigint, 
    @si_hash_bucket         smallint,
    @i_cert_console_type    int         = NULL,
    @bin_cert_part_number   binary(11)  = NULL,
    @dt_block_start_date    datetime    = NULL,
    @dt_block_end_date      datetime    = NULL,
    @i_blocked_reason       int         = 0
)
as
begin

    set nocount on

    declare @dt_now datetime = GETUTCDATE()

    insert into dbo.t_machines (
        vc_serial_num, 
        bi_machine_puid, 
        dt_blocked_date, 
        dt_reset_date, 
        dt_change_datetime, 
        si_hash_bucket,
        i_cert_console_type,
        bin_cert_part_number
    ) 
    values ( 
        @vc_console_id,
        @bi_machine_puid,
        '9999-12-31 0:0:0.0', 
        @dt_now,
        @dt_now,
        @si_hash_bucket,
        isnull(@i_cert_console_type, 0),
        isnull(@bin_cert_part_number, 0)
    )

    -- Optionally set the machine ban information
    if @i_blocked_reason <> 0
    begin
        exec [dbo].[p_xmacs_update_machine_ban]
            @bi_machine_puid = @bi_machine_puid,
            @i_reason_code   = @i_blocked_reason,
            @dt_start        = @dt_block_start_date,
            @dt_end          = @dt_block_end_date,
            @si_hash_bucket  = @si_hash_bucket
    end
end
GO

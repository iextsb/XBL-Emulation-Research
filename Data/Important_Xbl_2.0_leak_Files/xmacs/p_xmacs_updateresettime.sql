IF (OBJECT_ID(N'[dbo].[p_xmacs_updateresettime]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_updateresettime] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_updateresettime].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_updateresettime].'
END
GO

ALTER  procedure [dbo].[p_xmacs_updateresettime](
    @vc_serialnum           nvarchar(15), 
    @bi_machine_puid        bigint, 
    @si_hash_bucket         smallint,
    @i_cert_console_type    int         = null,
    @bin_cert_part_number   binary(11)  = null
)
as
begin
    set nocount on

    if not exists(select bi_machine_puid 
                  from dbo.t_machines 
                  where bi_machine_puid=@bi_machine_puid )
    begin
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
            @vc_serialnum, 
            @bi_machine_puid, 
            '9999-12-31 0:0:0.0', 
            getutcdate(), 
            getutcdate(), 
            @si_hash_bucket,
            isnull(@i_cert_console_type, 0),
            isnull(@bin_cert_part_number, 0)
        )
    end
    else
    begin
        -- Update reset time and console cert fields
        update dbo.t_machines 
        set 
            dt_reset_date        = getutcdate(), 
            dt_change_datetime   = getutcdate(),
            i_cert_console_type  = isnull(@i_cert_console_type, i_cert_console_type),
            bin_cert_part_number = isnull(@bin_cert_part_number, bin_cert_part_number)
        where 
            bi_machine_puid = @bi_machine_puid
    end
end
GO

IF (OBJECT_ID(N'[dbo].[p_xmacs_insertmachine]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_insertmachine] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_insertmachine].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_insertmachine].'
END
GO

ALTER procedure [dbo].[p_xmacs_insertmachine](
    @serialnum              nvarchar(15), 
    @machinepuid            bigint, 
    @si_hash_bucket         smallint,
    @i_cert_console_type    int         = null,
    @bin_cert_part_number   binary(11)  = null
)
as
begin

    set nocount on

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
        @serialnum, 
        @machinepuid, 
        '9999-12-31 0:0:0.0', 
        getutcdate(), 
        getutcdate(), 
        @si_hash_bucket,
        isnull(@i_cert_console_type, 0),
        isnull(@bin_cert_part_number, 0)
    )
end
GO

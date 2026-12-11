IF (OBJECT_ID(N'[dbo].[p_xmacs_get_machine_account]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_get_machine_account] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_get_machine_account].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_get_machine_account].'
END
GO

ALTER procedure [dbo].[p_xmacs_get_machine_account]
    @bi_machine_puid bigint
as
begin
    set nocount on

    select
        vc_serial_num,
        dt_blocked_date,
        dt_reset_date,
        ti_beta_user,
        isnull(i_beta_title_id, 0),
        dt_change_datetime
    from
        dbo.t_machines
    where
        bi_machine_puid = @bi_machine_puid
end
GO

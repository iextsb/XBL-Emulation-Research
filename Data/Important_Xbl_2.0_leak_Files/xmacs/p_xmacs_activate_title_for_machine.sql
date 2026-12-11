IF (OBJECT_ID(N'[dbo].[p_xmacs_activate_title_for_machine]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_activate_title_for_machine] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_activate_title_for_machine].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_activate_title_for_machine].'
END
GO

ALTER procedure [dbo].[p_xmacs_activate_title_for_machine] (
    @bi_machine_puid        bigint,
    @i_title_id             int,
    @ti_console_type_id     tinyint,
    @si_hash_bucket         smallint,
    @dt_activation_end      datetime = '12/31/9999'
)
as
begin
    set nocount on
    
    -- @@@ Question: should we only create a row if the title requires activation, or 
    -- should we always do it?
    
    if not exists (
        select null from dbo.t_machine_title_activations 
        where   
            bi_machine_puid = @bi_machine_puid
            and i_title_id = @i_title_id
            and ti_console_type_id = @ti_console_type_id
    )
    begin
        insert into dbo.t_machine_title_activations (
            bi_machine_puid,
            i_title_id,
            ti_console_type_id,
            dt_activation_start,
            dt_activation_end,
            si_hash_bucket,
            dt_Change_datetime
        )
        values (
            @bi_machine_puid,
            @i_title_id,
            @ti_console_type_id,
            getutcdate(),
            @dt_activation_end,
            @si_hash_bucket,
            getutcdate()
        )

        return 0 -- title activated

    end
    else
    begin
        -- This machine already activatd this title. We'll update the activation end date 
        -- only.
        
        update dbo.t_machine_title_activations set
            dt_activation_end = @dt_activation_end,
            dt_Change_datetime = getutcdate()
        where
            bi_machine_puid = @bi_machine_puid
            and i_title_id = @i_title_id
            and ti_console_type_id = @ti_console_type_id

        return 1 -- title already activated

    end

end
GO

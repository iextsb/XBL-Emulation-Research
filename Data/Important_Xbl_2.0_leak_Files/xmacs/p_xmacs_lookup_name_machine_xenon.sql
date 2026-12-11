IF (OBJECT_ID(N'[dbo].[p_xmacs_lookup_name_machine_xenon]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_lookup_name_machine_xenon] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_lookup_name_machine_xenon].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_lookup_name_machine_xenon].'
END
GO

ALTER procedure [dbo].[p_xmacs_lookup_name_machine_xenon]
    @vc_console_id NVARCHAR(16),
    @bin_cert_hash BINARY(20)
as
BEGIN
    SET NOCOUNT ON
    DECLARE @dt_now datetime = GETUTCDATE()
    
    DECLARE @result_table TABLE(
        bi_machine_puid    bigint,
        dt_Change_datetime datetime,
        i_legacy           int
        )
    
    --
    -- Look to see if this console is banned by console id
    --
    -- Note: There is an index on t_machine_banned_console_id that
    -- sorts machine by the dt_since in a desc order.
    --
    SELECT TOP 1
        b.dt_since                     AS dt_blocked_start,
        cast('12-31-9999' AS datetime) AS dt_blocked_end,
        b.i_reason_code                AS i_blocked_reason
    FROM
        [dbo].[t_machine_banned_console_id] b
    WHERE 
        b.vc_console_id = @vc_console_id
    ORDER BY
        b.dt_since ASC

    --
    -- First lookup from the new tables
    --
    INSERT INTO @result_table
        SELECT
            t.bi_machine_puid,
            t.dt_Change_datetime,
            0 AS i_legacy
        FROM
            [dbo].[t_machine_xenon_keys] t
        WHERE
            t.vc_console_id = @vc_console_id AND
            t.bin_cert_hash = @bin_cert_hash

    --
    -- Second, if nothing found, look at the old tables
    -- 
    IF @@ROWCOUNT = 0
    BEGIN
        INSERT INTO @result_table
            SELECT 
                t.bi_user_puid,
                t.dt_Change_datetime,
                1 AS i_legacy
            FROM
                [dbo].[t_user_names] t
            WHERE
                t.vc_gamertag = @vc_console_id
    END
    
    --
    -- Send back the found rows
    --
    SELECT 
        t.bi_machine_puid,
        t.dt_Change_datetime,
        t.i_legacy
    FROM
        @result_table t

END
GO

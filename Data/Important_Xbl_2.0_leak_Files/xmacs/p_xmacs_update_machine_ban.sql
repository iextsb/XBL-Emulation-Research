IF (OBJECT_ID(N'[dbo].[p_xmacs_update_machine_ban]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_update_machine_ban] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_update_machine_ban].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_update_machine_ban].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_update_machine_ban] (
    @bi_machine_puid bigint,
    @i_reason_code   int = 0x8015190D,
    @dt_start        datetime,
    @dt_end          datetime = '12-31-9999',
    @si_hash_bucket  smallint
)
AS
BEGIN
    SET nocount ON
    DECLARE @dt_now datetime = GETUTCDATE()

    --
    -- Insert or update the row in t_machine_banned.
    --
    -- This stored procedure keeps at most one row for a given 
    -- machine puid and reason code. The row will only be updated
    -- if the ban end time is further in the future then the
    -- row's current end time.
    --
    -- This explicitly means that this stored procedure cannot
    -- be used to shorten the length of a ban. The ban should
    -- undone first if the desire is to shorten it
    --

    MERGE INTO [dbo].[t_machine_banned] AS [target]
    USING (
        VALUES(
            @bi_machine_puid, 
            @i_reason_code, 
            @dt_start, 
            @dt_end, 
            @si_hash_bucket
            )
        ) AS [source]
        (
            bi_machine_puid,
            i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket        
        )
    ON
        [target].bi_machine_puid = [source].bi_machine_puid and
        [target].i_reason_code   = [source].i_reason_code
    WHEN MATCHED THEN
        UPDATE SET
            dt_start = (
                CASE WHEN source.dt_start < target.dt_start
                THEN source.dt_start 
                ELSE target.dt_start 
                END
                ),
            dt_end   = (
                CASE WHEN source.dt_end   > target.dt_end   
                THEN source.dt_end   
                ELSE target.dt_end 
                END
                ),
            dt_Change_datetime = @dt_now
    WHEN NOT MATCHED THEN
        INSERT(
            bi_machine_puid,
            i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket,
            dt_Change_datetime
            )
        VALUES(
            bi_machine_puid,
            i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket,
            @dt_now
            )
    ;

    --
    -- Insert a corresponding row in t_machine_banned_history
    --
    -- Note: Unlike other writes to this table, we use the start time of
    -- the ban as the timestamp point. The reason for this that we don't
    -- want to have more than one record for this type of ban
    --
    MERGE INTO [dbo].[t_machine_banned_history] AS [target]
    USING (
        VALUES(
            @bi_machine_puid,
            @i_reason_code,
            @dt_start,
            @dt_end,
            @si_hash_bucket
            )
        ) AS [source]
        (
            bi_machine_puid,
            i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket
        )
    ON
        [target].bi_machine_puid = [source].bi_machine_puid AND
        [target].dt_timestamp    = @dt_start
    WHEN NOT MATCHED THEN
        INSERT(
            bi_machine_puid,
            dt_timestamp,
            i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket,
            dt_Change_datetime
            )
        VALUES(
            [source].bi_machine_puid,
            @dt_start,
            @i_reason_code,
            dt_start,
            dt_end,
            si_hash_bucket,
            @dt_now
            )
    ;

END
GO

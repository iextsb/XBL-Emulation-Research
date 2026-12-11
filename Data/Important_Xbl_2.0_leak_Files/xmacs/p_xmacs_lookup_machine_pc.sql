IF (OBJECT_ID(N'[dbo].[p_xmacs_lookup_machine_pc]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_lookup_machine_pc] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_lookup_machine_pc].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_lookup_machine_pc].'
END
GO

ALTER procedure [dbo].[p_xmacs_lookup_machine_pc]
    @bi_machine_puid bigint
AS
BEGIN
    SET NOCOUNT ON

    DECLARE @dt_block_date datetime = null
    DECLARE @dt_reset_date datetime
    DECLARE @dt_now        datetime = GETUTCDATE()
    DECLARE @i_rows        int

    --
    -- Grab the dt_reset_date from t_machines to indicate when
    -- the password for this machine account was last reset
    --
    SELECT
        @dt_reset_date = m.dt_reset_date
    FROM
        [dbo].[t_machines] m
    WHERE
        m.bi_machine_puid = @bi_machine_puid

    --
    -- Track how many rows we found
    --
    SET @i_rows = @@ROWCOUNT

    --
    -- Find the earliest block that in the range of possible bans
    -- where this console is banned
    --
    SELECT top 1
        @dt_block_date = m.dt_start
    FROM
        [dbo].[t_machine_banned] m
    WHERE
        m.bi_machine_puid =  @bi_machine_puid AND
        m.dt_end          >  @dt_now          AND
        m.dt_start        <= @dt_now
    ORDER BY
        dt_start ASC

    --
    -- Return both values
    --
    SELECT
        @dt_block_date as dt_block_date,
        @dt_reset_date as dt_reset_date,
        @i_rows        as i_found
END
GO

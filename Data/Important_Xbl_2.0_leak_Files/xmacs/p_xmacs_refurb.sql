IF (OBJECT_ID(N'[dbo].[p_xmacs_refurb]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_refurb] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_refurb].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_refurb].'
END
GO

ALTER procedure [dbo].[p_xmacs_refurb](@puid bigint)
as

SET NOCOUNT ON

begin tran

--Clear subscriptions
DELETE FROM dbo.t_subscriptions WHERE bi_primary_puid = @puid and i_puid_is_machine = 1

--Remove from beta
UPDATE dbo.t_machines set ti_beta_user = 0 WHERE bi_machine_puid = @puid

if @@ROWCOUNT = 0
begin
	rollback tran
	return 1
end

--Unban machine
UPDATE dbo.t_machines set dt_blocked_date = '9999-12-31 0:0:0.0', dt_Change_datetime = GETUTCDATE() where bi_machine_puid = @puid

if @@ROWCOUNT = 0
begin
	rollback tran
	return 2
end

commit tran

return 0
GO

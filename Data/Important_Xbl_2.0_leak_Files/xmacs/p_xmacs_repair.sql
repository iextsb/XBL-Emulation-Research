IF (OBJECT_ID(N'[dbo].[p_xmacs_repair]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_repair] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_repair].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_repair].'
END
GO

ALTER procedure [dbo].[p_xmacs_repair](@old_puid bigint, @new_puid bigint)
as

SET NOCOUNT ON

begin tran

--Update subscriptions
UPDATE dbo.t_subscriptions SET bi_primary_puid = @new_puid WHERE bi_primary_puid = @old_puid

--Update beta
declare @beta_status tinyint;

--get beta status of old
SELECT @beta_status = ti_beta_user 
	FROM dbo.t_machines 
	WHERE bi_machine_puid = @old_puid;
	
if @@ROWCOUNT = 0
begin
	rollback tran
	return 1
end

--set beta status of new to beta status of old
UPDATE dbo.t_machines SET ti_beta_user = @beta_status WHERE bi_machine_puid = @new_puid

if @@ROWCOUNT = 0
begin
	rollback tran
	return 1
end

--set beta status of old to 0
UPDATE dbo.t_machines SET ti_beta_user = 0 WHERE bi_machine_puid = @old_puid

if @@ROWCOUNT = 0
begin
	rollback tran
	return 1
end

--Unban machine
UPDATE dbo.t_machines set dt_blocked_date = '9999-12-31 0:0:0.0', dt_Change_datetime = GETUTCDATE() where bi_machine_puid = @old_puid

if @@ROWCOUNT = 0
begin
	rollback tran
	return 2
end

commit tran

return 0
GO

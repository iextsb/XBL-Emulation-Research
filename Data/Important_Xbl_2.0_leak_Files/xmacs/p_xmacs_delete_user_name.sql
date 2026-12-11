IF (OBJECT_ID(N'[dbo].[p_xmacs_delete_user_name]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_delete_user_name] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_delete_user_name].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_delete_user_name].'
END
GO

ALTER procedure [dbo].[p_xmacs_delete_user_name](@name varchar(100))
as

SET NOCOUNT ON

begin tran

DELETE FROM t_user_keys WHERE vc_gamertag = @name

if @@rowcount <> 1
begin
	rollback tran
	return 1
end

DELETE FROM t_user_names WHERE vc_gamertag = @name

if @@rowcount <> 1
begin
	rollback tran
	return 1
end

commit tran
return 0
GO

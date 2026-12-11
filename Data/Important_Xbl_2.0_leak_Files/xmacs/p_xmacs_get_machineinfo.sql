IF (OBJECT_ID(N'[dbo].[p_xmacs_get_machineinfo]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_get_machineinfo] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_get_machineinfo].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_get_machineinfo].'
END
GO


ALTER procedure [dbo].[p_xmacs_get_machineinfo] ( @serialnum char(12) )
as
SET NOCOUNT ON

SELECT 	m.OnlineKeyVer,
        m.IsActive,
        m.SPPA1,
        m.SequenceNumber,
        m.OnLineKey
  FROM  dbo.OnlineGaming m
  INNER JOIN dbo.Part_Table p ON (p.PartNumber = m.PartNumber)
  WHERE m.SerialNumber = @serialnum
GO

/*  p_xmacs_get_machineinfo
 *
 *  Given a Serial Number, returns the machines online key and online key version.
 *
 *  Argument: serialnum
 *  Returns: via return values.
 *                                  
 */

          
if not exists (select name 
               from   sysobjects 
               where  type = 'p' and 
                      name = 'p_xmacs_get_machineinfo')
begin 
    exec('create procedure p_xmacs_get_machineinfo as raiserror(''Empty Stored Procedure!'', 16, 1) with seterror')
    if (@@error = 0)
        print 'Successfully created empty stored procedure p_xmacs_get_machineinfo.'
    else
        print 'FAILED to create stored procedure p_xmacs_get_machineinfo.'
end  

go

alter procedure dbo.p_xmacs_get_machineinfo ( @serialnum char(12) )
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

go

GRANT EXECUTE ON dbo.p_xmacs_get_machineinfo TO generole
go
 
print 'Successfully created stored procedure p_xmacs_get_machineinfo' 

/*  p_xmacs_update_SeqNo
 *
 *  Given a Serial Number and SPPA1 data, this updates the SequenceNumber
 *
 *  Argument: serialnum, SPPA1
 *  Returns: via return values.
 *                                  
 */

          
if not exists (select name 
               from   sysobjects 
               where  type = 'p' and 
                      name = 'p_xmacs_update_SeqNo')
begin 
    exec('create procedure p_xmacs_update_SeqNo as raiserror(''Empty Stored Procedure!'', 16, 1) with seterror')
    if (@@error = 0)
        print 'Successfully created empty stored procedure p_xmacs_update_SeqNo.'
    else
        print 'FAILED to create stored procedure p_xmacs_update_SeqNo.'
end  

go

ALTER  procedure dbo.p_xmacs_update_SeqNo( @serialnum char(12), @SPPA1 binary(20), @newSeqNo int OUTPUT , @status int OUTPUT)
AS

SET NOCOUNT ON

declare @seqno          int
declare @err            int
declare @rowcount       int
declare @vc_msg varchar(100)

set @newSeqNo = 0
set @err = 0
set @status = 0

        
-- start the transaction    
begin transaction

    -- get the highest sequence number for this serial number.
    select @seqno = MAX(SequenceNumber)
        from    dbo.OnlineGaming (UPDLOCK) 
        where   SerialNumber = @serialnum
    select @err = @@ERROR, @rowcount = @@ROWCOUNT
    if @err != 0 
        goto exit_label
    if @rowcount < 1
        begin	    
            select @err = -1027
            goto exit_label
        end

    -- update the desired entry with the highest sequence number.
    update dbo.OnlineGaming 
        set     SequenceNumber = @seqno + 1, SequenceChangeDate = getutcdate()
        where   SerialNumber = @serialnum  
            AND SPPA1 = @SPPA1
            AND ( SequenceNumber = 0 OR SequenceNumber IS NULL )
    select @err = @@ERROR, @rowcount = @@ROWCOUNT

	if @rowcount = 0
	begin
	    select @err = -1028
	    goto silent_exit_label
	end
	if @rowcount > 1
	begin
        select @err = -1027
        goto exit_label
	end
	if @err != 0
        goto exit_label

    select @newSeqNo = (@seqno + 1)

    -- commit the transation
    commit transaction

    return 0

silent_exit_label:

    select @status = @err
    -- failed somehow so rollback and return error.
    rollback transaction

    return 0

exit_label:


    select @status = @err

    -- failed somehow so rollback and return error.
    rollback transaction

return @err

go


GRANT EXECUTE ON dbo.p_xmacs_update_SeqNo TO generole
go
 
print 'Successfully created stored procedure p_xmacs_update_SeqNo' 

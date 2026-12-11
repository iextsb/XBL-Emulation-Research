IF (OBJECT_ID(N'[dbo].[p_xmacs_get_offer_titles]', 'P') IS NULL)
BEGIN
    EXEC('create procedure [dbo].[p_xmacs_get_offer_titles] as raiserror(''empty stored procedure!!'', 16, 1) with seterror')
    IF (@@ERROR = 0)
        PRINT 'Successfully created empty stored procedure [dbo].[p_xmacs_get_offer_titles].'
    ELSE
        PRINT 'Failed to create stored procedure [dbo].[p_xmacs_get_offer_titles].'
END
GO

ALTER PROCEDURE [dbo].[p_xmacs_get_offer_titles]
(
    @bi_offer_id        BIGINT,
    @i_platform_type    INT
)
AS
BEGIN
    SET NOCOUNT ON
    
    DECLARE @ti_console_type_id TINYINT
    SET @ti_console_type_id = dbo.fn_convert_platform_to_console_type(@i_platform_type) 
       
    SELECT  
        tof.i_title_id,
        ti.f_requires_activation
    FROM 
        t_title_offers tof
    INNER JOIN 
        t_title_info ti ON tof.i_title_id = ti.i_title_id
    WHERE 
        tof.bi_offer_id = @bi_offer_id
        AND ti.ti_console_type_id = @ti_console_type_id

    RETURN 0

END
GO

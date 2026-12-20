:ON ERROR EXIT
USE [C:\Windows\NSRetailPOS\NSRETAILPOS.MDF]
GO
-- POS 1.8.3 to 1.8.4. Run through RunSQL.bat before billing.
-- Includes the offer 1006 price mismatch fix. No historical bills are modified.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;
    IF (SELECT COUNT(*) FROM dbo.TBLCONFIG WITH (UPDLOCK, HOLDLOCK) WHERE CONFIGNAME = N'DBVersion') <> 1
        OR NOT EXISTS (SELECT 1 FROM dbo.TBLCONFIG WHERE CONFIGNAME = N'DBVersion' AND CONFIGVALUE IN (N'1.8.3', N'1.8.4'))
        THROW 50420, 'Expected POS DB 1.8.3 or 1.8.4. Apply earlier updates first.', 1;

    -- Preserve unknown production edits. Compare from the first parameter,
    -- ignoring formatting and CREATE vs ALTER in the header.
    DECLARE @Unexpected sysname, @Message nvarchar(2048);
    SELECT TOP (1) @Unexpected = P.ProcName
    FROM (VALUES
        (N'dbo.POS_USP_CU_BILLDETAIL_V2',
         0x90FAD5DED8E5FFA12D5531099654217C92B328C0A1DBDF59703D19418DAEFA22,
         0xCD62C5BC2B5DBEE6B899D28C1B6911D77BA816F478E7DF71E6BADD27100D2EDE),
        (N'dbo.POS_USP_FINISH_BILL',
         0x337E69F43F6FB1581CD29744C134510437218793B77C2B4D96A2D9F3A51A4F76,
         0xABEA31998C91D446F3D100ED2A4FED427644EEFCEE66BF1811FCCC68C12F99BD),
        (N'dbo.POS_USP_RECALCULATE_OFFER1006',
         0x3668BCAB1FB5F3472A6159895A9FB1FA0DD0103D87D833CAA3E9DD2B10BC5725,
         0xE59099D57B1A658709DD0B59C2821DF4F0CBB7691B0B29C82B64192F78346C17)
    ) P(ProcName, OriginalHash, PatchedHash)
    CROSS APPLY (SELECT OBJECT_DEFINITION(OBJECT_ID(P.ProcName, N'P'))) D(Definition)
    CROSS APPLY (SELECT SUBSTRING(D.Definition, CHARINDEX(N'@BillID', D.Definition), LEN(D.Definition))) B(Body)
    WHERE D.Definition IS NULL OR HASHBYTES('SHA2_256',
        REPLACE(REPLACE(REPLACE(REPLACE(B.Body, CHAR(13), ''), CHAR(10), ''), CHAR(9), ''), ' ', ''))
        NOT IN (P.OriginalHash, P.PatchedHash);
    IF @Unexpected IS NOT NULL
    BEGIN
        SET @Message = CONCAT('Unexpected POS definition for ', @Unexpected, '. Export the procedure for review before updating.');
        THROW 50421, @Message, 1;
    END;

    EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[POS_USP_CU_BILLDETAIL_V2]
@BillID int
    , @ItemPriceID INT
    , @Quantity INT
    , @WeightInKgs DECIMAL(7, 2)
    , @UserID INT
    , @BillDetailID INT
    , @IsBillOfferItem BIT = 0
    , @BillOfferPrice DECIMAL(7, 2) = 0
AS
BEGIN

    DECLARE @QuantityOrWeightMultiplier DECIMAL(7, 2)

    SELECT
        @BillDetailID = BILLDETAILID,
    @Quantity = @Quantity + ISNULL(BD.QUANTITY, 0),
    @WeightInKgs = @WeightInKgs + ISNULL(BD.WEIGHTINKGS, 0)
    FROM POS_BILLDETAIL BD
    WHERE BD.BILLID = @BillID
    AND BD.ITEMPRICEID = @ItemPriceID
    AND BD.DELETEDDATE IS NULL
    AND @BillDetailID <= 0  AND @IsBillOfferItem = 0

    SELECT
        @QuantityOrWeightMultiplier = CASE WHEN ISNULL(I.ISOPENITEM, 0) = 0 THEN @Quantity ELSE @WeightInKgs END
    FROM POS_ITEMPRICE IP
    INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
    INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
    WHERE IP.ITEMPRICEID = @ItemPriceID

    IF ISNULL(@BillDetailID, 0) <= 0
    BEGIN
        DECLARE @SNo INT

        SELECT @SNo = MAX(SNO) FROM POS_BILLDETAIL WHERE BILLID = @BillID AND DELETEDDATE IS NULL
        SELECT @SNo = ISNULL(@SNo, 0) + 1

        INSERT INTO POS_BILLDETAIL(BILLID, ITEMPRICEID, QUANTITY, WEIGHTINKGS, CREATEDDATE, GSTID, SNO)
        SELECT @BillID, @ItemPriceID, @Quantity, @WeightInKgs, GETDATE(), GSTID, @SNo
        FROM POS_ITEMPRICE WHERE ITEMPRICEID = @ItemPriceID

        SET @BillDetailID = SCOPE_IDENTITY()
    END
    ELSE
    BEGIN
        UPDATE POS_BILLDETAIL
        SET QUANTITY = @Quantity,
        WEIGHTINKGS = @WeightInKgs,
        UPDATEDDATE = GETDATE()
        WHERE BILLDETAILID = @BillDetailID
    END

    DECLARE @OfferID INT,
        @DealID INT,
		@OfferAppliesToID INT,
		@DealAppliesToID INT,
		@SpecialDiscountPer DECIMAL(4, 2),
		@DealTypeID INT = 0

    SELECT
        @OfferID = OFFERID,
		@OfferAppliesToID = OFFERAPPLIESTOID,
		@DealID = DEALID,
		@DealAppliesToID = DEALAPPLIESTOID
    FROM UDF_GETOFFERS_V1(@ItemPriceID,@Quantity) WHERE @IsBillOfferItem = 0

    SELECT @DealTypeID = OFFERTYPEID FROM POS_OFFER WHERE OFFERID = @DealID AND ISNULL(@DealID,0) > 0

    SELECT @OfferID = NULL,@OfferAppliesToID = null
    FROM POS_ITEMPRICE IP
    WHERE IP.ITEMPRICEID = @ItemPriceID AND IP.MRP - DBO.UDF_GET_DISCOUNTVALUE(@OfferID, @ItemPriceID) > IP.SALEPRICE

    CREATE TABLE #BilledGroupItems(BILLDETAILID INT, TOTALQUANTITY INT, MRPQUANTITY INT, SALEPRICEQUANTITY INT, FREEQUANTITY INT)

    SELECT @SpecialDiscountPer = SPLDISCPER FROM POS_BILL WHERE BILLID = @BillID

    IF(ISNULL(@SpecialDiscountPer, 0.0) > 0.0)
    BEGIN

        --If a special discount is applied, ignore all offers and deals
        SELECT @OfferID = NULL, @DealID = NULL

        DECLARE @SalePrice DECIMAL(7, 2), @DiscountValue DECIMAL(7 ,2)

        SELECT @SalePrice = IP.SALEPRICE, @DiscountValue = (IP.SALEPRICE * @SpecialDiscountPer) / 100
        FROM POS_ITEMPRICE IP WHERE IP.ITEMPRICEID = @ItemPriceID

        -- update billed amount and discount based on overall special discount
        UPDATE BD
        SET
            BD.BILLEDAMOUNT  = (IP.SALEPRICE - @DiscountValue) * @QuantityOrWeightMultiplier
            , BD.DISCOUNT  = @DiscountValue * @QuantityOrWeightMultiplier
        FROM
        POS_BILLDETAIL BD
        INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
        INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
        INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
        WHERE BD.BILLDETAILID = @BillDetailID

        -- insert into # table so that GST is calculated and values are sent back to UI
        INSERT INTO #BilledGroupItems(BILLDETAILID) SELECT @BillDetailID

    END

    -- if there is no offer and no deal, update billed amount directly
    ELSE IF ISNULL(@DealID, 0) = 0 AND ISNULL(@OfferID, 0) = 0
    BEGIN
        UPDATE BD
        SET
            BD.BILLEDAMOUNT  = CASE WHEN @IsBillOfferItem = 1 THEN @BillOfferPrice ELSE IP.SALEPRICE END * @QuantityOrWeightMultiplier,
			BD.DISCOUNT  = ((IP.MRP - CASE WHEN @IsBillOfferItem = 1 THEN @BillOfferPrice ELSE IP.SALEPRICE END) * @QuantityOrWeightMultiplier)
        FROM
        POS_BILLDETAIL BD
        INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
        INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
        INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
        WHERE BD.BILLDETAILID = @BillDetailID
    END
    ELSE
    BEGIN
        DECLARE @MRP DECIMAL(10, 2), @OfferDiscount DECIMAL(10, 2)
        SELECT @MRP = MRP FROM POS_ITEMPRICE WHERE ITEMPRICEID = @ItemPriceID

        -- if only offer exists, apply offer directly
        IF ISNULL(@DealID, 0) = 0 AND ISNULL(@OfferID, 0) > 0
        BEGIN

            SELECT @OfferDiscount = dbo.UDF_GET_DISCOUNTVALUE(@OfferID, @ItemPriceID) * @QuantityOrWeightMultiplier

            UPDATE BD
            SET
                BD.BILLEDAMOUNT  = (@MRP * @QuantityOrWeightMultiplier) - @OfferDiscount
                , BD.DISCOUNT  = @OfferDiscount
                , BD.OFFERID = @OfferID
            FROM
            POS_BILLDETAIL BD
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
            WHERE BD.BILLDETAILID = @BillDetailID
        END
        -- If both offer and deal exists, apply one or both based on quantity
        ELSE IF ISNULL(@DealID, 0) > 0 AND @DealTypeID = 1010
		BEGIN
			INSERT INTO #BilledGroupItems
			EXEC dbo.POS_USP_RECALCULATE_OFFER1010
				@BillID,
				@DealID,
				@BillDetailID,
				@Quantity,
				@QuantityOrWeightMultiplier
		END

        ELSE IF ISNULL(@DealID, 0) > 0 AND @DealTypeID = 1006
        BEGIN
            INSERT INTO #BilledGroupItems
            EXEC dbo.POS_USP_RECALCULATE_OFFER1006
                @BillID,
                @DealID,
                @BillDetailID,
                @Quantity,
                @QuantityOrWeightMultiplier

		END

	END

	INSERT INTO #BilledGroupItems
	SELECT @BillDetailID, @Quantity, 0, 0, 0
	WHERE NOT EXISTS ( SELECT 1 FROM #BilledGroupItems WHERE BILLDETAILID = @BillDetailID)

    -- The POS scan transaction rolls back the entire pricing group on error.
    IF EXISTS
    (
        SELECT 1
        FROM dbo.POS_BILLDETAIL BD
        INNER JOIN #BilledGroupItems G ON G.BILLDETAILID = BD.BILLDETAILID
        WHERE BD.BILLID = @BillID AND BD.DELETEDDATE IS NULL
          AND BD.BILLEDAMOUNT IS NULL
    )
        THROW 51061, ''Unable to calculate the billed amount. Scan cancelled. Check the item price and offer before retrying.'', 1;

	-- recalculate GST in case of offer or deals
	UPDATE BD
	SET
		BD.GSTVALUE = ROUND(BD.BILLEDAMOUNT - ((BD.BILLEDAMOUNT / (100 + GST.CGST + GST.SGST + GST.CESS)) * 100), 2)
	FROM POS_BILLDETAIL BD
		INNER JOIN #BilledGroupItems BGI ON BGI.BILLDETAILID = BD.BILLDETAILID
		INNER JOIN POS_GSTDETAIL GST ON GST.GSTID = BD.GSTID

	UPDATE BD
	SET
		BD.CGST = ROUND((((BD.BILLEDAMOUNT - BD.GSTVALUE) * GST.CGST) / 100), 2)
		, BD.SGST = ROUND((((BD.BILLEDAMOUNT - BD.GSTVALUE) * GST.SGST) / 100), 2)
	--, BD.IGST = ROUND((BD.BILLEDAMOUNT * GST.IGST) / 100, 2)
		, BD.CESS = ROUND((((BD.BILLEDAMOUNT - BD.GSTVALUE) * GST.CESS) / 100), 2)
	FROM POS_BILLDETAIL BD
		INNER JOIN #BilledGroupItems BGI ON BGI.BILLDETAILID = BD.BILLDETAILID
		INNER JOIN POS_GSTDETAIL GST ON GST.GSTID = BD.GSTID

	SELECT
		BD.BILLDETAILID, B.BILLID, IP.ITEMPRICEID,
		BD.SNO, I.ITEMNAME, IC.ITEMCODE, ISNULL(IC.HSNCODE,'''') AS HSNCODE,IP.MRP
		,IP.SALEPRICE, GST.GSTCODE, BD.QUANTITY,
		BD.WEIGHTINKGS, BD.BILLEDAMOUNT,
		BD.CGST, BD.SGST, BD.IGST, BD.CESS,
		BD.GSTVALUE, BD.GSTID,GST.CGST AS CGSTDESC,
		GST.SGST AS SGSTDESC,GST.CESS AS CESSDESC,
		ISNULL(I.ISOPENITEM,0) AS ISOPENITEM, DISCOUNT, BD.OFFERID,
		CASE WHEN OFRTYP.OFFERTYPEID = 1010 THEN
			OFRTYP.OFFERTYPECODE
			+ ''(''
			+ CAST(ISNULL(OFR.NUMBEROFITEMS, 0) AS VARCHAR(10))
			+ '', ''
			+ CAST(ISNULL(OFR.NUMBEROFFREEITEMS, 0) AS VARCHAR(10))
			+ '')''
		ELSE OFRTYP.OFFERTYPECODE
	END AS OFFERTYPECODE
	FROM POS_BILLDETAIL BD
		INNER JOIN #BilledGroupItems BGI ON BGI.BILLDETAILID = BD.BILLDETAILID
		INNER JOIN POS_BILL B ON B.BILLID = BD.BILLID
		INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
		INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
		INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
		INNER JOIN POS_GSTDETAIL GST ON GST.GSTID = IP.GSTID
		LEFT JOIN POS_OFFER OFR ON OFR.OFFERID = BD.OFFERID
		LEFT JOIN POS_OFFERTYPE OFRTYP ON OFRTYP.OFFERTYPEID = OFR.OFFERTYPEID

END';

    EXEC sys.sp_executesql N'ALTER   PROCEDURE [dbo].[POS_USP_FINISH_BILL]
 @BillID INT
 , @UserID INT
 , @DaySequenceID INT
 , @CustomerNumber VARCHAR(10) = NULL
 , @CustomerName VARCHAR(100) = NULL
 , @CustomerGST VARCHAR(100) = NULL
 , @Rounding DECIMAL(3, 2)
 , @IsDoorDelivery BIT
 , @TenderedCash DECIMAL(11, 2) = 0.00
 , @TenderedChange DECIMAL(11, 2) = 0.00
 , @MopValues  POS_BILLMOPVALUES READONLY
AS
BEGIN

	IF NOT EXISTS
	(
		SELECT 1
		FROM @MopValues
		WHERE MOPVALUE <> 0
	)
	BEGIN
		SELECT ''Payment details missing, please retry or contact administrator if the problem persists''
		RETURN
	END

    -- SUM ignores NULL amounts, so a matching payment alone cannot validate the bill.
    IF EXISTS
    (
        SELECT 1 FROM dbo.POS_BILLDETAIL
        WHERE BILLID = @BillID AND DELETEDDATE IS NULL AND BILLEDAMOUNT IS NULL
    )
    BEGIN
        SELECT ''Cannot complete bill. Remove and rescan items with a missing billed amount.'';
        RETURN;
    END;

	DECLARE @TotalBillAmount DECIMAL(18,2),
        @TotalMOPAmount DECIMAL(18,2);

	SELECT @TotalBillAmount = ISNULL(SUM(BILLEDAMOUNT), 0)
	FROM POS_BILLDETAIL
	WHERE BILLID = @BillID
	  AND DELETEDDATE IS NULL;

	SELECT @TotalMOPAmount = ISNULL(SUM(MOPVALUE), 0)
	FROM @MopValues
	WHERE MOPVALUE <> 0;

	-- Allow 50 paise tolerance
	IF ABS(@TotalBillAmount - @TotalMOPAmount) > 0.50
	BEGIN
		SELECT CONCAT(
			''Payment mismatch. Bill Amount: '',
			@TotalBillAmount,
			'', Payment Amount: '',
			@TotalMOPAmount
		);
		RETURN;
	END;

	INSERT INTO POS_BILLMOPDETAIL(BILLID, MOPID, MOPVALUE,CREATEDDATE)
	SELECT @BillID, MOPID, MOPVALUE,GETDATE()
	FROM @MopValues
	WHERE MOPVALUE <> 0

	DECLARE @IsIGSTBill BIT = 0

	IF EXISTS ( SELECT 1 WHERE LEN(@CustomerGST) >= 15 AND @CustomerGST NOT LIKE ''37%'' )
	BEGIN

		UPDATE POS_BILLDETAIL
		SET IGST = SGST + CGST, SGST = 0, CGST = 0, UPDATEDDATE = GETDATE()
		WHERE BILLID = @BillID

		SELECT @IsIGSTBill = 1

	END

	UPDATE POS_BILL
	SET
		BILLSTATUS = 1
		, CUSTOMERNAME = @CustomerName
		, CUSTOMERNUMBER = @CustomerNumber
		, CUSTOMERGST = @CustomerGST
		, ISDOORDELIVERY = @IsDoorDelivery
		, TENDEREDCASH = @TenderedCash
		, TENDEREDCHANGE = @TenderedChange
		, UPDATEDBY = @UserID
		, UPDATEDDATE = GETDATE()
		, BILLCLOSEDBY = @UserID
		, BILLCLOSEDDATE = GETDATE()
		, ROUNDING = @Rounding
		, ISIGSTBILL = @IsIGSTBill
	WHERE BILLID = @BillID

	UPDATE POS_DAYSEQUENCE
	SET LASTBILLID = @BillID, UPDATEDATE = GETDATE()
	WHERE DAYSEQUENCEID = @DaySequenceID

	EXEC POS_USP_R_GETNEXTBILL @UserID, @DaySequenceID

END';

    EXEC sys.sp_executesql N'ALTER   PROCEDURE [dbo].[POS_USP_RECALCULATE_OFFER1006]
    @BillID INT,
    @DealID INT,
    @BillDetailID INT = NULL,
    @Quantity INT = NULL,
    @QuantityOrWeightMultiplier DECIMAL(7, 2) = NULL,
    @IsDeleteRecalculation BIT = 0
AS
BEGIN
    SET NOCOUNT ON;


    DECLARE @Offer1006ID INT,
        @Offer1006NoOfItemsToBuy INT,
        @Offer1006NoOfFreeItems INT,
        @Offer1006FreePrice DECIMAL(18, 2),
        @Offer1006TotalBuyQty INT,
        @Offer1006TotalFreeQty INT,
        @Offer1006BuyCycleCount INT,
        @Offer1006FreeCycleCount INT,
        @Offer1006CycleCount INT,
        @Offer1006BuyOfferQty INT,
        @Offer1006FreeOfferQty INT,
        @Offer1006HasFreeItems BIT


    SELECT
        OFR.OFFERID,
        OFR.NUMBEROFITEMS,
        ISNULL(OFR.NUMBEROFFREEITEMS, 1) AS NUMBEROFFREEITEMS,
        ISNULL(OFR.OFFERTHRESHOLDPRICE, 0.00) AS FREEITEMPRICE
    INTO #Offer1006Candidates
    FROM POS_OFFER OFR
        INNER JOIN POS_OFFERBRANCH OFRB ON OFRB.OFFERID = OFR.OFFERID
    WHERE OFR.OFFERID = @DealID
        AND OFRB.DELETEDDATE IS NULL


    SELECT
        OFRMAP.OFFERITEMMAPID,
        OFRMAP.OFFERID,
        OFRMAP.ITEMCODEID,
        CASE WHEN LOWER(ISNULL(JSON_VALUE(OFRMAP.OFFERITEMCONFIG, ''$.IsFreeItem''), ''0'')) IN (''1'', ''true'') THEN 1 ELSE 0 END AS IsFreeItem,
        TRY_CONVERT(INT, JSON_VALUE(OFRMAP.OFFERITEMCONFIG, ''$.ItemPriceID'')) AS ItemPriceID,
        UPPER(ISNULL(JSON_VALUE(OFRMAP.OFFERITEMCONFIG, ''$.PriceBasedOn''), ''MRP'')) AS PriceBasedOn,
        TRY_CONVERT(DECIMAL(18, 2), JSON_VALUE(OFRMAP.OFFERITEMCONFIG, ''$.OfferPrice'')) AS OfferPrice
    INTO #Offer1006Config
    FROM POS_OFFERITEMMAP OFRMAP
        INNER JOIN #Offer1006Candidates OFR ON OFR.OFFERID = OFRMAP.OFFERID
    WHERE OFRMAP.DELETEDDATE IS NULL


    DELETE FROM #Offer1006Config
    WHERE ITEMCODEID IS NULL OR ItemPriceID IS NULL


    SELECT TOP 1
        @Offer1006ID = C.OFFERID,
        @Offer1006NoOfItemsToBuy = C.NUMBEROFITEMS,
        @Offer1006NoOfFreeItems = C.NUMBEROFFREEITEMS,
        @Offer1006FreePrice = C.FREEITEMPRICE,
        @Offer1006TotalBuyQty = SUM(PBD.QUANTITY),
        @Offer1006HasFreeItems =
            CASE WHEN EXISTS (SELECT 1 FROM #Offer1006Config OC WHERE OC.OFFERID = C.OFFERID AND OC.IsFreeItem = 1)
            THEN 1 ELSE 0 END
    FROM #Offer1006Candidates C
        INNER JOIN #Offer1006Config OC ON OC.OFFERID = C.OFFERID AND OC.IsFreeItem = 0
        INNER JOIN POS_ITEMPRICE IP ON IP.ITEMCODEID = OC.ITEMCODEID
        INNER JOIN POS_BILLDETAIL PBD ON PBD.ITEMPRICEID = IP.ITEMPRICEID
    WHERE PBD.BILLID = @BillID
        AND PBD.DELETEDDATE IS NULL
    GROUP BY C.OFFERID, C.NUMBEROFITEMS, C.NUMBEROFFREEITEMS, C.FREEITEMPRICE
    ORDER BY C.NUMBEROFITEMS DESC, C.OFFERID DESC


    IF ISNULL(@Offer1006ID, 0) > 0 AND ISNULL(@Offer1006NoOfItemsToBuy, 0) > 0
    BEGIN
        SELECT @Offer1006BuyCycleCount = ISNULL(@Offer1006TotalBuyQty, 0) / @Offer1006NoOfItemsToBuy


        IF @Offer1006HasFreeItems = 1
        BEGIN
            SELECT @Offer1006TotalFreeQty = SUM(PBD.QUANTITY)
            FROM #Offer1006Config OC
                INNER JOIN POS_BILLDETAIL PBD ON PBD.ITEMPRICEID = OC.ItemPriceID
            WHERE OC.OFFERID = @Offer1006ID
                AND OC.IsFreeItem = 1
                AND PBD.BILLID = @BillID
                AND PBD.DELETEDDATE IS NULL


            SELECT @Offer1006FreeCycleCount = ISNULL(@Offer1006TotalFreeQty, 0) / ISNULL(NULLIF(@Offer1006NoOfFreeItems, 0), 1)


            SELECT @Offer1006CycleCount =
                CASE WHEN @Offer1006BuyCycleCount <= @Offer1006FreeCycleCount
                    THEN @Offer1006BuyCycleCount ELSE @Offer1006FreeCycleCount END
        END
        ELSE
        BEGIN
            SELECT @Offer1006CycleCount = @Offer1006BuyCycleCount
        END


        SELECT @Offer1006BuyOfferQty =
            CASE
                WHEN @Offer1006HasFreeItems = 0 AND @Offer1006CycleCount > 0 THEN @Offer1006TotalBuyQty
                ELSE @Offer1006CycleCount * @Offer1006NoOfItemsToBuy
            END


        SELECT @Offer1006FreeOfferQty =
            CASE WHEN @Offer1006HasFreeItems = 1 THEN @Offer1006CycleCount * @Offer1006NoOfFreeItems ELSE 0 END


        SELECT
            PBD.BILLDETAILID,
            PBD.ITEMPRICEID,
            OC.OFFERITEMMAPID,
            1 AS ISBUYITEM,
            PBD.QUANTITY AS TOTALQTY,
            0 AS OFFERQTY,
            0 AS FREEQTY,
            0 AS NORMALQTY,
            OC.PriceBasedOn,
            OC.OfferPrice,
            IP.MRP,
            IP.SALEPRICE
        INTO #Offer1006Lines
        FROM #Offer1006Config OC
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMCODEID = OC.ITEMCODEID
            INNER JOIN POS_BILLDETAIL PBD ON PBD.ITEMPRICEID = IP.ITEMPRICEID
        WHERE OC.OFFERID = @Offer1006ID
            AND OC.IsFreeItem = 0
            AND PBD.BILLID = @BillID
            AND PBD.DELETEDDATE IS NULL


        INSERT INTO #Offer1006Lines
        SELECT
            PBD.BILLDETAILID,
            PBD.ITEMPRICEID,
            OC.OFFERITEMMAPID,
            0 AS ISBUYITEM,
            PBD.QUANTITY AS TOTALQTY,
            0 AS OFFERQTY,
            0 AS FREEQTY,
            0 AS NORMALQTY,
            OC.PriceBasedOn,
            OC.OfferPrice,
            IP.MRP,
            IP.SALEPRICE
        FROM #Offer1006Config OC
            INNER JOIN POS_BILLDETAIL PBD ON PBD.ITEMPRICEID = OC.ItemPriceID
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = PBD.ITEMPRICEID
        WHERE OC.OFFERID = @Offer1006ID
            AND OC.IsFreeItem = 1
            AND PBD.BILLID = @BillID
            AND PBD.DELETEDDATE IS NULL
            AND NOT EXISTS
            (
                SELECT 1
                FROM #Offer1006Lines L
                WHERE L.BILLDETAILID = PBD.BILLDETAILID
            )


        DECLARE @Offer1006RemainingBuyQty INT = @Offer1006BuyOfferQty,
            @Offer1006RemainingFreeQty INT = @Offer1006FreeOfferQty,
            @Offer1006CurBillDetailID INT,
            @Offer1006CurQty INT,
            @Offer1006QtyToApply INT


        WHILE @Offer1006RemainingBuyQty > 0
        BEGIN
            SELECT TOP 1
                @Offer1006CurBillDetailID = BILLDETAILID,
                @Offer1006CurQty = TOTALQTY - OFFERQTY - FREEQTY - NORMALQTY
            FROM #Offer1006Lines
            WHERE ISBUYITEM = 1
                AND TOTALQTY - OFFERQTY - FREEQTY - NORMALQTY > 0
            ORDER BY MRP DESC, OFFERITEMMAPID ASC


            IF ISNULL(@Offer1006CurBillDetailID, 0) = 0
                BREAK


            SELECT @Offer1006QtyToApply =
                CASE WHEN @Offer1006CurQty >= @Offer1006RemainingBuyQty THEN @Offer1006RemainingBuyQty ELSE @Offer1006CurQty END


            UPDATE #Offer1006Lines
            SET OFFERQTY = OFFERQTY + @Offer1006QtyToApply
            WHERE BILLDETAILID = @Offer1006CurBillDetailID


            SELECT @Offer1006RemainingBuyQty = @Offer1006RemainingBuyQty - @Offer1006QtyToApply
            SELECT @Offer1006CurBillDetailID = NULL, @Offer1006CurQty = NULL, @Offer1006QtyToApply = NULL
        END


        WHILE @Offer1006RemainingFreeQty > 0
        BEGIN
            SELECT TOP 1
                @Offer1006CurBillDetailID = BILLDETAILID,
                @Offer1006CurQty = TOTALQTY - OFFERQTY - FREEQTY - NORMALQTY
            FROM #Offer1006Lines
            WHERE ISBUYITEM = 0
                AND TOTALQTY - OFFERQTY - FREEQTY - NORMALQTY > 0
            ORDER BY MRP ASC, OFFERITEMMAPID ASC


            IF ISNULL(@Offer1006CurBillDetailID, 0) = 0
                BREAK


            SELECT @Offer1006QtyToApply =
                CASE WHEN @Offer1006CurQty >= @Offer1006RemainingFreeQty THEN @Offer1006RemainingFreeQty ELSE @Offer1006CurQty END


            UPDATE #Offer1006Lines
            SET FREEQTY = FREEQTY + @Offer1006QtyToApply
            WHERE BILLDETAILID = @Offer1006CurBillDetailID


            SELECT @Offer1006RemainingFreeQty = @Offer1006RemainingFreeQty - @Offer1006QtyToApply
            SELECT @Offer1006CurBillDetailID = NULL, @Offer1006CurQty = NULL, @Offer1006QtyToApply = NULL
        END


        -- The deal lookup matches item codes, but free items require the configured price ID.
        -- Include a skipped scan only after allocation so it receives normal pricing.
        IF @IsDeleteRecalculation = 0 AND @BillDetailID IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM #Offer1006Lines WHERE BILLDETAILID = @BillDetailID)
        BEGIN
            INSERT INTO #Offer1006Lines
                (BILLDETAILID, ITEMPRICEID, OFFERITEMMAPID, ISBUYITEM, TOTALQTY,
                 OFFERQTY, FREEQTY, NORMALQTY, PriceBasedOn, OfferPrice, MRP, SALEPRICE)
            SELECT TOP (1) BD.BILLDETAILID, BD.ITEMPRICEID, OC.OFFERITEMMAPID, 0, BD.QUANTITY,
                   0, 0, 0, OC.PriceBasedOn, OC.OfferPrice, IP.MRP, IP.SALEPRICE
            FROM POS_BILLDETAIL BD
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
            INNER JOIN #Offer1006Config OC ON OC.ITEMCODEID = IP.ITEMCODEID
            WHERE BD.BILLDETAILID = @BillDetailID AND BD.BILLID = @BillID
                AND BD.DELETEDDATE IS NULL
                AND OC.OFFERID = @Offer1006ID AND OC.IsFreeItem = 1
                AND OC.ItemPriceID <> BD.ITEMPRICEID
            ORDER BY OC.OFFERITEMMAPID
        END

        UPDATE #Offer1006Lines
        SET NORMALQTY = TOTALQTY - OFFERQTY - FREEQTY


        UPDATE PBD
        SET
            PBD.BILLEDAMOUNT =
                ((L.OFFERQTY + L.FREEQTY)
                    * CASE L.PriceBasedOn WHEN ''SP'' THEN L.SALEPRICE WHEN ''OP'' THEN ISNULL(L.OfferPrice, L.MRP) ELSE L.MRP END)
                + (L.NORMALQTY * (L.MRP - ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(L.ITEMPRICEID, L.NORMALQTY), L.ITEMPRICEID), L.MRP - L.SALEPRICE))),


            PBD.DISCOUNT =
                ((L.OFFERQTY + L.FREEQTY)
                    * (L.MRP - CASE L.PriceBasedOn WHEN ''SP'' THEN L.SALEPRICE WHEN ''OP'' THEN ISNULL(L.OfferPrice, L.MRP) ELSE L.MRP END))
                + (L.NORMALQTY * ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(L.ITEMPRICEID, L.NORMALQTY), L.ITEMPRICEID), L.MRP - L.SALEPRICE)),


            PBD.OFFERID =
                CASE WHEN L.OFFERQTY > 0 OR L.FREEQTY > 0 THEN @Offer1006ID ELSE dbo.UDF_GETOFFER(L.ITEMPRICEID, L.NORMALQTY) END
        FROM POS_BILLDETAIL PBD
            INNER JOIN #Offer1006Lines L ON L.BILLDETAILID = PBD.BILLDETAILID


        SELECT L.BILLDETAILID, L.TOTALQTY, L.OFFERQTY, L.NORMALQTY, L.FREEQTY
        FROM #Offer1006Lines L
    END
    ELSE IF @IsDeleteRecalculation = 1
    BEGIN
        SELECT
            PBD.BILLDETAILID,
            PBD.ITEMPRICEID,
            PBD.QUANTITY,
            IP.MRP,
            IP.SALEPRICE
        INTO #Offer1006ResetLines
        FROM POS_BILLDETAIL PBD
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = PBD.ITEMPRICEID
        WHERE PBD.BILLID = @BillID
            AND PBD.OFFERID = @DealID
            AND PBD.DELETEDDATE IS NULL


        UPDATE PBD
        SET
            PBD.BILLEDAMOUNT = L.QUANTITY * (L.MRP - ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(L.ITEMPRICEID, L.QUANTITY), L.ITEMPRICEID), L.MRP - L.SALEPRICE)),
            PBD.DISCOUNT = L.QUANTITY * ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(L.ITEMPRICEID, L.QUANTITY), L.ITEMPRICEID), L.MRP - L.SALEPRICE),
            PBD.OFFERID = dbo.UDF_GETOFFER(L.ITEMPRICEID, L.QUANTITY)
        FROM POS_BILLDETAIL PBD
            INNER JOIN #Offer1006ResetLines L ON L.BILLDETAILID = PBD.BILLDETAILID


        SELECT L.BILLDETAILID, L.QUANTITY AS TOTALQTY, 0 AS OFFERQTY, L.QUANTITY AS NORMALQTY, 0 AS FREEQTY
        FROM #Offer1006ResetLines L
    END
    ELSE
    BEGIN
        UPDATE BD
        SET
            BD.BILLEDAMOUNT =
                ISNULL(@QuantityOrWeightMultiplier, @Quantity)
                * (IP.MRP - ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(IP.ITEMPRICEID, @Quantity), IP.ITEMPRICEID), IP.MRP - IP.SALEPRICE)),


            BD.DISCOUNT =
                ISNULL(@QuantityOrWeightMultiplier, @Quantity)
                * ISNULL(dbo.UDF_GET_DISCOUNTVALUE(dbo.UDF_GETOFFER(IP.ITEMPRICEID, @Quantity), IP.ITEMPRICEID), IP.MRP - IP.SALEPRICE),


            BD.OFFERID = dbo.UDF_GETOFFER(IP.ITEMPRICEID, @Quantity)
        FROM POS_BILLDETAIL BD
            INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
        WHERE BD.BILLDETAILID = @BillDetailID


        SELECT @BillDetailID AS BILLDETAILID, @Quantity AS TOTALQTY, 0 AS OFFERQTY, 0 AS NORMALQTY, 0 AS FREEQTY
    END
END';

    UPDATE dbo.TBLCONFIG SET CONFIGVALUE = N'1.8.4' WHERE CONFIGNAME = N'DBVersion';
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SELECT DB_NAME() AS DatabaseName, CONFIGVALUE AS DBVersion
FROM dbo.TBLCONFIG WHERE CONFIGNAME = N'DBVersion';
GO

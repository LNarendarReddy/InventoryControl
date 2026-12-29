:ON ERROR EXIT
USE [C:\Windows\NSRetailPOS\NSRETAILPOS.MDF]
GO
-- POS 1.8.5 to 1.8.6. SKU-based combo offers and item-code sync.
-- Also applies the scheduled draft-loading fix. Safe to rerun on 1.8.6.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @VersionRowCount int, @CurrentVersion nvarchar(255);
    SELECT @VersionRowCount = COUNT(*), @CurrentVersion = MAX(CONFIGVALUE)
    FROM dbo.TBLCONFIG WITH (UPDLOCK, HOLDLOCK)
    WHERE CONFIGNAME = N'DBVersion';

    IF @VersionRowCount <> 1 OR @CurrentVersion IS NULL OR @CurrentVersion NOT IN (N'1.8.5', N'1.8.6')
    BEGIN
        DECLARE @VersionError nvarchar(2048) = CONCAT(
            N'Expected POS DB 1.8.5 or 1.8.6. Found ',
            COALESCE(NULLIF(@CurrentVersion, N''), N'(missing or empty)'),
            N'; DBVersion rows: ', @VersionRowCount, N'; database: ', DB_NAME(), N'.');
        THROW 51080, @VersionError, 1;
    END;

    -- Restrict draft loading to the current calendar date.
    EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[POS_USP_R_DRAFTBILLS]
 @DaySequenceID INT
AS
BEGIN
 SELECT B.BILLID, B.BILLNUMBER, SUM(BD.BILLEDAMOUNT) AS BILLEDAMOUNT, SUM(BD.QUANTITY) AS QUANTITY
 FROM
  POS_BILL B
  INNER JOIN POS_BILLDETAIL BD ON BD.BILLID = B.BILLID
 WHERE B.BILLSTATUS = 2 AND B.DELETEDBY IS NULL AND BD.DELETEDDATE IS NULL AND B.DAYCLOSUREID IS NULL
   AND B.CREATEDDATE >= CONVERT(date, GETDATE())
   AND B.CREATEDDATE < DATEADD(day, 1, CONVERT(date, GETDATE()))
 GROUP BY B.BILLID, B.BILLNUMBER
END
';

    EXEC sys.sp_executesql N'ALTER PROCEDURE [dbo].[POS_USP_R_BILL]
 @BillID INT,
 @DaySequenceID INT
AS
BEGIN
    -- Drafts are reloadable only on their creation calendar date.
    -- Keep closed-bill lookup/printing and day-closure behavior unchanged.
    DECLARE @Today date = CONVERT(date, GETDATE());
    IF EXISTS
    (
        SELECT 1 FROM dbo.POS_BILL
        WHERE BILLID = @BillID AND BILLSTATUS = 2
          AND (CREATEDDATE IS NULL OR CREATEDDATE < @Today
               OR CREATEDDATE >= DATEADD(day, 1, @Today))
    )
        THROW 51070, ''Only draft bills created today can be loaded.'', 1;



	 DECLARE @LastBillID INT
	 SELECT @LastBillID = LASTBILLID FROM POS_DAYSEQUENCE WHERE DAYSEQUENCEID = @DaySequenceID

	 DECLARE @LastBilledAmount DECIMAL(11, 2)
	 DECLARE @LastBilledQuantity INT

	 SELECT @LastBilledAmount = SUM(BD.BILLEDAMOUNT), @LastBilledQuantity = SUM(BD.QUANTITY)
	 FROM POS_BILLDETAIL BD WHERE BD.BILLID = @LastBillID AND BD.DELETEDDATE IS NULL

	 SELECT
		  B.BILLID, B.BILLNUMBER, B.BILLSTATUS, B.ISIGSTBILL,
		  @LastBilledAmount AS LASTBILLEDAMOUNT, @LastBilledQuantity AS LASTBILLEDQUANTITY  ,
		  @LastBillID AS LASTBILLID, B.CREATEDDATE, B.ROUNDING,B.ISDOORDELIVERY,
		  B.CUSTOMERNAME, B.CUSTOMERNUMBER,B.CUSTOMERGST, B.TENDEREDCASH, B.TENDEREDCHANGE
	  FROM
		  POS_BILL B
		  LEFT JOIN POS_BILL LASTBILL ON LASTBILL.BILLID = @LastBillID
	 WHERE B.BILLID = @BillID

	 SELECT
		  BD.BILLDETAILID, B.BILLID, IP.ITEMPRICEID
		  , CASE WHEN BD.DELETEDDATE IS NULL THEN BD.SNO ELSE NULL END SNO
		  , I.ITEMNAME, IC.ITEMCODE, ISNULL(IC.HSNCODE,'''') AS HSNCODE,IP.MRP
		  ,IP.SALEPRICE, GST.GSTCODE, BD.QUANTITY,
		  BD.WEIGHTINKGS, BD.BILLEDAMOUNT,
		  BD.CGST, BD.SGST, BD.IGST, BD.CESS,
		  BD.GSTVALUE, BD.GSTID,GST.CGST AS CGSTDESC,
		  GST.SGST AS SGSTDESC, GST.IGST AS IGSTDESC ,GST.CESS AS CESSDESC,
		  ISNULL(I.ISOPENITEM,0) AS ISOPENITEM, DISCOUNT, BD.OFFERID,
		  CASE WHEN OFRTYP.OFFERTYPEID = 1010 THEN
				OFRTYP.OFFERTYPECODE
				+ ''(''
				+ CAST(ISNULL(OFR.NUMBEROFITEMS, 0) AS VARCHAR(10))
				+ '', ''
				+ CAST(ISNULL(OFR.NUMBEROFFREEITEMS, 0) AS VARCHAR(10))
				+ '')''
			ELSE OFRTYP.OFFERTYPECODE END AS OFFERTYPECODE
		  , BD.DELETEDDATE
	 FROM
		  POS_BILLDETAIL BD
		  INNER JOIN POS_BILL B ON B.BILLID = BD.BILLID
		  INNER JOIN POS_ITEMPRICE IP ON IP.ITEMPRICEID = BD.ITEMPRICEID
		  INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
		  INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
		  INNER JOIN POS_GSTDETAIL GST ON GST.GSTID = IP.GSTID
		  LEFT JOIN POS_OFFER OFR ON OFR.OFFERID = BD.OFFERID
		  LEFT JOIN POS_OFFERTYPE OFRTYP ON OFRTYP.OFFERTYPEID = OFR.OFFERTYPEID
	 WHERE B.BILLID = @BillID --AND BD.DELETEDDATE IS NULL
	 ORDER BY BD.SNO

	 SELECT PGWTD.BILLID, PGWTD.MOPID, PGWTD.AMOUNT, PGWTD.PAYMENTREQUEST, PGWTD.PAYMENTRESPONSE, PGWTD.ADDITIONALCONFIG, PGWTD.PAYMENTGATEWAYID, PGWTD.TRANSACTIONDATAID, PGWTD.ATTEMPTID
		, PGWTD.CREATEDDATE
	 FROM POS_PGW_TRANSACTIONDATA PGWTD
	 WHERE PGWTD.BILLID = @BillID
END';

-- Combo SKU and DS sync changes.
IF COL_LENGTH('dbo.POS_ITEMCODE','IsDSCode') IS NULL ALTER TABLE dbo.POS_ITEMCODE ADD IsDSCode bit NULL;
DECLARE @ReplaceItemCodeType bit = 0;
IF NOT EXISTS (SELECT 1 FROM sys.table_types T JOIN sys.columns C ON C.object_id=T.type_table_object_id WHERE T.user_type_id=TYPE_ID('dbo.POS_ITEMCODETYPE') AND C.name='IsDSCode')
BEGIN
    IF EXISTS (SELECT 1 FROM sys.parameter_type_usages WHERE user_type_id=TYPE_ID('dbo.POS_ITEMCODETYPE') AND object_id<>OBJECT_ID('dbo.POS_USP_CU_ITEMCODE'))
        THROW 51081, 'Item-code table type has an unexpected caller. Review before upgrade.', 1;
    IF EXISTS (SELECT 1 FROM sys.database_permissions WHERE class=6 AND major_id=TYPE_ID('dbo.POS_ITEMCODETYPE'))
        THROW 51081, 'Item-code table type has explicit grants. Review before upgrade.', 1;
    EXEC sys.sp_executesql N'CREATE TYPE [dbo].[POS_ITEMCODETYPE_ComboSwap] AS TABLE(
	[ITEMCODEID] [int] NOT NULL,
	[ITEMID] [int] NOT NULL,
	[ITEMCODE] [varchar](20) NULL,
	[CREATEDDATE] [datetime] NULL,
	[UPDATEDATE] [datetime] NULL,
	[DELETEDDATE] [datetime] NULL,
	[FREEITEMCODEID] [int] NULL,
	[HSNCODE] [varchar](10) NULL,
	[IsDSCode] [bit] NULL
)';
    EXEC sys.sp_executesql N'CREATE OR ALTER PROC [dbo].[POS_USP_CU_ITEMCODE]
(
	@ItemCodes POS_ITEMCODETYPE_ComboSwap READONLY
)
AS
BEGIN
	UPDATE IC
	SET
		IC.ITEMID = UPDATEDIC.ITEMID
		, IC.ITEMCODE = UPDATEDIC.ITEMCODE
		, IC.CREATEDDATE = UPDATEDIC.CREATEDDATE
		, IC.UPDATEDATE = UPDATEDIC.UPDATEDATE
		, IC.DELETEDDATE = UPDATEDIC.DELETEDDATE
		, IC.FREEITEMCODEID = UPDATEDIC.FREEITEMCODEID
		, IC.HSNCODE = UPDATEDIC.HSNCODE
		, IC.IsDSCode = ISNULL(UPDATEDIC.IsDSCode,0)
	FROM
		POS_ITEMCODE IC
		INNER JOIN @ItemCodes UPDATEDIC ON UPDATEDIC.ITEMCODEID = IC.ITEMCODEID

	INSERT INTO POS_ITEMCODE(ITEMCODEID, ITEMID, ITEMCODE, CREATEDDATE, UPDATEDATE, DELETEDDATE, FREEITEMCODEID, HSNCODE, IsDSCode)
	SELECT ITEMCODEID, ITEMID, ITEMCODE, CREATEDDATE, UPDATEDATE, DELETEDDATE, FREEITEMCODEID, HSNCODE, ISNULL(IsDSCode,0)
	FROM @ItemCodes UPDATEDIC
	WHERE NOT EXISTS
		(
			SELECT 1 FROM POS_ITEMCODE ICINNER WHERE ICINNER.ITEMCODEID = UPDATEDIC.ITEMCODEID
		)

END
';
    IF TYPE_ID('dbo.POS_ITEMCODETYPE') IS NOT NULL EXEC sys.sp_executesql N'DROP TYPE dbo.POS_ITEMCODETYPE';
    EXEC sys.sp_executesql N'CREATE TYPE [dbo].[POS_ITEMCODETYPE] AS TABLE(
	[ITEMCODEID] [int] NOT NULL,
	[ITEMID] [int] NOT NULL,
	[ITEMCODE] [varchar](20) NULL,
	[CREATEDDATE] [datetime] NULL,
	[UPDATEDATE] [datetime] NULL,
	[DELETEDDATE] [datetime] NULL,
	[FREEITEMCODEID] [int] NULL,
	[HSNCODE] [varchar](10) NULL,
	[IsDSCode] [bit] NULL
)';
    SET @ReplaceItemCodeType=1;
END;
EXEC sys.sp_executesql N'UPDATE dbo.POS_ITEMCODE SET IsDSCode=1 WHERE ITEMCODE LIKE ''V%'' AND ISNULL(IsDSCode,0)=0;';
EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[POS_USP_RECALCULATE_OFFER1011_LEGACY]
    @BillID int,
    @DealID int,
    @RefreshTax bit = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Minimum int;
    SELECT @Minimum = NUMBEROFITEMS FROM dbo.POS_OFFER
    WHERE OFFERID = @DealID AND OFFERTYPEID = 1011;

    -- Warehouse permits one exact price variant per product. Never count a duplicate
    -- mapping, a second bill line or extra units as another distinct product.
    SELECT M.ITEMCODEID,
           TRY_CONVERT(int, JSON_VALUE(J.Config, ''$.ItemPriceID'')) AS PriceID,
           TRY_CONVERT(int, JSON_VALUE(J.Config, ''$.RequiredQuantity'')) AS RequiredQty,
           JSON_VALUE(J.Config, ''$.PriceBasedOn'') AS Basis,
           TRY_CONVERT(decimal(10,2), JSON_VALUE(J.Config, ''$.OfferPrice'')) AS OfferPrice
    INTO #ComboConfig
    FROM dbo.POS_OFFERITEMMAP M
    CROSS APPLY (SELECT CASE WHEN ISJSON(M.OFFERITEMCONFIG) = 1 THEN M.OFFERITEMCONFIG END) J(Config)
    WHERE M.OFFERID = @DealID AND M.DELETEDDATE IS NULL;

    IF EXISTS (SELECT ITEMCODEID FROM #ComboConfig GROUP BY ITEMCODEID HAVING COUNT(*) > 1)
        THROW 51062, ''Duplicate products in the combo. Check the offer configuration.'', 1;

    -- Materialize candidates before invoking the per-product offer lookup.
    -- Keep previously discounted lines so expired or removed mappings can reset.
    SELECT L.BILLDETAILID, L.ITEMPRICEID, L.QUANTITY, L.OFFERID, L.ProductQty
    INTO #ComboCandidates
    FROM
    (
        SELECT BILLDETAILID, ITEMPRICEID, QUANTITY, OFFERID,
               SUM(QUANTITY) OVER (PARTITION BY ITEMPRICEID) AS ProductQty
        FROM dbo.POS_BILLDETAIL
        WHERE BILLID = @BillID AND DELETEDDATE IS NULL
    ) L
    WHERE L.OFFERID = @DealID
       OR EXISTS (SELECT 1 FROM #ComboConfig C WHERE C.PriceID = L.ITEMPRICEID);


    SELECT BD.BILLDETAILID, BD.ITEMPRICEID, BD.QUANTITY, P.MRP, P.SALEPRICE,
           CASE WHEN F.DEALID = @DealID THEN C.RequiredQty END AS RequiredQty, C.ITEMCODEID,
           CASE C.Basis WHEN ''MRP'' THEN P.MRP WHEN ''SP'' THEN P.SALEPRICE
                        WHEN ''OP'' THEN C.OfferPrice END AS ComboPrice,
           F.OFFERID AS RegularOfferID,
           CONVERT(decimal(10,2), NULL) AS RegularPrice,
           CONVERT(int, 0) AS ComboQty
    INTO #ComboLines
    FROM #ComboCandidates BD
    JOIN dbo.POS_ITEMPRICE P ON P.ITEMPRICEID = BD.ITEMPRICEID
    LEFT JOIN #ComboConfig C ON C.ITEMCODEID = P.ITEMCODEID AND C.PriceID = BD.ITEMPRICEID
    CROSS APPLY dbo.UDF_GETOFFERS_V1(BD.ITEMPRICEID, BD.ProductQty) F
    WHERE (C.PriceID IS NOT NULL AND F.DEALID = @DealID) OR BD.OFFERID = @DealID;

    -- Use the ordinary item/category price at the billed quantity for both
    -- savings comparisons and leftover units. Preserve the normal sale-price cap.
    UPDATE #ComboLines
    SET RegularPrice = MRP - dbo.UDF_GET_DISCOUNTVALUE(RegularOfferID, ITEMPRICEID);

    UPDATE #ComboLines
    SET RegularPrice = SALEPRICE, RegularOfferID = NULL
    WHERE RegularPrice IS NULL OR RegularPrice > SALEPRICE;

    IF EXISTS (SELECT 1 FROM #ComboLines WHERE RegularPrice IS NULL OR MRP IS NULL
               OR RegularPrice < 0 OR QUANTITY < 0)
        THROW 51063, ''Invalid regular price or quantity for a combo product.'', 1;

    -- Only currently eligible products contribute to the set count.
    IF ISNULL(@Minimum, 0) >= 2 AND NOT EXISTS
        (SELECT 1 FROM #ComboLines WHERE RequiredQty IS NOT NULL
         AND (RequiredQty < 1 OR ComboPrice IS NULL OR ComboPrice NOT BETWEEN 0 AND MRP))
    BEGIN
        SELECT ITEMCODEID, SUM(CONVERT(bigint, QUANTITY)) / RequiredQty AS Capacity,
               (RegularPrice - ComboPrice) * RequiredQty AS Savings
        INTO #ComboProducts
        FROM #ComboLines
        WHERE RequiredQty IS NOT NULL
        GROUP BY ITEMCODEID, RequiredQty, RegularPrice, ComboPrice;

        -- For S complete sets, each product can fill at most S slots. This
        -- feasibility check avoids consuming a scarce product in an early set.
        DECLARE @Sets bigint = 0, @Upper bigint, @Trial bigint;
        SELECT @Upper = SUM(Capacity) / @Minimum FROM #ComboProducts;
        WHILE @Sets < @Upper
        BEGIN
            SET @Trial = (@Upper + @Sets + 1) / 2;
            IF (SELECT SUM(CASE WHEN Capacity < @Trial THEN Capacity ELSE @Trial END)
                FROM #ComboProducts) >= @Trial * @Minimum
                SET @Sets = @Trial;
            ELSE
                SET @Upper = @Trial - 1;
        END;

        -- Fill exactly S * N slots with the highest savings per required pack.
        -- Cap each product at S so the allocation can always be split into S sets.
        ;WITH Caps AS
        (
            SELECT ITEMCODEID, Savings, CASE WHEN Capacity < @Sets THEN Capacity ELSE @Sets END AS Slots
            FROM #ComboProducts
        ),
        Ranked AS
        (
            SELECT ITEMCODEID, Slots, @Sets * @Minimum + Slots -
                SUM(Slots) OVER (ORDER BY Savings DESC, ITEMCODEID ROWS UNBOUNDED PRECEDING) AS Remaining
            FROM Caps
        ),
        Allocated AS
        (
            SELECT L.BILLDETAILID,
                (CASE WHEN R.Remaining < R.Slots THEN R.Remaining ELSE R.Slots END) * L.RequiredQty
                + L.QUANTITY - SUM(CONVERT(bigint,L.QUANTITY)) OVER
                    (PARTITION BY L.ITEMCODEID ORDER BY L.BILLDETAILID ROWS UNBOUNDED PRECEDING) AS Units
            FROM #ComboLines L JOIN Ranked R ON R.ITEMCODEID = L.ITEMCODEID
            WHERE R.Remaining > 0 AND L.RequiredQty IS NOT NULL
        )
        UPDATE L SET ComboQty = CASE WHEN A.Units >= L.QUANTITY THEN L.QUANTITY ELSE A.Units END
        FROM #ComboLines L JOIN Allocated A ON A.BILLDETAILID = L.BILLDETAILID
        WHERE A.Units > 0;
    END;

    UPDATE BD
    SET BILLEDAMOUNT = V.Amount,
        DISCOUNT = L.MRP * L.QUANTITY - V.Amount,
        OFFERID = CASE WHEN L.ComboQty > 0 THEN @DealID ELSE L.RegularOfferID END
    FROM dbo.POS_BILLDETAIL BD
    JOIN #ComboLines L ON L.BILLDETAILID = BD.BILLDETAILID
    CROSS APPLY (SELECT L.RegularPrice * (L.QUANTITY - L.ComboQty)
                 + ISNULL(L.ComboPrice, 0) * L.ComboQty) V(Amount);

    -- Scan procedures calculate inclusive tax themselves. Deletion and removal
    -- of a bill discount must produce the same amounts as a fresh scan.
    IF @RefreshTax = 1
        UPDATE BD
        SET GSTVALUE = T.Tax,
            CGST = ROUND((BD.BILLEDAMOUNT - T.Tax) * G.CGST / 100, 2),
            SGST = ROUND((BD.BILLEDAMOUNT - T.Tax) * G.SGST / 100, 2),
            CESS = ROUND((BD.BILLEDAMOUNT - T.Tax) * G.CESS / 100, 2)
        FROM dbo.POS_BILLDETAIL BD
        JOIN #ComboLines L ON L.BILLDETAILID = BD.BILLDETAILID
        JOIN dbo.POS_GSTDETAIL G ON G.GSTID = BD.GSTID
        CROSS APPLY (SELECT ROUND(BD.BILLEDAMOUNT -
            BD.BILLEDAMOUNT / (100 + G.CGST + G.SGST + G.CESS) * 100, 2)) T(Tax);

    SELECT BILLDETAILID, QUANTITY, ComboQty, QUANTITY - ComboQty, 0
    FROM #ComboLines;
END
';
EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[POS_USP_RECALCULATE_OFFER1011]
    @BillID int,
    @DealID int,
    @RefreshTax bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.POS_OFFERITEMMAP M
        WHERE M.OFFERID=@DealID AND M.DELETEDDATE IS NULL
          AND JSON_VALUE(CASE WHEN ISJSON(M.OFFERITEMCONFIG)=1 THEN M.OFFERITEMCONFIG END,''$.Scope'')=''SKU''
    )
    BEGIN
        EXEC dbo.POS_USP_RECALCULATE_OFFER1011_LEGACY @BillID,@DealID,@RefreshTax;
        RETURN;
    END;

    DECLARE @Minimum int;
    SELECT @Minimum = NUMBEROFITEMS FROM dbo.POS_OFFER
    WHERE OFFERID = @DealID AND OFFERTYPEID = 1011;

    -- Legacy combo rows resolve through their anchor EAN. New rows carry ItemID.
    SELECT COALESCE(TRY_CONVERT(int, JSON_VALUE(J.Config, ''$.ItemID'')), IC.ITEMID) AS ITEMID,
           TRY_CONVERT(int, JSON_VALUE(J.Config, ''$.RequiredQuantity'')) AS RequiredQty,
           JSON_VALUE(J.Config, ''$.PriceBasedOn'') AS Basis,
           TRY_CONVERT(decimal(10,2), JSON_VALUE(J.Config, ''$.OfferPrice'')) AS OfferPrice
    INTO #ComboConfig
    FROM dbo.POS_OFFERITEMMAP M
    LEFT JOIN dbo.POS_ITEMCODE IC ON IC.ITEMCODEID = M.ITEMCODEID
    CROSS APPLY (SELECT CASE WHEN ISJSON(M.OFFERITEMCONFIG) = 1 THEN M.OFFERITEMCONFIG END) J(Config)
    WHERE M.OFFERID = @DealID AND M.DELETEDDATE IS NULL;

    IF EXISTS (SELECT ITEMID FROM #ComboConfig GROUP BY ITEMID HAVING COUNT(*) > 1)
        THROW 51062, ''Duplicate SKUs in the combo. Check the offer configuration.'', 1;
    IF EXISTS (SELECT 1 FROM #ComboConfig WHERE ITEMID IS NULL OR ISNULL(RequiredQty,0) < 1
               OR ISNULL(Basis,'''') NOT IN (''MRP'',''SP'',''OP'') OR (Basis=''OP'' AND (OfferPrice IS NULL OR OfferPrice < 0)))
        THROW 51063, ''Invalid SKU, required quantity or price in the combo configuration.'', 1;

    -- Keep excluded and formerly discounted lines so they can return to ordinary pricing.
    SELECT L.BILLDETAILID, L.ITEMPRICEID, L.QUANTITY, L.OFFERID, L.ProductQty
    INTO #ComboCandidates
    FROM
    (
        SELECT BD.BILLDETAILID, BD.ITEMPRICEID, BD.QUANTITY, BD.OFFERID, IC.ITEMID,
               SUM(BD.QUANTITY) OVER (PARTITION BY BD.ITEMPRICEID) AS ProductQty
        FROM dbo.POS_BILLDETAIL BD
        JOIN dbo.POS_ITEMPRICE IP ON IP.ITEMPRICEID=BD.ITEMPRICEID
        JOIN dbo.POS_ITEMCODE IC ON IC.ITEMCODEID=IP.ITEMCODEID
        WHERE BD.BILLID = @BillID AND BD.DELETEDDATE IS NULL
    ) L
    WHERE L.OFFERID = @DealID OR EXISTS (SELECT 1 FROM #ComboConfig C WHERE C.ITEMID=L.ITEMID);

    SELECT BD.BILLDETAILID, BD.ITEMPRICEID, BD.QUANTITY, P.MRP, P.SALEPRICE, IC.ITEMID,
           CASE WHEN F.DEALID=@DealID AND ISNULL(IC.IsDSCode,0)=0
                      AND I.DELETEDDATE IS NULL AND IC.DELETEDDATE IS NULL AND P.DELETEDDATE IS NULL
                      AND (C.Basis <> ''OP'' OR P.MRP > C.OfferPrice)
                THEN C.RequiredQty END AS RequiredQty,
           CASE C.Basis WHEN ''MRP'' THEN P.MRP WHEN ''SP'' THEN P.SALEPRICE WHEN ''OP'' THEN C.OfferPrice END AS ComboPrice,
           F.OFFERID AS RegularOfferID, CONVERT(decimal(10,2),NULL) AS RegularPrice,
           CONVERT(int,0) AS ComboQty
    INTO #ComboLines
    FROM #ComboCandidates BD
    JOIN dbo.POS_ITEMPRICE P ON P.ITEMPRICEID=BD.ITEMPRICEID
    JOIN dbo.POS_ITEMCODE IC ON IC.ITEMCODEID=P.ITEMCODEID
    JOIN dbo.POS_ITEM I ON I.ITEMID=IC.ITEMID
    LEFT JOIN #ComboConfig C ON C.ITEMID=IC.ITEMID
    CROSS APPLY dbo.UDF_GETOFFERS_V1(BD.ITEMPRICEID,BD.ProductQty) F
    WHERE F.DEALID=@DealID OR BD.OFFERID=@DealID;

    UPDATE #ComboLines SET RegularPrice=MRP-dbo.UDF_GET_DISCOUNTVALUE(RegularOfferID,ITEMPRICEID);
    UPDATE #ComboLines SET RegularPrice=SALEPRICE, RegularOfferID=NULL
    WHERE RegularPrice IS NULL OR RegularPrice>SALEPRICE;
    IF EXISTS (SELECT 1 FROM #ComboLines WHERE RegularPrice IS NULL OR MRP IS NULL OR RegularPrice<0 OR QUANTITY<0
               OR (RequiredQty IS NOT NULL AND (ComboPrice IS NULL OR ComboPrice<0 OR ComboPrice>MRP)))
        THROW 51063, ''Invalid price or quantity for a combo SKU.'', 1;

    IF ISNULL(@Minimum,0)>=2
    BEGIN
        -- EANs and MRPs share one capacity; a SKU fills at most one slot per set.
        SELECT ITEMID, RequiredQty, SUM(CONVERT(bigint,QUANTITY))/RequiredQty AS Capacity,
               CONVERT(bigint,0) AS UsedSlots
        INTO #ComboProducts FROM #ComboLines WHERE RequiredQty IS NOT NULL
        GROUP BY ITEMID, RequiredQty;

        DECLARE @Sets bigint=0, @Upper bigint, @Trial bigint;
        SELECT @Upper=SUM(Capacity)/@Minimum FROM #ComboProducts;
        WHILE @Sets<@Upper
        BEGIN
            SET @Trial=(@Upper+@Sets+1)/2;
            IF (SELECT SUM(CASE WHEN Capacity<@Trial THEN Capacity ELSE @Trial END) FROM #ComboProducts)>=@Trial*@Minimum
                SET @Sets=@Trial;
            ELSE SET @Upper=@Trial-1;
        END;

        DECLARE @RemainingSlots bigint=@Sets*@Minimum, @ItemID int, @PackQty int,
                @SlotsToUse bigint,@TopQty bigint,@TopSaving decimal(10,2),@Units bigint;
        WHILE @RemainingSlots>0
        BEGIN
            SET @ItemID=NULL;
            -- Evaluate the next required pack for each SKU using its best remaining units.
            -- Marginal pack savings decrease, so taking the best next pack preserves savings
            -- while the per-SKU set cap preserves distinctness and maximum complete sets.
            ;WITH Available AS
            (
                SELECT L.ITEMID,L.BILLDETAILID,L.QUANTITY-L.ComboQty AS Qty,P.RequiredQty,
                       L.RegularPrice-L.ComboPrice AS Saving,
                       SUM(CONVERT(bigint,L.QUANTITY-L.ComboQty)) OVER
                         (PARTITION BY L.ITEMID ORDER BY L.RegularPrice-L.ComboPrice DESC,L.BILLDETAILID ROWS UNBOUNDED PRECEDING)
                         -(L.QUANTITY-L.ComboQty) AS PriorQty
                FROM #ComboLines L JOIN #ComboProducts P ON P.ITEMID=L.ITEMID
                WHERE L.RequiredQty IS NOT NULL AND L.QUANTITY>L.ComboQty AND P.UsedSlots<@Sets AND P.UsedSlots<P.Capacity
            )
            SELECT TOP (1) @ItemID=ITEMID,@PackQty=RequiredQty
            FROM Available WHERE PriorQty<RequiredQty
            GROUP BY ITEMID,RequiredQty
            ORDER BY SUM(Saving*CASE WHEN Qty<RequiredQty-PriorQty THEN Qty ELSE RequiredQty-PriorQty END) DESC,ITEMID;

            IF @ItemID IS NULL THROW 51063, ''Unable to allocate a complete combo set.'', 1;
            -- Batch packs with identical marginal savings. Large quantities must not
            -- execute one iteration per unit/set; a mixed-price boundary uses one pack.
            SELECT @TopSaving=MAX(RegularPrice-ComboPrice) FROM #ComboLines
            WHERE ITEMID=@ItemID AND RequiredQty IS NOT NULL AND QUANTITY>ComboQty;
            SELECT @TopQty=SUM(CONVERT(bigint,QUANTITY-ComboQty)) FROM #ComboLines
            WHERE ITEMID=@ItemID AND RequiredQty IS NOT NULL AND QUANTITY>ComboQty
              AND RegularPrice-ComboPrice=@TopSaving;
            SET @SlotsToUse=CASE WHEN @TopQty/@PackQty>0 THEN @TopQty/@PackQty ELSE 1 END;
            SELECT @SlotsToUse=CASE WHEN @SlotsToUse>@Sets-UsedSlots THEN @Sets-UsedSlots ELSE @SlotsToUse END FROM #ComboProducts WHERE ITEMID=@ItemID;
            IF @SlotsToUse>@RemainingSlots SET @SlotsToUse=@RemainingSlots;
            SET @Units=@SlotsToUse*@PackQty;
            ;WITH Available AS
            (
                SELECT BILLDETAILID,QUANTITY-ComboQty AS Qty,
                       SUM(CONVERT(bigint,QUANTITY-ComboQty)) OVER
                         (ORDER BY RegularPrice-ComboPrice DESC,BILLDETAILID ROWS UNBOUNDED PRECEDING)
                         -(QUANTITY-ComboQty) AS PriorQty
                FROM #ComboLines WHERE ITEMID=@ItemID AND RequiredQty IS NOT NULL AND QUANTITY>ComboQty
            )
            UPDATE L SET ComboQty=L.ComboQty+CASE WHEN A.Qty<@Units-A.PriorQty THEN A.Qty ELSE @Units-A.PriorQty END
            FROM #ComboLines L JOIN Available A ON A.BILLDETAILID=L.BILLDETAILID WHERE A.PriorQty<@Units;
            UPDATE #ComboProducts SET UsedSlots=UsedSlots+@SlotsToUse WHERE ITEMID=@ItemID;
            SET @RemainingSlots=@RemainingSlots-@SlotsToUse;
        END;
    END;

    UPDATE BD SET BILLEDAMOUNT=V.Amount, DISCOUNT=L.MRP*L.QUANTITY-V.Amount,
                  OFFERID=CASE WHEN L.ComboQty>0 THEN @DealID ELSE L.RegularOfferID END
    FROM dbo.POS_BILLDETAIL BD JOIN #ComboLines L ON L.BILLDETAILID=BD.BILLDETAILID
    CROSS APPLY (SELECT L.RegularPrice*(L.QUANTITY-L.ComboQty)+ISNULL(L.ComboPrice,0)*L.ComboQty) V(Amount);

    IF @RefreshTax=1
        UPDATE BD SET GSTVALUE=T.Tax,CGST=ROUND((BD.BILLEDAMOUNT-T.Tax)*G.CGST/100,2),
                      SGST=ROUND((BD.BILLEDAMOUNT-T.Tax)*G.SGST/100,2),CESS=ROUND((BD.BILLEDAMOUNT-T.Tax)*G.CESS/100,2)
        FROM dbo.POS_BILLDETAIL BD JOIN #ComboLines L ON L.BILLDETAILID=BD.BILLDETAILID
        JOIN dbo.POS_GSTDETAIL G ON G.GSTID=BD.GSTID
        CROSS APPLY (SELECT ROUND(BD.BILLEDAMOUNT-BD.BILLEDAMOUNT/(100+G.CGST+G.SGST+G.CESS)*100,2)) T(Tax);

    SELECT BILLDETAILID,QUANTITY,ComboQty,QUANTITY-ComboQty,0 FROM #ComboLines;
END
';
EXEC sys.sp_executesql N'CREATE OR ALTER FUNCTION [dbo].[UDF_GETOFFERS_V1] (@ItemPriceID INT, @Quantity INT)
RETURNS @Offer TABLE (ITEMPRICEID INT, OFFERID INT, OFFERAPPLIESTOID INT, DEALID INT, DEALAPPLIESTOID INT)
AS
BEGIN

	DECLARE @ItemCodeID INT, @CategoryID INT, @MaxDate DATE, @OfferID INT, @DealID INT,@MRP DECIMAL(18,2), @ItemID int, @IsDSCode bit
	SELECT @MaxDate = ''2100-01-01''

	SELECT @ItemCodeID = IC.ITEMCODEID, @CategoryID = I.CATEGORYID,@MRP = IP.MRP, @ItemID=I.ITEMID, @IsDSCode=ISNULL(IC.IsDSCode,0)
	FROM
		POS_ITEMPRICE IP
		INNER JOIN POS_ITEMCODE IC ON IC.ITEMCODEID = IP.ITEMCODEID
		INNER JOIN POS_ITEM I ON I.ITEMID = IC.ITEMID
	WHERE IP.ITEMPRICEID = @ItemPriceID

	DECLARE @Offers TABLE (OFFERID INT, APPLIESTOID INT, OFFERTYPEID INT)

	INSERT INTO @Offers
	SELECT * FROM
		(
			SELECT OFR.OFFERID, OFR.APPLIESTOID, OFR.OFFERTYPEID
			FROM
				POS_OFFER OFR
				INNER JOIN POS_OFFERBRANCH OFRB ON OFRB.OFFERID = OFR.OFFERID
			WHERE
				GETDATE() BETWEEN OFR.STARTDATE AND ISNULL(OFR.ENDDATE, @MaxDate)
				AND OFR.ISACTIVE = 1
				AND OFR.DELETEDDATE IS NULL
				AND OFRB.DELETEDDATE IS NULL
				AND OFR.APPLIESTOID = 1
				AND EXISTS
                (
                    SELECT 1 FROM dbo.POS_OFFERITEMMAP OFRIM
                    CROSS APPLY(SELECT CASE WHEN ISJSON(OFRIM.OFFERITEMCONFIG)=1 THEN OFRIM.OFFERITEMCONFIG END) J(Config)
                    WHERE OFRIM.OFFERID=OFR.OFFERID AND OFRIM.DELETEDDATE IS NULL
                      AND ((OFR.OFFERTYPEID<>1011 AND OFRIM.ITEMCODEID=@ItemCodeID)
                        OR (OFR.OFFERTYPEID=1011 AND ISNULL(JSON_VALUE(J.Config,''$.Scope''),'''')<>''SKU''
                            AND OFRIM.ITEMCODEID=@ItemCodeID
                            AND TRY_CONVERT(int,JSON_VALUE(J.Config,''$.ItemPriceID''))=@ItemPriceID)
                        OR (OFR.OFFERTYPEID=1011 AND JSON_VALUE(J.Config,''$.Scope'')=''SKU'' AND @IsDSCode=0
                            AND TRY_CONVERT(int,JSON_VALUE(J.Config,''$.ItemID''))=@ItemID
                            AND (JSON_VALUE(J.Config,''$.PriceBasedOn'') IN (''MRP'',''SP'')
                              OR (JSON_VALUE(J.Config,''$.PriceBasedOn'')=''OP''
                                  AND @MRP>TRY_CONVERT(decimal(10,2),JSON_VALUE(J.Config,''$.OfferPrice''))))))
                )
			UNION ALL
			SELECT OFR.OFFERID, OFR.APPLIESTOID, OFR.OFFERTYPEID
			FROM
				POS_OFFER OFR
				INNER JOIN POS_OFFERBRANCH OFRB ON OFRB.OFFERID = OFR.OFFERID
			WHERE
				GETDATE() BETWEEN OFR.STARTDATE AND ISNULL(OFR.ENDDATE, @MaxDate)
				AND OFR.ISACTIVE = 1
				AND OFR.DELETEDDATE IS NULL
				AND OFRB.DELETEDDATE IS NULL
				AND OFR.APPLIESTOID = 3
				AND OFR.CATEGORYID = @CategoryID
				AND (OFR.OFFERTHRESHOLDPRICE IS NULL OR OFR.NUMBEROFITEMS IS NULL OR OFR.OFFERTHRESHOLDPRICE < @MRP OR OFR.NUMBEROFITEMS <= @Quantity)
		) OFRMAIN
	ORDER BY APPLIESTOID ASC, OFFERID DESC


	SELECT TOP 1 @OfferID = OFFERID
	FROM @Offers
	WHERE OFFERTYPEID IN (1, 2, 3)
	ORDER BY APPLIESTOID ASC, OFFERID DESC

	SELECT TOP 1 @DealID = OFFERID
	FROM @Offers
	WHERE OFFERTYPEID IN (4, 5, 1006, 1007, 1008, 1009, 1010, 1011)
	ORDER BY APPLIESTOID ASC, OFFERID DESC

	INSERT INTO @Offer(ITEMPRICEID, OFFERID, DEALID)
	SELECT @ItemPriceID, @OfferID, @DealID

	DECLARE @DealAppliedToCount INT

	SELECT @DealAppliedToCount = COUNT(1)
	FROM POS_OFFERITEMMAP WHERE OFFERID = @DealID

	UPDATE OFRTMP
	SET
		OFRTMP.OFFERAPPLIESTOID = OFRID.APPLIESTOID
		, OFRTMP.DEALAPPLIESTOID = @DealAppliedToCount --DLID.APPLIESTOID
	FROM
		@Offer OFRTMP
		LEFT JOIN POS_OFFER OFRID ON OFRID.OFFERID = OFRTMP.OFFERID

	RETURN
END
';
EXEC sys.sp_executesql N'CREATE OR ALTER PROC [dbo].[POS_USP_CU_ITEMCODE]
(
	@ItemCodes POS_ITEMCODETYPE READONLY
)
AS
BEGIN
	UPDATE IC
	SET
		IC.ITEMID = UPDATEDIC.ITEMID
		, IC.ITEMCODE = UPDATEDIC.ITEMCODE
		, IC.CREATEDDATE = UPDATEDIC.CREATEDDATE
		, IC.UPDATEDATE = UPDATEDIC.UPDATEDATE
		, IC.DELETEDDATE = UPDATEDIC.DELETEDDATE
		, IC.FREEITEMCODEID = UPDATEDIC.FREEITEMCODEID
		, IC.HSNCODE = UPDATEDIC.HSNCODE
		, IC.IsDSCode = ISNULL(UPDATEDIC.IsDSCode,0)
	FROM
		POS_ITEMCODE IC
		INNER JOIN @ItemCodes UPDATEDIC ON UPDATEDIC.ITEMCODEID = IC.ITEMCODEID

	INSERT INTO POS_ITEMCODE(ITEMCODEID, ITEMID, ITEMCODE, CREATEDDATE, UPDATEDATE, DELETEDDATE, FREEITEMCODEID, HSNCODE, IsDSCode)
	SELECT ITEMCODEID, ITEMID, ITEMCODE, CREATEDDATE, UPDATEDATE, DELETEDDATE, FREEITEMCODEID, HSNCODE, ISNULL(IsDSCode,0)
	FROM @ItemCodes UPDATEDIC
	WHERE NOT EXISTS
		(
			SELECT 1 FROM POS_ITEMCODE ICINNER WHERE ICINNER.ITEMCODEID = UPDATEDIC.ITEMCODEID
		)

END
';
IF @ReplaceItemCodeType=1 EXEC sys.sp_executesql N'DROP TYPE dbo.POS_ITEMCODETYPE_ComboSwap';
EXEC sys.sp_executesql N'CREATE OR ALTER PROCEDURE [dbo].[POS_USP_CU_BILLDETAIL_V2]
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

    DECLARE @PreviousComboID int;
    SELECT @PreviousComboID=BD.OFFERID FROM dbo.POS_BILLDETAIL BD
    JOIN dbo.POS_OFFER O ON O.OFFERID=BD.OFFERID AND O.OFFERTYPEID=1011
    WHERE BD.BILLDETAILID=@BillDetailID;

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
        ELSE IF @DealTypeID = 1011
        BEGIN
            INSERT INTO #BilledGroupItems
            EXEC dbo.POS_USP_RECALCULATE_OFFER1011 @BillID, @DealID;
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

    -- If a price/DS/config change makes this scan ineligible, undo its previous
    -- combo across the bill as well. Keep the returned line list unique.
    IF @PreviousComboID IS NOT NULL AND @PreviousComboID<>ISNULL(@DealID,0)
       AND ISNULL(@SpecialDiscountPer,0)=0 AND @IsBillOfferItem=0
    BEGIN
        DECLARE @PreviousComboLines TABLE(ID int,Qty int,ComboQty int,NormalQty int,FreeQty int);
        INSERT @PreviousComboLines EXEC dbo.POS_USP_RECALCULATE_OFFER1011 @BillID,@PreviousComboID;
        INSERT #BilledGroupItems(BILLDETAILID,TOTALQUANTITY,MRPQUANTITY,SALEPRICEQUANTITY,FREEQUANTITY)
        SELECT L.ID,L.Qty,L.ComboQty,L.NormalQty,L.FreeQty FROM @PreviousComboLines L
        WHERE NOT EXISTS(SELECT 1 FROM #BilledGroupItems G WHERE G.BILLDETAILID=L.ID);
    END;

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

    UPDATE dbo.TBLCONFIG
    SET CONFIGVALUE = N'1.8.6'
    WHERE CONFIGNAME = N'DBVersion' AND CONFIGVALUE = N'1.8.5';

    COMMIT TRANSACTION;

    SELECT DB_NAME() AS DatabaseName, CONFIGVALUE AS DBVersion
    FROM dbo.TBLCONFIG
    WHERE CONFIGNAME = N'DBVersion';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

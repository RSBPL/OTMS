/*
   Apply in the OTMS_Blazor database.
   The EasyWDMS database name is supplied from the configured ADMS connection.
   History status reflects the most recent attempt, so a later failed scan can
   change a previously verified patient back to Not Verified.
*/
CREATE OR ALTER PROCEDURE dbo.usp_ShowPreRegistrationHistoryForFingerVerificationWDMS
    @Uhid VARCHAR(50) = NULL,
    @IClockDb SYSNAME = NULL,
    @IncludeAllUhid BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Uhid = LTRIM(RTRIM(ISNULL(@Uhid, '')));
    SET @IClockDb = LTRIM(RTRIM(ISNULL(@IClockDb, '')));

    IF @Uhid = ''
        THROW 50001, 'A UHID is required.', 1;
    IF DB_ID(@IClockDb) IS NULL
        THROW 50002, 'The configured EasyWDMS database does not exist on this SQL Server.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.tblPreRegistration WHERE UhidNo = @Uhid)
        THROW 50003, 'Pre-registration was not found for the supplied UHID.', 1;

    DECLARE @ClockDb NVARCHAR(258) = QUOTENAME(@IClockDb);
    DECLARE @Sql NVARCHAR(MAX) = N'
SELECT
    p.Type,
    fi.FingerId,
    fi.UhidNo,
    p.Name,
    p.Gender,
    dbo.fn_GETAGE(p.DateOfBirth, '''') AS Age,
    CASE WHEN EXISTS
    (
        SELECT 1
        FROM ' + @ClockDb + N'.dbo.personnel_employee AS e
        INNER JOIN ' + @ClockDb + N'.dbo.iclock_biophoto AS bp ON bp.employee_id = e.id
        WHERE LTRIM(RTRIM(e.emp_code)) = LTRIM(RTRIM(CONVERT(VARCHAR(100), fi.FingerId)))
          AND NULLIF(LTRIM(RTRIM(bp.register_photo)), '''') IS NOT NULL
    )
        THEN ''<span class="btn btn-success btn-sm">Registered</span>''
        ELSE ''<span class="btn btn-danger btn-sm">Not Registered</span>''
    END AS BioMetricRegistration,
    CASE WHEN EXISTS
    (
        SELECT 1
        FROM ' + @ClockDb + N'.dbo.personnel_employee AS e
        INNER JOIN ' + @ClockDb + N'.dbo.iclock_biophoto AS bp ON bp.employee_id = e.id
        WHERE LTRIM(RTRIM(e.emp_code)) = LTRIM(RTRIM(CONVERT(VARCHAR(100), fi.FingerId)))
          AND bp.enroll_sn IN
          (
              SELECT LTRIM(RTRIM(ConnectTo))
              FROM dbo.ActiveNodes
              WHERE NStatus = ''1'' AND Mode = ''LAB'' AND NULLIF(LTRIM(RTRIM(ConnectTo)), '''') IS NOT NULL
          )
    )
        THEN ''<span class="btn btn-success btn-sm">Transfered</span>''
        ELSE ''<span class="btn btn-danger btn-sm">Not Transfered</span>''
    END AS TransferedInLabDevice,
    CASE WHEN latest.ApproveReject = ''Approved''
        THEN ''<span class="btn btn-success btn-sm">Verified</span>''
        ELSE ''<span class="btn btn-danger btn-sm">Not Verified</span>''
    END AS IsVerified
FROM dbo.tblFingerId AS fi
INNER JOIN dbo.tblPreRegistration AS p ON p.UhidNo = fi.UhidNo
OUTER APPLY
(
    SELECT TOP (1) v.ApproveReject
    FROM dbo.tblPreRegistrationVerification AS v
    WHERE v.Uhid = p.UhidNo
    ORDER BY v.Id DESC
) AS latest
WHERE
    (@pIncludeAll = 1 AND EXISTS
    (
        SELECT 1 FROM dbo.tblPreRegistration AS anchor
        WHERE anchor.UhidNo = @pUhid AND anchor.RefNo = p.RefNo
    ))
    OR (@pIncludeAll = 0 AND p.UhidNo = @pUhid)
ORDER BY p.Type DESC, fi.FingerId;';

    EXEC sys.sp_executesql
        @Sql,
        N'@pUhid VARCHAR(50), @pIncludeAll BIT',
        @pUhid = @Uhid,
        @pIncludeAll = @IncludeAllUhid;
END;
GO

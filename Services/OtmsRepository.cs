using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Data.SqlClient;
using OTMS.Blazor.Data;

namespace OTMS.Blazor.Services;

public sealed class OtmsRepository
{
	private readonly Db _db;
	private readonly IConfiguration _config;

	public OtmsRepository(Db db, IConfiguration config)
	{
		_db = db;
		_config = config;
	}

	public bool IsAdmsEnabled()
		=> string.Equals(_config["ADMS:Enabled"], "true", StringComparison.OrdinalIgnoreCase)
		   && !string.IsNullOrWhiteSpace(_config["ADMS:ConnectionString"]);
	public string AdmsDeviceSoftware() => (_config["ADMS:DeviceSoftware"] ?? "").Trim().ToUpperInvariant();
	private string? AdmsConnectionString() => _config["ADMS:ConnectionString"];
	private string? AdmsDatabaseName()
	{
		var cs = AdmsConnectionString();
		if (string.IsNullOrWhiteSpace(cs)) return null;
		try { return new SqlConnectionStringBuilder(cs).InitialCatalog; }
		catch { return null; }
	}

	private const string PreRegUnitSql = @"LEFT JOIN Users_Master um ON um.UsrName = p.CreatedBy
OUTER APPLY (SELECT TOP 1 LTRIM(RTRIM(ISNULL(UNITCODE,''))) AS UnitCode FROM TBLPATIENT WHERE LTRIM(RTRIM(UHID)) = LTRIM(RTRIM(p.UhidNo))) pat";

	private const string PreRegUnitExpr = @"COALESCE(NULLIF(pat.UnitCode,''), NULLIF(LTRIM(RTRIM(um.U_Code)),''))";

	private const string PreRegUnitFilter = @"(@unitCode IS NULL OR @unitCode='' OR " + PreRegUnitExpr + @" = @unitCode)";

	public async Task<string> GetDashboardChartJsonAsync(string type, int year, int month, string? unitCode = null)
	{
		List<Row> rows = await DashboardChartDataAsync(type, year, month, unitCode);
		if (string.Equals(type, "Pie", StringComparison.OrdinalIgnoreCase))
		{
			var list = rows.Select((Row row) => new
			{
				y = row.I("OrganCount"),
				name = row.S("BodyPart")
			}).ToList();
			return JsonSerializer.Serialize(list);
		}
		List<object> list2 = new List<object>();
		foreach (Row r in rows)
		{
			int[] data = new int[12];
			string[] months = new string[12]
			{
				"jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct",
				"nov", "dec"
			};
			for (int i = 0; i < months.Length; i++)
			{
				data[i] = r.I(months[i]);
			}
			list2.Add(new
			{
				name = r.S("BodyPart"),
				data = data
			});
		}
		return JsonSerializer.Serialize(list2);
	}

	public async Task<string> GetTransplantSummaryJsonAsync(int year, string month, string bodyPart, string? unitCode = null)
	{
		var list = (await _db.QueryRowsAsync(@"SELECT r.CaseId, r.UHID AS Uhid, r.Name, r.Gender,
       ISNULL(CONVERT(VARCHAR, r.DateOfBirth, 106), '') AS DateOfBirth, bd.BodyPart,
       CONVERT(VARCHAR, r.CreateDate, 106) AS RegistrationDate,
       ISNULL(CONVERT(VARCHAR, r.TransplantDate, 106), '') AS TransplantDate,
       (SELECT Name FROM tblDoctor WHERE DoctorId = r.ConsultantName) AS ConsultantName,
       (SELECT Name FROM tblDoctor WHERE DoctorId = r.PhysicianName) AS PhysicianName
FROM tblBodyPartRecipientDonor rp
JOIN tblBodyPart bd ON rp.BodyPartId = bd.BodyPartId
JOIN tblRecipient r ON r.RecipientId = rp.RecipientId
WHERE YEAR(r.CreateDate) = @year
  AND (@monthNum IS NULL OR MONTH(r.CreateDate) = @monthNum)
  AND (@bodyPart = 'All' OR bd.BodyPart = @bodyPart)
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
ORDER BY r.CaseId DESC", new
		{
			year,
			monthNum = ParseMonthNumber(month),
			bodyPart = string.IsNullOrWhiteSpace(bodyPart) ? "All" : bodyPart,
			unitCode
		})).Select((Row r) => new
		{
			CaseId = r.S("CaseId"),
			Uhid = r.S("Uhid"),
			Name = r.S("Name"),
			Gender = r.S("Gender"),
			DateOfBirth = r.S("DateOfBirth"),
			BodyPart = r.S("BodyPart"),
			RegistrationDate = r.S("RegistrationDate"),
			TransplantDate = r.S("TransplantDate"),
			ConsultantName = r.S("ConsultantName"),
			PhysicianName = r.S("PhysicianName")
		}).ToList();
		return JsonSerializer.Serialize(list);
	}

	private static int? ParseMonthNumber(string? month)
	{
		if (string.IsNullOrWhiteSpace(month)) return null;
		var text = month.Trim();
		if (int.TryParse(text, out var number) && number >= 1 && number <= 12) return number;
		if (DateTime.TryParseExact(text + " 1 2010", new[] { "MMM d yyyy", "MMMM d yyyy" },
			System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt))
			return dt.Month;
		if (DateTime.TryParse(text + "1 2010", System.Globalization.CultureInfo.InvariantCulture,
			System.Globalization.DateTimeStyles.None, out dt))
			return dt.Month;
		return null;
	}

	public Task<List<Row>> DashboardBodyPartsAsync()
	{
		return _db.QueryRowsAsync("SELECT BodyPartId, BodyPart FROM tblBodyPart ORDER BY BodyPart");
	}

	public async Task<List<Row>> DashboardChartDataAsync(string type, int year, int month, string? unitCode = null)
	{
		if (string.Equals(type, "Pie", StringComparison.OrdinalIgnoreCase))
		{
			return await _db.QueryRowsAsync(@"SELECT COUNT(rp.BodyPartId) AS OrganCount, bd.BodyPart
FROM tblBodyPartRecipientDonor rp
JOIN tblBodyPart bd ON rp.BodyPartId = bd.BodyPartId
JOIN tblRecipient r ON r.RecipientId = rp.RecipientId
WHERE YEAR(r.CreateDate) = @year
  AND (@month = 0 OR MONTH(r.CreateDate) = @month)
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
GROUP BY bd.BodyPart", new { year, month, unitCode });
		}

		return await _db.QueryRowsAsync(@"SELECT * FROM (
    SELECT bd.BodyPart, LEFT(DATENAME(MONTH, r.CreateDate), 3) AS MonthName, bd.BodyPartId
    FROM tblBodyPartRecipientDonor rp
    JOIN tblBodyPart bd ON rp.BodyPartId = bd.BodyPartId
    JOIN tblRecipient r ON r.RecipientId = rp.RecipientId
    WHERE YEAR(r.CreateDate) = @year
      AND (@month = 0 OR MONTH(r.CreateDate) = @month)
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
) Result
PIVOT (
    COUNT(BodyPartId) FOR MonthName IN ([jan], [feb], [mar], [apr], [may], [jun], [jul], [aug], [sep], [oct], [nov], [dec])
) PivotData", new { year, month, unitCode });
	}

	public async Task<Row> DashboardCountsAsync(string? unitCode = null)
	{
		var sql = @"SELECT
    (SELECT COUNT(*) FROM tblPreRegistration p
     " + PreRegUnitSql + @"
     WHERE " + PreRegUnitFilter + @") AS PreRegistrations,
    (SELECT COUNT(*) FROM tblRecipient r
     WHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS Recipients,
    (SELECT COUNT(*) FROM tblDonor d
     WHERE (@unitCode IS NULL OR @unitCode = '' OR EXISTS (
        SELECT 1 FROM tblRecipient r WHERE r.RecipientId = d.RecipientId AND LTRIM(RTRIM(r.Unitcode)) = @unitCode))) AS Donors,
    (SELECT COUNT(*) FROM tblCounselling c
     LEFT JOIN tblRecipient r ON r.RecipientId = c.RecipientId
     WHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS Counselling,
    (SELECT COUNT(*) FROM tblAuthorisation a
     LEFT JOIN tblRecipient r ON TRY_CAST(r.CaseId AS int) = a.CaseId
     WHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS Authorisations,
    (SELECT COUNT(*) FROM tblBodyPartRecipientDonor rp
     JOIN tblRecipient r ON r.RecipientId = rp.RecipientId
     WHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS Allocations,
    (SELECT COUNT(*) FROM tblPreRegistrationVerification v
     OUTER APPLY (
        SELECT TOP 1 " + PreRegUnitExpr + @" AS UnitCode
        FROM tblPreRegistration p
        " + PreRegUnitSql + @"
        WHERE LTRIM(RTRIM(p.UhidNo)) = LTRIM(RTRIM(v.Uhid))
        ORDER BY p.Id DESC) pu
     WHERE v.ApproveReject = 'Approved'
       AND (@unitCode IS NULL OR @unitCode = '' OR pu.UnitCode = @unitCode)) AS ApprovedPreRegs,
    (SELECT COUNT(*) FROM tblRecipient r
     WHERE r.CreateDate >= DATEADD(day,-7,GETDATE())
       AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS NewThisWeek,
    (SELECT COUNT(*) FROM tblRecipient r
     WHERE r.TransplantDate IS NOT NULL
       AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)) AS Transplants";
		return (await _db.QueryFirstRowAsync(sql, new { unitCode })) ?? new Row();
	}

	public async Task<List<Row>> BodyPartSummaryAsync(string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT b.BodyPart, COUNT(rp.Id) AS Cnt\nFROM tblBodyPartRecipientDonor rp\nINNER JOIN tblBodyPart b ON b.BodyPartId = rp.BodyPartId\nINNER JOIN tblRecipient r ON r.RecipientId = rp.RecipientId\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nGROUP BY b.BodyPart\nORDER BY Cnt DESC", new { unitCode });
	}

	public async Task<List<Row>> RecentRecipientsAsync(int take = 8, string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT TOP (@take) RecipientId, CaseId, Name, UHID, Gender, BloodGroup, CreateDate, Unitcode\nFROM tblRecipient\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode)\nORDER BY RecipientId DESC", new { take, unitCode });
	}

	public async Task<List<Row>> MonthlyActivityAsync(string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT FORMAT(CreateDate,'MMM yyyy') AS MonthLabel,\n       YEAR(CreateDate) AS Yr, MONTH(CreateDate) AS Mn, COUNT(*) AS Cnt\nFROM tblRecipient\nWHERE CreateDate >= DATEADD(month,-5,DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1))\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode)\nGROUP BY FORMAT(CreateDate,'MMM yyyy'), YEAR(CreateDate), MONTH(CreateDate)\nORDER BY Yr, Mn", new { unitCode });
	}

	public async Task<List<Row>> ListUsersAsync()
	{
		return await _db.QueryRowsAsync("SELECT u.UsrName, u.U_Code, ISNULL(un.U_Name,'') AS UnitName, ISNULL(u.L_Code,'') AS L_Code\nFROM Users_Master u\nLEFT JOIN Unit_Master un ON un.U_Code = u.U_Code\nORDER BY u.UsrName");
	}

	public async Task SaveUserAsync(string? originalName, string userName, string password, string unitCode, string role, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO Users_Master (UsrName, PsWord, U_Code, L_Code)\nVALUES (@userName, @pwd, @unitCode, @role)", new
			{
				userName = userName,
				pwd = AuthService.Base64Encode(password),
				unitCode = unitCode,
				role = role
			});
			return;
		}
		bool setsPassword = !string.IsNullOrWhiteSpace(password);
		string sql = "UPDATE Users_Master SET UsrName=@userName, U_Code=@unitCode, L_Code=@role" + (setsPassword ? ", PsWord=@pwd" : string.Empty) + " WHERE UsrName=@originalName";
		await _db.ExecuteAsync(sql, new
		{
			userName = userName,
			originalName = originalName,
			pwd = AuthService.Base64Encode(password),
			unitCode = unitCode,
			role = role
		});
	}

	public Task DeleteUserAsync(string userName)
	{
		return _db.ExecuteAsync("DELETE FROM Users_Master WHERE UsrName=@userName", new { userName });
	}

	public Task<List<UnitRecord>> ListUnitsAsync()
	{
		return _db.QueryAsync<UnitRecord>("SELECT U_Code,U_Name,U_Add,U_Phone,U_Email,U_Fax,U_FaceIdprifix,ISNULL(U_FaceIdFormat,'1') AS U_FaceIdFormat,ISNULL(U_UhidPrefix,'') AS U_UhidPrefix FROM Unit_Master ORDER BY U_Code");
	}

	public Task<List<Row>> ListUnitsAsyncRows()
	{
		return _db.QueryRowsAsync("SELECT U_Code, U_Name FROM Unit_Master ORDER BY U_Name");
	}

	public async Task SaveUnitAsync(string uCode, string name, string? address, string? phone, string? email, string? fax, string? faceIdPrefix, string? faceIdFormat, string? uhidPrefix, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO Unit_Master (U_Code,U_Name,U_Add,U_Phone,U_Email,U_Fax,U_FaceIdprifix,U_FaceIdFormat,U_UhidPrefix)\nVALUES (@uCode,@name,@address,@phone,@email,@fax,@faceIdPrefix,@faceIdFormat,@uhidPrefix)", new { uCode, name, address, phone, email, fax, faceIdPrefix, faceIdFormat, uhidPrefix });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE Unit_Master SET U_Name=@name, U_Add=@address, U_Phone=@phone, U_Email=@email, U_Fax=@fax, U_FaceIdprifix=@faceIdPrefix, U_FaceIdFormat=@faceIdFormat, U_UhidPrefix=@uhidPrefix\nWHERE U_Code=@uCode", new { uCode, name, address, phone, email, fax, faceIdPrefix, faceIdFormat, uhidPrefix });
		}
	}

	public async Task DeleteUnitAsync(string uCode)
	{
		int users = Convert.ToInt32((await _db.ScalarAsync("SELECT COUNT(1) FROM Users_Master WHERE U_Code=@uCode", new { uCode })) ?? ((object)0));
		if (users > 0)
		{
			throw new InvalidOperationException($"Cannot delete this unit because {users} user(s) are assigned to it.");
		}
		await _db.ExecuteAsync("DELETE FROM Unit_Master WHERE U_Code=@uCode", new { uCode });
	}

	public Task<List<RoleRecord>> ListRolesAsync()
	{
		return _db.QueryAsync<RoleRecord>("SELECT Code, RoleDescription, ISNULL(Misc1,'') AS UnitCode FROM RoleMaster ORDER BY Code");
	}

	public Task<List<Row>> ListRolesAsyncRows()
	{
		return _db.QueryRowsAsync("SELECT Code, RoleDescription, ISNULL(Misc1,'') AS UnitCode FROM RoleMaster ORDER BY RoleDescription");
	}

	public async Task<long> GetNextRoleCodeAsync()
	{
		return Convert.ToInt64((await _db.ScalarAsync("SELECT ISNULL(MAX(Code),0)+1 FROM RoleMaster")) ?? ((object)1));
	}

	public async Task SaveRoleAsync(long code, string description, bool isNew, string? unitCode = null)
	{
		unitCode = string.IsNullOrWhiteSpace(unitCode) ? "0" : unitCode.Trim();
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO RoleMaster (RoleDescription, Misc1) VALUES (@description, @unitCode)", new { description, unitCode });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE RoleMaster SET RoleDescription=@description, Misc1=@unitCode WHERE Code=@code", new { code, description, unitCode });
		}
	}

	public async Task DeleteRoleAsync(long code)
	{
		string roleName = (await _db.ScalarAsync("SELECT TOP 1 RoleDescription FROM RoleMaster WHERE Code=@code", new { code })) as string;
		if (!string.IsNullOrWhiteSpace(roleName))
		{
			int used = Convert.ToInt32((await _db.ScalarAsync("SELECT COUNT(1) FROM PrivilegeMaster WHERE [Role]=@roleName", new { roleName })) ?? ((object)0));
			if (used > 0)
			{
				throw new InvalidOperationException("Cannot delete this role because it is assigned in privileges.");
			}
		}
		int users = Convert.ToInt32((await _db.ScalarAsync("SELECT COUNT(1) FROM Users_Master WHERE L_Code=@codeStr", new
		{
			codeStr = code.ToString()
		})) ?? ((object)0));
		if (users > 0)
		{
			throw new InvalidOperationException($"Cannot delete this role because {users} user(s) are assigned to it.");
		}
		await _db.ExecuteAsync("DELETE FROM RoleMaster WHERE Code=@code", new { code });
	}

	public Task<List<MenuRecord>> ListMenusAsync()
	{
		return _db.QueryAsync<MenuRecord>("SELECT MenuCode, MenuDescription, URL, SEQUENCE FROM MenuMaster ORDER BY MenuCode");
	}

	public async Task SaveMenuAsync(string originalCode, string menuCode, string description, string url, int sequence, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO MenuMaster (MenuCode, MenuDescription, URL, SEQUENCE)\nVALUES (@menuCode, @description, @url, @sequence)", new { menuCode, description, url, sequence });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE MenuMaster SET MenuCode=@menuCode, MenuDescription=@description, URL=@url, SEQUENCE=@sequence\nWHERE MenuCode=@originalCode", new { originalCode, menuCode, description, url, sequence });
		}
	}

	public Task DeleteMenuAsync(string menuCode)
	{
		return _db.ExecuteAsync("DELETE FROM MenuMaster WHERE MenuCode=@menuCode", new { menuCode });
	}

	public Task<List<PrivilegeRecord>> ListPrivilegesAsync()
	{
		return _db.QueryAsync<PrivilegeRecord>("SELECT Role, MenuCode, Status FROM PrivilegeMaster ORDER BY Role, MenuCode");
	}

	public async Task SetPrivilegeAsync(string role, string menuCode, bool allowed)
	{
		if (Convert.ToInt32(await _db.ScalarAsync("SELECT COUNT(*) FROM PrivilegeMaster WHERE Role=@role AND MenuCode=@menuCode", new { role, menuCode })) > 0)
		{
			await _db.ExecuteAsync("UPDATE PrivilegeMaster SET Status=@status WHERE Role=@role AND MenuCode=@menuCode", new
			{
				role = role,
				menuCode = menuCode,
				status = (allowed ? "1" : "0")
			});
		}
		else
		{
			await _db.ExecuteAsync("INSERT INTO PrivilegeMaster (Role, MenuCode, Status) VALUES (@role,@menuCode,@status)", new
			{
				role = role,
				menuCode = menuCode,
				status = (allowed ? "1" : "0")
			});
		}
	}

	public async Task<List<PrivilegeRecord>> ListUnitPrivilegesAsync(string unitCode)
	{
		unitCode = (unitCode ?? string.Empty).Trim();
		if (unitCode.Length == 0) return new List<PrivilegeRecord>();
		var rows = await _db.QueryRowsAsync(
			"SELECT ParamValue, Status FROM Sft_Settings WHERE ParameterInfo='PRIV_UNIT' AND ParamValue LIKE @prefix ORDER BY ParamValue",
			new { prefix = unitCode + "|%" });
		var list = new List<PrivilegeRecord>();
		foreach (var row in rows)
		{
			var parts = row.S("ParamValue").Split('|', 3);
			if (parts.Length != 3) continue;
			list.Add(new PrivilegeRecord(parts[1], parts[2], row.S("Status")));
		}
		return list;
	}

	public async Task SetUnitPrivilegeAsync(string unitCode, string role, string menuCode, bool allowed)
	{
		unitCode = (unitCode ?? string.Empty).Trim();
		role = (role ?? string.Empty).Trim();
		menuCode = (menuCode ?? string.Empty).Trim();
		if (unitCode.Length == 0 || role.Length == 0 || menuCode.Length == 0)
			throw new InvalidOperationException("Unit, role and menu are required.");
		var key = $"{unitCode}|{role}|{menuCode}";
		var status = allowed ? "1" : "0";
		if (Convert.ToInt32(await _db.ScalarAsync("SELECT COUNT(*) FROM Sft_Settings WHERE ParameterInfo='PRIV_UNIT' AND ParamValue=@key", new { key })) > 0)
		{
			await _db.ExecuteAsync("UPDATE Sft_Settings SET Status=@status WHERE ParameterInfo='PRIV_UNIT' AND ParamValue=@key", new { key, status });
		}
		else
		{
			await _db.ExecuteAsync("INSERT INTO Sft_Settings (ParameterInfo, ParamValue, Status, DESCRIPTION) VALUES ('PRIV_UNIT', @key, @status, 'Unit privilege')", new { key, status });
		}
	}

	public Task<List<DocumentTypeRecord>> ListDocumentTypesAsync()
	{
		return _db.QueryAsync<DocumentTypeRecord>("SELECT DocumentId, DocumentName, Description FROM tblDocumentTypes ORDER BY DocumentName");
	}

	public async Task<string> SaveDocumentTypeAsync(string action, int id, string name, string? description)
	{
		// Legacy DocumentTypes.InsertUpdateDocumentTypes -> sp_InsertUpdateDocumentTypes.
		// Returns Saved, Updated, DuplicateInsert or DuplicateUpdate.
		var result = await _db.ScalarAsync("sp_InsertUpdateDocumentTypes",
			new { Action = action, DocumentId = id, DocumentName = name, Description = description },
			CommandType.StoredProcedure);
		return Convert.ToString(result ?? string.Empty) ?? string.Empty;
	}

	public Task<Row?> GetDocumentTypeByIdAsync(int id)
	{
		return _db.QueryFirstRowAsync("sp_GetDocumentTypesById",
			new { DocumentId = id }, CommandType.StoredProcedure);
	}

	public Task<int> DeleteDocumentTypeAsync(int id)
	{
		return _db.ExecuteAsync("sp_DeleteDocumentType",
			new { DocumentId = id }, CommandType.StoredProcedure);
	}

	public Task<List<BodyPartRecord>> ListBodyPartsAsync()
	{
		return _db.QueryAsync<BodyPartRecord>("SELECT BodyPartId, BodyPart, Description FROM tblBodyPart ORDER BY BodyPart");
	}

	public async Task SaveBodyPartAsync(int id, string bodyPart, string? description, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO tblBodyPart (BodyPart, Description) VALUES (@bodyPart, @description)", new { bodyPart, description });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE tblBodyPart SET BodyPart=@bodyPart, Description=@description WHERE BodyPartId=@id", new { id, bodyPart, description });
		}
	}

	public Task DeleteBodyPartAsync(int id)
	{
		return _db.ExecuteAsync("DELETE FROM tblBodyPart WHERE BodyPartId=@id", new { id });
	}

	public Task<List<DesignationRecord>> ListDesignationsAsync()
	{
		return _db.QueryAsync<DesignationRecord>("SELECT DesignationId, Designation, Description FROM tblDesignation ORDER BY Designation");
	}

	public async Task SaveDesignationAsync(int id, string designation, string? description, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO tblDesignation (Designation, Description, CreateDate)\nVALUES (@designation, @description, GETDATE())", new { designation, description });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE tblDesignation SET Designation=@designation, Description=@description, UpdateDate=GETDATE()\nWHERE DesignationId=@id", new { id, designation, description });
		}
	}

	public Task DeleteDesignationAsync(int id)
	{
		return _db.ExecuteAsync("DELETE FROM tblDesignation WHERE DesignationId=@id", new { id });
	}

	public Task<List<QualificationRecord>> ListQualificationsAsync()
	{
		return _db.QueryAsync<QualificationRecord>("SELECT QualificationId, Qualification, Description FROM tblQualification ORDER BY Qualification");
	}

	public async Task SaveQualificationAsync(int id, string qualification, string? description, bool isNew)
	{
		if (isNew)
		{
			await _db.ExecuteAsync("INSERT INTO tblQualification (Qualification, Description, CreateDate)\nVALUES (@qualification, @description, GETDATE())", new { qualification, description });
		}
		else
		{
			await _db.ExecuteAsync("UPDATE tblQualification SET Qualification=@qualification, Description=@description, UpdateDate=GETDATE()\nWHERE QualificationId=@id", new { id, qualification, description });
		}
	}

	public Task DeleteQualificationAsync(int id)
	{
		return _db.ExecuteAsync("DELETE FROM tblQualification WHERE QualificationId=@id", new { id });
	}

	// ---- Doctors master (legacy Masters/Doctor_Master.aspx + Doctor.aspx) ----

	public Task<List<Row>> ListDoctorsMasterAsync()
	{
		// Legacy WebService.GetDoctors list query.
		return _db.QueryRowsAsync(@"SELECT DoctorId,
       LTRIM(RTRIM(ISNULL(Name,''))) AS Name,
       ISNULL(Gender,'') AS Gender,
       CONVERT(varchar(20), DateOfBirth, 106) AS DateOfBirthLabel,
       ISNULL(DoctorType,'') AS DoctorType,
       ISNULL(Email,'') AS Email,
       ISNULL(PhoneNo,'') AS PhoneNo,
       ISNULL(ImagePath,'') AS ImagePath
FROM tblDoctor
ORDER BY Name ASC");
	}

	public Task<List<Row>> ListDoctorQualificationsAsync()
	{
		// Legacy Doctor.aspx BindDdls: ORDER BY QualificationId.
		return _db.QueryRowsAsync("SELECT QualificationId, LTRIM(RTRIM(ISNULL(Qualification,''))) AS Qualification FROM tblQualification ORDER BY QualificationId");
	}

	public Task<List<Row>> ListDoctorDesignationsAsync()
	{
		// Legacy Doctor.aspx BindDdls: ORDER BY DesignationId.
		return _db.QueryRowsAsync("SELECT DesignationId, LTRIM(RTRIM(ISNULL(Designation,''))) AS Designation FROM tblDesignation ORDER BY DesignationId");
	}

	public Task<Row?> GetDoctorForEditAsync(int doctorId)
	{
		// Legacy Doctor.aspx GetDoctorDetails.
		return _db.QueryFirstRowAsync(@"SELECT LTRIM(RTRIM(ISNULL(Name,''))) AS Name,
       ISNULL(Gender,'') AS Gender,
       CONVERT(varchar(10), DateOfBirth, 103) AS DateOfBirthText,
       ISNULL(DoctorType,'') AS DoctorType,
       ISNULL(QualificationId,0) AS QualificationId,
       ISNULL(DesignationId,0) AS DesignationId,
       ISNULL(CurrentlyWorkingHostpial,'') AS CurrentlyWorkingHostpial,
       ISNULL(MedicalInstituteName,'') AS MedicalInstituteName,
       ISNULL(RegistratioinNumber,'') AS RegistratioinNumber,
       ISNULL(PassingYear,0) AS PassingYear,
       ISNULL(Email,'') AS Email,
       ISNULL(PhoneNo,'') AS PhoneNo,
       ISNULL(ImagePath,'') AS ImagePath,
       ISNULL(PermanentAddress,'') AS PermanentAddress,
       ISNULL(PermanentCity,'') AS PermanentCity,
       ISNULL(PermanentState,'') AS PermanentState,
       ISNULL(PermanentCountry,'') AS PermanentCountry,
       ISNULL(PermanentPincode,'') AS PermanentPincode,
       ISNULL(CorrespondingAddress,'') AS CorrespondingAddress,
       ISNULL(CorrespondingCity,'') AS CorrespondingCity,
       ISNULL(CorrespondingState,'') AS CorrespondingState,
       ISNULL(CorrespondingCountry,'') AS CorrespondingCountry,
       ISNULL(CorrespondingPincode,'') AS CorrespondingPincode,
       ISNULL(Remarks,'') AS Remarks
FROM tblDoctor
WHERE DoctorId=@doctorId", new { doctorId });
	}

	public async Task<string> SaveDoctorMasterAsync(int doctorId, string action, string createdBy,
		string name, string gender, DateTime? dateOfBirth, string doctorType,
		int qualificationId, string institute, string registrationNo, int passingYear, int designationId,
		string workingHospital, string phoneNo, string email, string imagePath,
		string permanentAddress, string permanentCity, string permanentState, string permanentCountry, string permanentPincode,
		string correspondingAddress, string correspondingCity, string correspondingState, string correspondingCountry, string correspondingPincode,
		string remarks)
	{
		// Legacy Doctor.SaveDoctor -> sp_doctor. Returns Saved, Updated or the SQL error message
		// (Phone No already exsits / Email already exsits).
		try
		{
			var result = await _db.ScalarAsync("sp_doctor", new
			{
				DoctorId = doctorId,
				Name = name,
				Gender = gender,
				DateOfBirth = dateOfBirth,
				DoctorType = doctorType,
				QualificationId = qualificationId,
				MedicalInstituteName = institute,
				RegistratioinNumber = registrationNo,
				PassingYear = passingYear,
				DesignationId = designationId,
				CurrentlyWorkingHostpial = workingHospital,
				PhoneNo = phoneNo,
				Email = email,
				ImagePath = imagePath ?? string.Empty,
				PermanentAddress = permanentAddress,
				PermanentCity = permanentCity,
				PermanentState = permanentState,
				PermanentCountry = permanentCountry,
				PermanentPincode = permanentPincode,
				CorrespondingAddress = correspondingAddress,
				CorrespondingCity = correspondingCity,
				CorrespondingState = correspondingState,
				CorrespondingCountry = correspondingCountry,
				CorrespondingPincode = correspondingPincode,
				Remarks = remarks,
				CreatedBy = createdBy ?? string.Empty,
				UpdatedBy = string.Equals(action, "Update", StringComparison.OrdinalIgnoreCase) ? (createdBy ?? string.Empty) : string.Empty,
				Action = action
			}, CommandType.StoredProcedure);
			return Convert.ToString(result ?? string.Empty)?.Trim() ?? string.Empty;
		}
		catch (SqlException ex)
		{
			return ex.Message;
		}
		catch
		{
			return "Something went wrong...";
		}
	}

	public async Task<string> DeleteDoctorMasterAsync(int doctorId)
	{
		// Legacy WebService.GenericTrash -> sp_DeleteDoctor. Returns 'Deleted' or the SQL error message.
		try
		{
			var result = await _db.ScalarAsync("sp_DeleteDoctor", new { DoctorId = doctorId }, CommandType.StoredProcedure);
			return Convert.ToString(result ?? string.Empty)?.Trim() ?? string.Empty;
		}
		catch (SqlException ex)
		{
			return ex.Message;
		}
		catch
		{
			return "Something went wrong...";
		}
	}

	public async Task<List<Row>> ListPreRegistrationsAsync(string search = "", string type = "", string? unitCode = null)
	{
		var sql = @"SELECT p.Id, p.RefNo, p.Type, p.UhidNo, p.Name, p.GuardianName, p.Gender, p.DateOfBirth,
       p.BloodGroup, p.MobileNo, p.Email, p.Nationality, p.CreatedBy, p.CreateDate,
       " + PreRegUnitExpr + @" AS Unitcode,
       COALESCE(v.ApproveReject,'Pending') AS Status
FROM tblPreRegistration p
" + PreRegUnitSql + @"
OUTER APPLY (SELECT TOP 1 ApproveReject FROM tblPreRegistrationVerification x
             WHERE x.Uhid = p.UhidNo ORDER BY x.Id DESC) v
WHERE (@search='' OR p.Name LIKE '%' + @search + '%' OR p.UhidNo LIKE '%' + @search + '%'
       OR p.MobileNo LIKE '%' + @search + '%')
  AND (@type='' OR p.Type=@type)
  AND " + PreRegUnitFilter + @"
ORDER BY p.Id DESC";
		return await _db.QueryRowsAsync(sql, new { search, type, unitCode });
	}

	public async Task CreatePreRegistrationAsync(string type, string uhid, string name, string guardian, string gender, DateTime? dob, string bloodGroup, string mobile, string email, string nationality, string createdBy)
	{
		await _db.ExecuteAsync("INSERT INTO tblPreRegistration\n    (Type, UhidNo, Name, GuardianName, Gender, DateOfBirth, BloodGroup, MobileNo, Email, Nationality, CreatedBy, CreateDate)\nVALUES\n    (@type, @uhid, @name, @guardian, @gender, @dob, @bloodGroup, @mobile, @email, @nationality, @createdBy, GETDATE())", new
		{
			type, uhid, name, guardian, gender, dob, bloodGroup, mobile, email, nationality,
			createdBy
		});
	}

	public Task DeletePreRegistrationAsync(int id)
	{
		return _db.ExecuteAsync("DELETE FROM tblPreRegistration WHERE Id=@id", new { id });
	}

	public async Task<bool> IsUhidInUnitAsync(string uhid, string? unitCode)
	{
		uhid = (uhid ?? "").Trim();
		unitCode = (unitCode ?? "").Trim();
		if (uhid.Length == 0 || unitCode.Length == 0) return true;
		var count = await _db.ScalarAsync(@"SELECT COUNT(*) FROM (
    SELECT " + PreRegUnitExpr + @" AS UnitCode
    FROM tblPreRegistration p
    " + PreRegUnitSql + @"
    WHERE LTRIM(RTRIM(p.UhidNo)) = @uhid
    UNION ALL
    SELECT LTRIM(RTRIM(ISNULL(UNITCODE, '')))
    FROM TBLPATIENT WHERE LTRIM(RTRIM(UHID)) = @uhid
    UNION ALL
    SELECT LTRIM(RTRIM(ISNULL(Unitcode, '')))
    FROM tblRecipient WHERE LTRIM(RTRIM(UHID)) = @uhid
) x WHERE LTRIM(RTRIM(ISNULL(x.UnitCode, ''))) = @unitCode", new { uhid, unitCode });
		return Convert.ToInt32(count ?? 0) > 0;
	}

	public async Task<List<Row>> PreRegistrationHistoryAsync(string uhid, bool includeAll, string? unitCode = null)
	{
		uhid = (uhid ?? "").Trim();
		if (!string.IsNullOrWhiteSpace(unitCode) && !await IsUhidInUnitAsync(uhid, unitCode))
			return new List<Row>();
		return await _db.QueryRowsAsync("usp_ShowPreRegistrationHistory", new
		{
			Uhid = uhid,
			IncludeAllUhid = includeAll
		}, System.Data.CommandType.StoredProcedure);
	}

	public async Task<Row?> FindPreRegistrationPersonAsync(string value, bool searchByMobile = false, string? unitCode = null)
	{
		value = (value ?? "").Trim();
		if (string.IsNullOrWhiteSpace(value)) return null;
		var searchColumn = searchByMobile ? "MOBILENUMBER" : "UHID";
		return await _db.QueryFirstRowAsync($@"SELECT TOP 1
    LTRIM(RTRIM(ISNULL(UHID, ''))) AS UhidNo,
    LTRIM(RTRIM(ISNULL(NAME, ''))) AS Name,
    LTRIM(RTRIM(ISNULL(FATHERNAME, ''))) AS GuardianName,
    UPPER(LTRIM(RTRIM(ISNULL(SEX, '')))) AS Gender,
    CONVERT(varchar(10), DOB, 103) AS DateOfBirth,
    LTRIM(RTRIM(ISNULL(BLOODGROUP, ''))) AS BloodGroup,
    LTRIM(RTRIM(ISNULL(MOBILENUMBER, ''))) AS MobileNo,
    LTRIM(RTRIM(ISNULL(RESIDENCENUMBER, ''))) AS ResidentialPhoneNo,
    LTRIM(RTRIM(ISNULL(EMAIL, ''))) AS Email,
    LTRIM(RTRIM(ISNULL(ADDRESS, ''))) AS Address,
    LTRIM(RTRIM(ISNULL(STATENAME, ''))) AS StateName,
    LTRIM(RTRIM(ISNULL(PINCODE, ''))) AS Pincode,
    LTRIM(RTRIM(ISNULL(AADHARNO, ''))) AS AadhaarNo,
    LTRIM(RTRIM(ISNULL(PANCARDNO, ''))) AS PanNo,
    LTRIM(RTRIM(ISNULL(PASSPORTNO, ''))) AS PassportNo,
    LTRIM(RTRIM(ISNULL(DLNO, ''))) AS DrivingLicenceNo,
    ISNULL(NULLIF(LTRIM(RTRIM(NATIONALITY)), ''), 'Indian') AS Nationality,
    '' AS PatientType
FROM dbo.TBLPATIENT
WHERE LTRIM(RTRIM(ISNULL({searchColumn}, ''))) = @val
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(ISNULL(UNITCODE, ''))) = @unitCode)", new { val = value, unitCode });
	}

	public Task<List<Row>> SearchPatientUhidSuggestionsAsync(string prefix, int take = 8, string? unitCode = null)
	{
		prefix = (prefix ?? "").Trim();
		if (prefix.Length < 2) return Task.FromResult(new List<Row>());

		return _db.QueryRowsAsync(@"SELECT TOP (@take)
    LTRIM(RTRIM(ISNULL(UHID, ''))) AS UhidNo,
    LTRIM(RTRIM(ISNULL(NAME, ''))) AS Name,
    LTRIM(RTRIM(ISNULL(MOBILENUMBER, ''))) AS MobileNo
FROM dbo.TBLPATIENT
WHERE LTRIM(RTRIM(ISNULL(UHID, ''))) LIKE @prefix + '%'
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(ISNULL(UNITCODE, ''))) = @unitCode)
ORDER BY UHID", new { take, prefix, unitCode });
	}

	public async Task<int> GetUhidCountAsync(string uhid, bool wildcard)
	{
		// Match old BaseClass.GetUhidCount: checks tblFingerId (not tblPreRegistration).
		if (wildcard)
		{
			var obj = await _db.ScalarAsync("SELECT COUNT(*) FROM tblFingerId WHERE UhidNo IS NOT NULL AND UhidNo LIKE @p", new { p = uhid + "%" });
			return Convert.ToInt32(obj ?? 0);
		}
		var obj2 = await _db.ScalarAsync("SELECT COUNT(*) FROM tblFingerId WHERE UhidNo IS NOT NULL AND UhidNo=@uhid", new { uhid });
		return Convert.ToInt32(obj2 ?? 0);
	}

	public async Task<Row?> LookupPatientByUhidAsync(string uhid, string? unitCode = null)
	{
		return await FindPreRegistrationPersonAsync(uhid, searchByMobile: false, unitCode);
	}

	public async Task<int> GetPreRegistrationRefNoAsync(string uhidNo)
	{
		var obj = await _db.ScalarAsync("SELECT ISNULL(RefNo,0) FROM tblPreRegistration WHERE UhidNo=@uhidNo", new { uhidNo = (uhidNo ?? "").Trim() });
		return Convert.ToInt32(obj ?? 0);
	}

	public Task UpdatePreRegistrationRowAsync(string type, string uhidNo, string name, string guardian, string gender, string dob, string bloodGroup, string mobile, string email, string nationality)
	{
		return _db.ExecuteAsync(@"UPDATE tblPreRegistration SET Type=@type, Name=@name, GuardianName=@guardian, Gender=@gender, DateOfBirth=@dob, BloodGroup=@bloodGroup, MobileNo=@mobile, Email=@email, Nationality=@nationality WHERE UhidNo=@uhidNo",
			new { type, uhidNo, name, guardian, gender, dob, bloodGroup, mobile, email, nationality });
	}

	public async Task<List<Row>> ListPreRegistrationFingerVerificationHistoryAsync(string uhid, bool includeAllUhid, string? unitCode = null)
	{
		uhid = (uhid ?? "").Trim();
		if (!string.IsNullOrWhiteSpace(unitCode) && !await IsUhidInUnitAsync(uhid, unitCode))
			return new List<Row>();
		var procedure = string.Equals(AdmsDeviceSoftware(), "ADMS", StringComparison.OrdinalIgnoreCase)
			? "usp_ShowPreRegistrationHistoryForFingerVerification"
			: "usp_ShowPreRegistrationHistoryForFingerVerificationWDMS";

		return await _db.QueryRowsAsync($"EXEC dbo.{procedure} @p0, @p1, @p2",
			new { p0 = uhid, p1 = FingerClockDatabaseName(), p2 = includeAllUhid });
	}

	public async Task<bool> IsFaceIdRegisteredInEasyWdmsAsync(string fingerId)
	{
		var connectionString = AdmsConnectionString();
		if (!IsAdmsEnabled() || string.IsNullOrWhiteSpace(connectionString))
			throw new InvalidOperationException("EasyWDMS is not configured.");
		if (string.IsNullOrWhiteSpace(fingerId)) return false;

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync();
		return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(@"SELECT CAST(CASE WHEN EXISTS
(
    SELECT 1
    FROM dbo.personnel_employee e
    JOIN dbo.iclock_biophoto p ON p.employee_id=e.id
    WHERE LTRIM(RTRIM(e.emp_code))=@fingerId
      AND NULLIF(LTRIM(RTRIM(p.register_photo)), '') IS NOT NULL
) THEN 1 ELSE 0 END AS bit)", new { fingerId = fingerId.Trim() }, commandTimeout: 15));
	}

	public Task<List<string>> ListActiveFaceVerificationDeviceSerialNumbersAsync()
	{
		// Listen to active LAB readers and AUTH readers used by this installation.
		return _db.QueryAsync<string>(@"SELECT DISTINCT LTRIM(RTRIM(ConnectTo)) AS SerialNo
FROM dbo.ActiveNodes
WHERE NStatus='1' AND UPPER(LTRIM(RTRIM(Mode))) IN ('LAB','LABT','AUTH') AND ISNULL(LTRIM(RTRIM(ConnectTo)),'')<>''
ORDER BY SerialNo");
	}

	public async Task<long> GetLatestFaceVerificationTransactionIdAsync(IEnumerable<string> serialNumbers)
	{
		var serials = serialNumbers.Where(serial => !string.IsNullOrWhiteSpace(serial)).Select(serial => serial.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		if (serials.Length == 0) return 0;
		var connectionString = AdmsConnectionString();
		if (!IsAdmsEnabled() || string.IsNullOrWhiteSpace(connectionString))
			throw new InvalidOperationException("EasyWDMS is not configured.");

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync();
		return await connection.ExecuteScalarAsync<long>(new CommandDefinition(@"SELECT ISNULL(MAX(id),0)
FROM dbo.iclock_transaction
WHERE verify_type=15 AND terminal_sn IN @serials",
			new { serials }, commandTimeout: 15));
	}

	public async Task<bool> HasNewFaceVerificationTransactionAsync(string fingerId, long afterTransactionId, IEnumerable<string> serialNumbers)
	{
		var serials = serialNumbers.Where(serial => !string.IsNullOrWhiteSpace(serial)).Select(serial => serial.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		if (serials.Length == 0 || string.IsNullOrWhiteSpace(fingerId)) return false;
		var connectionString = AdmsConnectionString();
		if (!IsAdmsEnabled() || string.IsNullOrWhiteSpace(connectionString))
			throw new InvalidOperationException("EasyWDMS is not configured.");

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync();
		return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(@"SELECT CAST(CASE WHEN EXISTS
(
    SELECT 1
    FROM dbo.iclock_transaction
    WHERE LTRIM(RTRIM(emp_code))=@fingerId
      AND terminal_sn IN @serials
      AND verify_type=15
      AND id>@afterTransactionId
) THEN 1 ELSE 0 END AS bit)",
			new { fingerId = fingerId.Trim(), serials, afterTransactionId }, commandTimeout: 15));
	}

	public Task RecordPreRegistrationFingerVerificationAsync(string uhid, string user, string clientIp, bool verified)
	{
		return _db.ExecuteAsync("EXEC dbo.usp_InsertPreRegistrationFingerVerification @p0, @p1, @p2, @p3",
			new { p0 = (uhid ?? "").Trim(), p1 = (user ?? "").Trim(), p2 = (clientIp ?? "").Trim(), p3 = verified ? "Approved" : "Rejected" });
	}

	private string FingerClockDatabaseName()
	{
		var connectionString = AdmsConnectionString();
		if (string.IsNullOrWhiteSpace(connectionString))
			throw new InvalidOperationException("Fingerprint device database is not configured.");

		var databaseName = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
		if (string.IsNullOrWhiteSpace(databaseName))
			throw new InvalidOperationException("Fingerprint device database name is missing from its connection settings.");

		return databaseName;
	}

	public async Task<bool> HasRecipientInRefAsync(string uhidNo)
	{
		var obj = await _db.ScalarAsync("SELECT COUNT(Type) FROM tblPreRegistration WHERE RefNo IN (SELECT RefNo FROM tblPreRegistration WHERE UhidNo=@uhidNo) AND Type='Recipient'", new { uhidNo });
		return Convert.ToInt32(obj ?? 0) > 0;
	}

	public async Task DeletePreviousCaseFaceIdsAsync(string oldUhidNo, string newUhidNo)
	{
		// Matches BaseClass.deletePreviousCaseFaceIdsUhidWise: find old finger IDs and resign them in ADMS/EazyWDMS.
		oldUhidNo = (oldUhidNo ?? "").Trim();
		newUhidNo = (newUhidNo ?? "").Trim();
		if (string.IsNullOrWhiteSpace(oldUhidNo) || string.IsNullOrWhiteSpace(newUhidNo)) return;
		var rows = await _db.QueryRowsAsync("SELECT ISNULL(NULLIF(LTRIM(RTRIM(FaceId)),''), CONVERT(VARCHAR(50), FingerId)) AS fingerid FROM tblFingerId WHERE UhidNo LIKE @p AND UhidNo<>@newUhid", new { p = oldUhidNo + "%", newUhid = newUhidNo });
		if (rows.Count == 0 || !IsAdmsEnabled()) return;
		var admsCs = AdmsConnectionString();
		if (string.IsNullOrWhiteSpace(admsCs)) return;
		foreach (var r in rows)
		{
			var fingerId = r.S("fingerid");
			if (string.IsNullOrWhiteSpace(fingerId)) continue;
			try
			{
				await using var adms = new SqlConnection(admsCs);
				await adms.OpenAsync();
				var personIdObj = await adms.ExecuteScalarAsync(new CommandDefinition("SELECT id FROM personnel_employee WHERE emp_code=@code", new { code = fingerId.Trim() }));
				var personId = Convert.ToString(personIdObj ?? "");
				if (string.IsNullOrWhiteSpace(personId)) continue;
				await CallTempDelEmployeeApiAsync(personId);
			}
			catch
			{
				// Best-effort like old code (logged there); do not block save.
			}
		}
	}

	private async Task CallTempDelEmployeeApiAsync(string personId)
	{
		var url = (_config["EazyWdms:Url"] ?? "http://127.0.0.1:8000/").TrimEnd('/') + "/personnel/api/employees/adjust_resign/";
		var user = _config["EazyWdms:User"] ?? "admin";
		var pass = _config["EazyWdms:Password"] ?? "Admin@123";
		using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
		var auth = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(user + ":" + pass));
		http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);
		var payload = new
		{
			employees = new[] { personId },
			resign_date = DateTime.Now.AddDays(-2).ToString("yyyy-MM-dd"),
			resign_type = "1",
			reason = "RE-OPERATION",
			disableatt = true,
			report_generation_end_date = DateTime.Now.AddDays(-2).ToString("yyyy-MM-dd")
		};
		var json = System.Text.Json.JsonSerializer.Serialize(payload);
		using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
		await http.PostAsync(url, content);
	}

	public async Task<string> DeleteRegistrationCaseAsync(string caseId, string password)
	{
		// Matches old NewDonorRecipient.aspx.cs DeleteCase: DEL_PASS check, EazyWDMS permanent delete, sp_DeleteCase.
		caseId = (caseId ?? string.Empty).Trim();
		if (string.IsNullOrWhiteSpace(caseId)) return "Search CaseId to delete";
		try
		{
			var dbPass = Convert.ToString(await _db.ScalarAsync(
				"SELECT TOP 1 ParamValue FROM Sft_Settings WHERE ParameterInfo='DEL_PASS' AND Status='Y'")) ?? string.Empty;
			if (!string.Equals(dbPass.Trim(), (password ?? string.Empty).Trim(), StringComparison.Ordinal))
				return "INVALID PASSWORD ";

			var rows = await _db.QueryRowsAsync("SELECT fingerid FROM tblFingerId WHERE CaseId=@caseId", new { caseId });
			foreach (var row in rows)
			{
				var fingerId = row.S("fingerid");
				if (string.IsNullOrWhiteSpace(fingerId)) continue;
				var deleted = await CallPermDelEmployeeApiAsync(fingerId);
				if (!deleted.ok)
					return "ERROR : " + deleted.message;
			}

			return Convert.ToString(await _db.ScalarAsync("sp_DeleteCase",
				new { CASEID = caseId, ADMSDBNAME = (string?)null }, CommandType.StoredProcedure)) ?? string.Empty;
		}
		catch (Exception ex)
		{
			return "ERROR : " + ex.Message;
		}
	}

	private async Task<(bool ok, string message)> CallPermDelEmployeeApiAsync(string fingerId)
	{
		var admsCs = AdmsConnectionString();
		if (string.IsNullOrWhiteSpace(admsCs)) return (true, string.Empty);
		try
		{
			string personId;
			await using (var adms = new SqlConnection(admsCs))
			{
				await adms.OpenAsync();
				var obj = await adms.ExecuteScalarAsync(new CommandDefinition(
					"SELECT id FROM personnel_employee WHERE emp_code=@code", new { code = fingerId.Trim() }));
				personId = Convert.ToString(obj ?? string.Empty) ?? string.Empty;
			}
			if (string.IsNullOrWhiteSpace(personId)) return (true, string.Empty);

			var url = (_config["EazyWdms:Url"] ?? "http://127.0.0.1:8000/").TrimEnd('/') + "/personnel/api/employees/" + personId + "/";
			var user = _config["EazyWdms:User"] ?? "admin";
			var pass = _config["EazyWdms:Password"] ?? "Admin@123";
			using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
			var auth = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(user + ":" + pass));
			http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);
			using var response = await http.DeleteAsync(url);
			var content = await response.Content.ReadAsStringAsync();
			if (response.StatusCode == System.Net.HttpStatusCode.OK) return (true, content);
			if (content.Contains("object does not exist", StringComparison.OrdinalIgnoreCase)) return (true, content);
			return (false, content);
		}
		catch (Exception ex)
		{
			return (false, ex.Message);
		}
	}

	public async Task<int> CountRecipientsInRefAsync(string uhidNo)
	{
		var obj = await _db.ScalarAsync("SELECT COUNT(Type) FROM tblPreRegistration WHERE RefNo IN (SELECT RefNo FROM tblPreRegistration WHERE UhidNo=@uhidNo) AND Type='Recipient'", new { uhidNo = (uhidNo ?? "").Trim() });
		return Convert.ToInt32(obj ?? 0);
	}

	public async Task<bool> IsRowRecipientAsync(string uhidNo)
	{
		var obj = await _db.ScalarAsync("SELECT TOP 1 Type FROM tblPreRegistration WHERE UhidNo=@uhidNo ORDER BY Id DESC", new { uhidNo = (uhidNo ?? "").Trim() });
		return string.Equals(Convert.ToString(obj ?? ""), "Recipient", StringComparison.OrdinalIgnoreCase);
	}

	public async Task<string> GetNextPatientUhidAsync(string? unitCode = null)
	{
		var code = (unitCode ?? "").Trim();
		if (code.Length == 0)
		{
			var fallback = await _db.ScalarAsync("SELECT dbo.fn_NextPatientUHID()");
			return Convert.ToString(fallback ?? "").Trim();
		}
		// Unit UHID prefix + the unit's number format. Falls back to the old generator when the unit has no UHID prefix.
		var obj = await _db.ScalarAsync(@"DECLARE @prefix NVARCHAR(20), @fmt NVARCHAR(10), @digits INT, @maxNo INT, @nextNo INT, @numTxt VARCHAR(20);
SELECT TOP 1 @prefix = NULLIF(LTRIM(RTRIM(ISNULL(U_UhidPrefix,''))),''),
             @fmt = NULLIF(LTRIM(RTRIM(ISNULL(U_FaceIdFormat,''))),'')
FROM Unit_Master
WHERE LTRIM(RTRIM(ISNULL(U_Code,''))) = @unitCode;

IF @prefix IS NULL
    SELECT dbo.fn_NextPatientUHID() AS Uhid;
ELSE
BEGIN
    SET @digits = CASE @fmt WHEN '2' THEN 2 WHEN '3' THEN 3 WHEN '4' THEN 4 WHEN '5' THEN 5 ELSE 0 END;
    SELECT @maxNo = MAX(TRY_CONVERT(INT, SUBSTRING(v.Uhid, LEN(@prefix) + 1, 50)))
    FROM (
        SELECT LTRIM(RTRIM(ISNULL(UHID,''))) AS Uhid FROM dbo.TBLPATIENT
        UNION ALL
        SELECT LTRIM(RTRIM(ISNULL(UhidNo,''))) AS Uhid FROM dbo.tblPreRegistration
    ) v
    WHERE v.Uhid LIKE @prefix + '%'
      AND LEN(v.Uhid) > LEN(@prefix)
      AND TRY_CONVERT(INT, SUBSTRING(v.Uhid, LEN(@prefix) + 1, 50)) IS NOT NULL;
    SET @nextNo = ISNULL(@maxNo, 0) + 1;
    SET @numTxt = CONVERT(VARCHAR(20), @nextNo);
    IF @digits > 0 AND LEN(@numTxt) < @digits
        SET @numTxt = RIGHT(REPLICATE('0', @digits) + @numTxt, @digits);
    SELECT @prefix + @numTxt AS Uhid;
END", new { unitCode = code });
		return Convert.ToString(obj ?? "")?.Trim() ?? "";
	}

	public async Task<string> GetNextFaceIdPreviewAsync(string? unitCode)
	{
		var code = (unitCode ?? "").Trim();
		if (code.Length == 0) return "";
		// Same prefix/format/number logic as usp_PreRegistration so the preview matches the saved Face ID.
		var obj = await _db.ScalarAsync(@"DECLARE @prefix NVARCHAR(20), @fmt NVARCHAR(10), @digits INT, @maxNo INT, @nextNo INT, @numTxt VARCHAR(20);
SELECT TOP 1 @prefix = NULLIF(LTRIM(RTRIM(ISNULL(U_FaceIdprifix,''))),''),
             @fmt = NULLIF(LTRIM(RTRIM(ISNULL(U_FaceIdFormat,''))),'')
FROM Unit_Master
WHERE LTRIM(RTRIM(ISNULL(U_Code,''))) = @unitCode;

IF @prefix IS NULL
    SELECT '' AS FaceId;
ELSE
BEGIN
    SET @digits = CASE @fmt WHEN '2' THEN 2 WHEN '3' THEN 3 WHEN '4' THEN 4 WHEN '5' THEN 5 ELSE 0 END;
    SELECT @maxNo = MAX(TRY_CONVERT(INT, SUBSTRING(FaceId, LEN(@prefix) + 1, 50)))
    FROM tblFingerId
    WHERE FaceId IS NOT NULL
      AND FaceId LIKE @prefix + '%'
      AND LEN(FaceId) > LEN(@prefix)
      AND TRY_CONVERT(INT, SUBSTRING(FaceId, LEN(@prefix) + 1, 50)) IS NOT NULL;
    SET @nextNo = ISNULL(@maxNo, 0) + 1;
    SET @numTxt = CONVERT(VARCHAR(20), @nextNo);
    IF @digits > 0 AND LEN(@numTxt) < @digits
        SET @numTxt = RIGHT(REPLICATE('0', @digits) + @numTxt, @digits);
    SELECT @prefix + @numTxt AS FaceId;
END", new { unitCode = code });
		return Convert.ToString(obj ?? "")?.Trim() ?? "";
	}

	public async Task<int> CreatePatientAsync(Dictionary<string, object?> data)
	{
		const string sql = @"INSERT INTO dbo.TBLPATIENT
(REGISTRATIONID, UHID, TITLE, FIRSTNAME, MIDDLENAME, LASTNAME, NAME, SEX, EMAIL, DOB, NATIONALITY,
 MOBILENUMBER, RESIDENCENUMBER, ADDRESS, FATHERNAME, STATENAME, CITYNAME, PINCODE, PASSPORTNO, PANCARDNO, AADHARNO, DLNO, BLOODGROUP, UNITCODE)
VALUES
(@REGISTRATIONID, @UHID, @TITLE, @FIRSTNAME, @MIDDLENAME, @LASTNAME, @NAME, @SEX, @EMAIL, @DOB, @NATIONALITY,
 @MOBILENUMBER, @RESIDENCENUMBER, @ADDRESS, @FATHERNAME, @STATENAME, @CITYNAME, @PINCODE, @PASSPORTNO, @PANCARDNO, @AADHARNO, @DLNO, @BLOODGROUP, @UNITCODE)";
		return await _db.ExecuteAsync(sql, new
		{
			REGISTRATIONID = S(data, "REGISTRATIONID"),
			UHID = S(data, "UHID"),
			TITLE = S(data, "TITLE"),
			FIRSTNAME = S(data, "FIRSTNAME"),
			MIDDLENAME = S(data, "MIDDLENAME"),
			LASTNAME = S(data, "LASTNAME"),
			NAME = S(data, "NAME"),
			SEX = S(data, "SEX"),
			EMAIL = S(data, "EMAIL"),
			DOB = D(data, "DOB"),
			NATIONALITY = S(data, "NATIONALITY"),
			MOBILENUMBER = S(data, "MOBILENUMBER"),
			RESIDENCENUMBER = S(data, "RESIDENCENUMBER"),
			ADDRESS = S(data, "ADDRESS"),
			FATHERNAME = S(data, "FATHERNAME"),
			STATENAME = S(data, "STATENAME"),
			CITYNAME = S(data, "CITYNAME"),
			PINCODE = S(data, "PINCODE"),
			PASSPORTNO = S(data, "PASSPORTNO"),
			PANCARDNO = S(data, "PANCARDNO"),
			AADHARNO = S(data, "AADHARNO"),
			DLNO = S(data, "DLNO"),
			BLOODGROUP = S(data, "BLOODGROUP"),
			UNITCODE = S(data, "UNITCODE")
		});
	}

	private static string S(Dictionary<string, object?> d, string k)
		=> d.TryGetValue(k, out var v) && v != null ? Convert.ToString(v)?.Trim() ?? "" : "";
	private static object? D(Dictionary<string, object?> d, string k)
	{
		if (!d.TryGetValue(k, out var v) || v == null) return DBNull.Value;
		if (v is DateTime dt) return dt;
		var s = Convert.ToString(v)?.Trim();
		if (string.IsNullOrWhiteSpace(s)) return DBNull.Value;
		return DateTime.TryParse(s, out var parsed) ? parsed : DBNull.Value;
	}

	public static string FormatDateString(string? value)
	{
		var s = (value ?? "").Trim();
		if (string.IsNullOrWhiteSpace(s)) return "";
		if (DateTime.TryParse(s, out var dt)) return dt.ToString("dd/MM/yyyy");
		// try dd/MM/yyyy explicitly
		if (DateTime.TryParseExact(s, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "dd MMM yyyy", "dd-MMM-yyyy" },
			System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt2))
			return dt2.ToString("dd/MM/yyyy");
		return s;
	}

	public static DateTime? ParseDateFlexible(string? value)
	{
		var s = (value ?? "").Trim();
		if (string.IsNullOrWhiteSpace(s)) return null;
		if (DateTime.TryParseExact(s, new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "dd MMM yyyy", "dd-MMM-yyyy" },
			System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt))
			return dt.Date;
		if (DateTime.TryParse(s, out var dt2)) return dt2.Date;
		return null;
	}

	public async Task<int> SavePreRegistrationsAsync(System.Data.DataTable rows, string createdBy, int refId = 0, string? unitCode = null)
	{
		await using var conn = await _db.OpenAsync();
		using var cmd = new SqlCommand("usp_PreRegistration", conn) { CommandType = System.Data.CommandType.StoredProcedure };
		var tvp = cmd.Parameters.AddWithValue("@typePreRegistration", rows);
		tvp.SqlDbType = System.Data.SqlDbType.Structured;
		cmd.Parameters.AddWithValue("@RefId", refId);
		cmd.Parameters.AddWithValue("@CreatedBy", createdBy ?? "");
		cmd.Parameters.Add("@UnitCode", System.Data.SqlDbType.VarChar, 50).Value = string.IsNullOrWhiteSpace(unitCode) ? (object)DBNull.Value : unitCode.Trim();
		var result = await cmd.ExecuteScalarAsync();
		return Convert.ToInt32(result ?? 0);
	}

	public async Task<List<Row>> ListPreRegVerificationsAsync(string search = "", string status = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync(@"SELECT v.Id, v.Uhid, ISNULL(v.ApproveReject,'Pending') AS ApproveReject, v.CreateDate,
       v.UpdateDate, v.CreatedBy,
       ISNULL(p.Name,'') AS PatientName, ISNULL(p.Gender,'') AS Gender, ISNULL(p.Type,'') AS Type,
       p.RefNo, ISNULL(p.BloodGroup,'') AS BloodGroup, ISNULL(p.MobileNo,'') AS MobileNo
FROM tblPreRegistrationVerification v
OUTER APPLY (
    SELECT TOP 1 p.*, " + PreRegUnitExpr + @" AS Unitcode
    FROM tblPreRegistration p
    " + PreRegUnitSql + @"
    WHERE p.UhidNo = v.Uhid ORDER BY p.Id DESC) p
WHERE (@search='' OR v.Uhid LIKE '%' + @search + '%' OR p.Name LIKE '%' + @search + '%')
  AND (@status='' OR ISNULL(v.ApproveReject,'Pending')=@status)
  AND (@unitCode IS NULL OR @unitCode = '' OR p.Unitcode = @unitCode)
ORDER BY v.Id DESC", new { search, status, unitCode });
	}

	public Task SetPreRegVerificationStatusAsync(int id, string status, string user)
	{
		return _db.ExecuteAsync("UPDATE tblPreRegistrationVerification\nSET ApproveReject=@status, UpdateDate=GETDATE(), CreatedBy=@user\nWHERE Id=@id", new { id, status, user });
	}

	public async Task<List<Row>> ListRegistrationCasesAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT r.RecipientId, r.CaseId, r.Name AS RecipientName, r.UHID AS RecipientUhid,\n       r.Gender, r.BloodGroup, r.DateOfBirth, r.MobileNo, r.CreateDate, r.Unitcode,\n       r.TransplantDate, r.AppointmentDate,\n       d.DonorId, d.Name AS DonorName, d.UHID AS DonorUhid, d.BodyPart, d.Relationship,\n       (SELECT COUNT(*) FROM tblBodyPartRecipientDonor bp WHERE bp.RecipientId=r.RecipientId) AS BodyParts\nFROM tblRecipient r\nOUTER APPLY (SELECT TOP 1 * FROM tblDonor d WHERE d.RecipientId=r.RecipientId ORDER BY d.DonorId DESC) d\nWHERE (@search='' OR r.Name LIKE '%' + @search + '%' OR r.CaseId LIKE '%' + @search + '%'\n       OR r.UHID LIKE '%' + @search + '%')\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY r.RecipientId DESC", new { search, unitCode });
	}

	public Task<List<Row>> RegistrationUnitsAsync()
		=> _db.QueryRowsAsync("SELECT U_Code AS Code, U_Name AS Name FROM Unit_Master ORDER BY U_Name");

	public Task<List<Row>> RegistrationBodyPartsAsync()
		=> _db.QueryRowsAsync("SELECT BodyPartId, BodyPart FROM tblBodyPart ORDER BY BodyPart");

	public Task<List<Row>> RegistrationDoctorsAsync(bool consultant)
		=> _db.QueryRowsAsync(consultant
			? "SELECT DoctorId AS Id, Name FROM tblDoctor WHERE DoctorType IN ('Consultant','Senior Consulatnt') ORDER BY Name"
			: "SELECT DoctorId AS Id, Name FROM tblDoctor WHERE DoctorType IN ('Physician','Surgeon') ORDER BY Name");

	public Task<Row?> GetRegistrationCaseForEditAsync(string caseId, string? unitCode = null)
		=> _db.QueryFirstRowAsync("SELECT TOP 1 * FROM tblRecipient WHERE (LTRIM(RTRIM(CaseId))=@search OR LTRIM(RTRIM(UHID))=@search) AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode) ORDER BY RecipientId DESC", new { search = (caseId ?? string.Empty).Trim(), unitCode });

	public Task<List<Row>> RegistrationCaseOptionsAsync(string? unitCode = null)
		=> _db.QueryRowsAsync("SELECT CaseId, LTRIM(RTRIM(UHID)) AS UhidNo, Name FROM tblRecipient WHERE ISNULL(LTRIM(RTRIM(CaseId)),'')<>'' AND ISNULL(LTRIM(RTRIM(UHID)),'')<>'' AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode) ORDER BY RecipientId DESC", new { unitCode });

	public Task<List<Row>> GetRegistrationDonorsForEditAsync(string caseId)
		=> _db.QueryRowsAsync(@"SELECT d.DonorId, d.Name, d.UHID, d.Gender, d.DateOfBirth, d.BloodGroup,
       d.Relationship, d.RelationshipName, d.FatherName, d.BodyPart, d.MobileNo, d.ResidentialPhoneNo,
       d.EmailId, d.AdharNo, d.PanNo, d.DrivingLicienceNo, d.ElectionCardNo, d.PassportNo,
       d.Address, d.Nationality, d.State, d.Pincode, d.CorrespondanceAddress, d.CorrespondanceCountry,
       d.CorrespondanceState, d.CorrespondancePincode, d.LanguageKnown, d.ReasonToDonate, d.Status
FROM tblDonor d WHERE LTRIM(RTRIM(d.CaseId))=@caseId ORDER BY d.DonorId", new { caseId = (caseId ?? string.Empty).Trim() });

	public Task<List<Row>> GetRegistrationBodyPartIdsForEditAsync(string caseId)
		=> _db.QueryRowsAsync("SELECT DISTINCT BodyPartId FROM tblBodyPartRecipientDonor WHERE LTRIM(RTRIM(CaseId))=@caseId", new { caseId = (caseId ?? string.Empty).Trim() });

	public async Task<int> UpdateRegistrationRecipientAsync(string caseId, string uhid, string name, string guardian,
		string fatherName, string gender, DateTime dateOfBirth, string bloodGroup, string relationship,
		string mobileNo, string residentialPhone, string aadhaar, string pan, string drivingLicence,
		string electionCard, string passport, string email, string address, string nationality, string state,
		string pincode, string correspondenceAddress, string correspondenceCountry, string correspondenceState,
		string correspondencePincode, string company, string designation, string firstYear, string incomeFirstYear,
		string secondYear, string incomeSecondYear, string thirdYear, string incomeThirdYear, string languageKnown,
		string consultant, string physician, string remarks, string disease, string kinReason, string unitCode, string updatedBy)
	{
		return await _db.ExecuteAsync(@"UPDATE tblRecipient SET
    Name=@name, RelationshipName=@guardian, FatherName=@fatherName, Gender=@gender, DateOfBirth=@dateOfBirth,
    BloodGroup=@bloodGroup, Relationship=@relationship, MobileNo=@mobileNo, ResidentialPhoneNo=@residentialPhone,
    AdharNo=@aadhaar, PanNo=@pan, DrivingLicienceNo=@drivingLicence, ElectionCardNo=@electionCard, PassportNo=@passport,
    EmailId=@email, Address=@address, Nationality=@nationality, State=@state, Pincode=@pincode,
    CorrespondanceAddress=@correspondenceAddress, CorrespondanceCountry=@correspondenceCountry,
    CorrespondanceState=@correspondenceState, CorrespondancePincode=@correspondencePincode,
    Company=@company, Designation=@designation, FirstYear=@firstYear, IncomeFirstYear=@incomeFirstYear,
    SecondYear=@secondYear, IncomeSecondYear=@incomeSecondYear, ThirdYear=@thirdYear, IncomeThirdYear=@incomeThirdYear,
    LanguageKnown=@languageKnown, ConsultantName=@consultant, PhysicianName=@physician, Ramarks=@remarks,
    Unitcode=@unitCode, SufferingFromDisease=@disease, KinReason=@kinReason, UpdatedBy=@updatedBy, UpdateDate=GETDATE()
WHERE CaseId=@caseId AND UHID=@uhid", new
		{
			caseId, uhid, name, guardian, fatherName, gender, dateOfBirth, bloodGroup, relationship,
			mobileNo, residentialPhone, aadhaar, pan, drivingLicence, electionCard, passport, email, address,
			nationality, state, pincode, correspondenceAddress, correspondenceCountry, correspondenceState,
			correspondencePincode, company, designation, firstYear, incomeFirstYear, secondYear, incomeSecondYear,
			thirdYear, incomeThirdYear, languageKnown, consultant, physician, remarks, disease, kinReason, unitCode, updatedBy
		});
	}

	public async Task<bool> RegistrationRecipientExistsAsync(string uhid)
	{
		var count = await _db.ScalarAsync("SELECT COUNT(*) FROM tblRecipient WHERE LTRIM(RTRIM(UHID))=@uhid", new { uhid = (uhid ?? string.Empty).Trim() });
		return Convert.ToInt32(count ?? 0) > 0;
	}

	public async Task<bool> RegistrationDonorExistsAsync(string uhid)
	{
		if (string.IsNullOrWhiteSpace(uhid)) return false;
		var count = await _db.ScalarAsync("SELECT COUNT(*) FROM tblDonor WHERE LTRIM(RTRIM(UHID))=@uhid", new { uhid = uhid.Trim() });
		return Convert.ToInt32(count ?? 0) > 0;
	}

	public async Task<string> CreateRegistrationCaseAsync(
		string name, string guardian, string fatherName, string gender, DateTime dateOfBirth,
		string bloodGroup, string relationshipWithDonor, string uhid, string mobileNo,
		string residentialPhone, string aadhaar, string pan, string drivingLicence,
		string electionCard, string passport, string email, string address, string nationality,
		string state, string pincode, string correspondenceAddress, string correspondenceCountry,
		string correspondenceState, string correspondencePincode, string company, string designation,
		string firstYear, string incomeFirstYear, string secondYear, string incomeSecondYear,
		string thirdYear, string incomeThirdYear, string languageKnown, string createdBy,
		string consultant, string physician, string remarks, string disease, string unitCode,
		string reason, IReadOnlyList<RegistrationDonorInput> donors, IReadOnlyList<RegistrationKinInput> nextOfKin)
	{
		var donorTable = new DataTable();
		donorTable.Columns.Add("DonorId", typeof(int));
		donorTable.Columns.Add("Name", typeof(string));
		donorTable.Columns.Add("RelationshipName", typeof(string));
		donorTable.Columns.Add("FatherName", typeof(string));
		donorTable.Columns.Add("Gender", typeof(string));
		donorTable.Columns.Add("DateOfBirth", typeof(DateTime));
		donorTable.Columns.Add("BloodGroup", typeof(string));
		donorTable.Columns.Add("UHID", typeof(string));
		donorTable.Columns.Add("Relationship", typeof(string));
		donorTable.Columns.Add("BodyPartInt", typeof(int));
		donorTable.Columns.Add("BodyPartStr", typeof(string));
		donorTable.Columns.Add("AdharNo", typeof(string));
		donorTable.Columns.Add("MobileNo", typeof(string));
		donorTable.Columns.Add("ResidentialPhoneNo", typeof(string));
		donorTable.Columns.Add("ElectionCardNo", typeof(string));
		donorTable.Columns.Add("PanNo", typeof(string));
		donorTable.Columns.Add("DrivingLicienceNo", typeof(string));
		donorTable.Columns.Add("PassportNo", typeof(string));
		donorTable.Columns.Add("EmailId", typeof(string));
		donorTable.Columns.Add("Address", typeof(string));
		donorTable.Columns.Add("Nationality", typeof(string));
		donorTable.Columns.Add("State", typeof(string));
		donorTable.Columns.Add("Pincode", typeof(string));
		donorTable.Columns.Add("CreatedBy", typeof(string));
		donorTable.Columns.Add("CorrespondanceAddress", typeof(string));
		donorTable.Columns.Add("CorrespondanceCountry", typeof(string));
		donorTable.Columns.Add("CorrespondanceState", typeof(string));
		donorTable.Columns.Add("CorrespondancePincode", typeof(string));
		donorTable.Columns.Add("Company", typeof(string));
		donorTable.Columns.Add("Designation", typeof(string));
		donorTable.Columns.Add("FirstYear", typeof(string));
		donorTable.Columns.Add("IncomeFirstYear", typeof(string));
		donorTable.Columns.Add("SecondYear", typeof(string));
		donorTable.Columns.Add("IncomeSecondYear", typeof(string));
		donorTable.Columns.Add("ThirdYear", typeof(string));
		donorTable.Columns.Add("IncomeThirdYear", typeof(string));
		donorTable.Columns.Add("LanguageKnown", typeof(string));
		donorTable.Columns.Add("ReasonToDonate", typeof(string));
		donorTable.Columns.Add("Status", typeof(bool));
		foreach (var d in donors)
			donorTable.Rows.Add(0, d.Name, d.RelationshipName, d.FatherName, d.Gender, (object?)d.DateOfBirth ?? DBNull.Value,
				d.BloodGroup, d.Uhid, d.Relationship, d.BodyPartId, d.BodyPart, d.Aadhaar, d.MobileNo, d.ResidentialPhone,
				d.ElectionCard, d.Pan, d.DrivingLicence, d.Passport, d.Email, d.Address, d.Nationality, d.State, d.Pincode,
				createdBy, d.CorrespondenceAddress, d.CorrespondenceCountry, d.CorrespondenceState, d.CorrespondencePincode,
				d.Company, d.Designation, d.FirstYear, d.IncomeFirstYear, d.SecondYear, d.IncomeSecondYear,
				d.ThirdYear, d.IncomeThirdYear, d.LanguageKnown, d.ReasonToDonate, true);

		var kinTable = new DataTable();
		kinTable.Columns.Add("UHID", typeof(string));
		kinTable.Columns.Add("NextOfKinId", typeof(int));
		kinTable.Columns.Add("Name", typeof(string));
		kinTable.Columns.Add("Relationship", typeof(string));
		kinTable.Columns.Add("AdharNo", typeof(string));
		kinTable.Columns.Add("MobileNo", typeof(string));
		kinTable.Columns.Add("ResidentialPhoneNo", typeof(string));
		kinTable.Columns.Add("ElectionCarNo", typeof(string));
		kinTable.Columns.Add("PanNo", typeof(string));
		kinTable.Columns.Add("DrivingLicienceNo", typeof(string));
		kinTable.Columns.Add("PassportNo", typeof(string));
		kinTable.Columns.Add("EmailId", typeof(string));
		kinTable.Columns.Add("Address", typeof(string));
		kinTable.Columns.Add("Nationality", typeof(string));
		kinTable.Columns.Add("State", typeof(string));
		kinTable.Columns.Add("Pincode", typeof(string));
		foreach (var k in nextOfKin)
			kinTable.Rows.Add(k.Uhid, 0, k.Name, k.Relationship, k.Aadhaar, k.MobileNo, k.ResidentialPhone,
				k.ElectionCard, k.Pan, k.DrivingLicence, k.Passport, k.Email, k.Address, k.Nationality, k.State, k.Pincode);

		var args = new DynamicParameters();
		args.Add("NameR", name); args.Add("GuardianR", guardian); args.Add("FatherNameR", fatherName);
		args.Add("GenderR", gender); args.Add("DateOfBirthR", dateOfBirth); args.Add("BloodGroupR", bloodGroup);
		args.Add("RelationshipWithDonorR", relationshipWithDonor); args.Add("UHIDR", uhid); args.Add("MobileNoR", mobileNo);
		args.Add("ResidentialPhoneNoR", residentialPhone); args.Add("AdharNoR", aadhaar); args.Add("PanNoR", pan);
		args.Add("DrivingLicienceNoR", drivingLicence); args.Add("ElectionCardNoR", electionCard); args.Add("PassportNoR", passport);
		args.Add("EmailIdR", email); args.Add("AddressR", address); args.Add("NationalityR", nationality); args.Add("StateR", state);
		args.Add("PincodeR", pincode); args.Add("CorrespondanceAddressR", correspondenceAddress);
		args.Add("CorrespondanceCountryR", correspondenceCountry); args.Add("CorrespondanceStateR", correspondenceState);
		args.Add("CorrespondancePincodeR", correspondencePincode); args.Add("CompanyR", company); args.Add("DesignationR", designation);
		args.Add("FirstYearR", firstYear); args.Add("IncomeFirstYearR", incomeFirstYear); args.Add("SecondYearR", secondYear);
		args.Add("IncomeSecondYearR", incomeSecondYear); args.Add("ThirdYearR", thirdYear); args.Add("IncomeThirdYearR", incomeThirdYear);
		args.Add("LanguageKnownR", languageKnown); args.Add("CreatedBy", createdBy); args.Add("ConsultantNameR", consultant);
		args.Add("PhysicianNameR", physician); args.Add("RamarksR", remarks); args.Add("SufferingFromDiseaseR", disease);
		args.Add("tblDonor", donorTable.AsTableValuedParameter("dbo.typeDonor"));
		args.Add("tblNextOfKin", kinTable.AsTableValuedParameter("dbo.typeNextOfKin"));
		args.Add("Unitcode", unitCode); args.Add("Reason", reason);
		var result = await _db.ScalarAsync("spInsertRecipientDonor", args, CommandType.StoredProcedure);
		return Convert.ToString(result)?.Trim() ?? string.Empty;
	}

	public async Task<Row?> GetCaseAsync(int recipientId)
	{
		return await _db.QueryFirstRowAsync("SELECT r.*, d.*\nFROM tblRecipient r\nOUTER APPLY (SELECT TOP 1 * FROM tblDonor d WHERE d.RecipientId=r.RecipientId ORDER BY d.DonorId DESC) d\nWHERE r.RecipientId=@recipientId", new { recipientId });
	}

	public async Task<List<Row>> GetCaseBodyPartsAsync(int recipientId)
	{
		return await _db.QueryRowsAsync("SELECT bp.Id, b.BodyPart, bp.CreatedDate\nFROM tblBodyPartRecipientDonor bp\nLEFT JOIN tblBodyPart b ON b.BodyPartId=bp.BodyPartId\nWHERE bp.RecipientId=@recipientId\nORDER BY bp.Id", new { recipientId });
	}

	public async Task<List<Row>> GetCaseNextOfKinAsync(string? caseId)
	{
		return await _db.QueryRowsAsync("SELECT NextOfKinId, CaseId, UHID, Name, Relationship, AdharNo, MobileNo,\n       ResidentialPhoneNo, ElectionCarNo, PanNo, DrivingLicienceNo, PassportNo, EmailId, Address,\n       Nationality, State, Pincode\nFROM tblNextOfKin WHERE CaseId=@caseId ORDER BY NextOfKinId", new { caseId });
	}

	public async Task<List<Row>> ListAuthorisationsAsync(string search = "", string status = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT a.Id, a.CaseId, a.Uhid, ISNULL(a.ApproveReject,'Pending') AS ApproveReject,\n       a.CreateDate, a.UpdateDate, a.CreatedBy,\n       ISNULL(r.Name,'') AS RecipientName, ISNULL(r.Gender,'') AS Gender,\n       ISNULL(r.BloodGroup,'') AS BloodGroup,\n       (SELECT TOP 1 d.Name FROM tblDonor d WHERE TRY_CAST(d.CaseId AS int)=a.CaseId) AS DonorName\nFROM tblAuthorisation a\nLEFT JOIN tblRecipient r ON TRY_CAST(r.CaseId AS int)=a.CaseId\nWHERE (@search='' OR a.Uhid LIKE '%' + @search + '%' OR r.Name LIKE '%' + @search + '%'\n       OR CAST(a.CaseId AS varchar(30)) LIKE '%' + @search + '%')\n  AND (@status='' OR ISNULL(a.ApproveReject,'Pending')=@status)\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY a.Id DESC", new { search, status, unitCode });
	}

	public Task SetAuthorisationStatusAsync(int id, string status, string user)
	{
		return _db.ExecuteAsync("UPDATE tblAuthorisation SET ApproveReject=@status, UpdateDate=GETDATE(), CreatedBy=@user WHERE Id=@id", new { id, status, user });
	}

	public Task<List<Row>> SearchAuthorisationUhidSuggestionsAsync(string prefix, int take = 8, string? unitCode = null)
	{
		prefix = (prefix ?? "").Trim();
		if (prefix.Length < 2) return Task.FromResult(new List<Row>());

		return _db.QueryRowsAsync(@"SELECT TOP (@take)
    LTRIM(RTRIM(a.Uhid)) AS UhidNo,
    MAX(ISNULL(r.Name, '')) AS Name,
    MAX(CAST(a.CaseId AS varchar(30))) AS CaseId
FROM tblAuthorisation a
LEFT JOIN tblRecipient r ON TRY_CAST(r.CaseId AS int) = a.CaseId
WHERE ISNULL(LTRIM(RTRIM(a.Uhid)), '') <> ''
  AND LTRIM(RTRIM(a.Uhid)) LIKE '%' + @prefix + '%'
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
GROUP BY LTRIM(RTRIM(a.Uhid))
ORDER BY CASE WHEN LTRIM(RTRIM(a.Uhid)) LIKE @prefix + '%' THEN 0 ELSE 1 END, MAX(a.Id) DESC",
			new { take, prefix, unitCode });
	}

	// ---- Authorisation page (legacy Admin/Authorization.aspx) ----

	public Task<List<Row>> ListOpenCasesAsync(int take = 5000, string? unitCode = null)
	{
		// Legacy ddlCaseId: every open case with its recipient/donor UHIDs.
		return _db.QueryRowsAsync(@"SELECT TOP (@take) r.CaseId,
    LTRIM(RTRIM(r.UHID)) + ISNULL(' , ' + (SELECT TOP 1 LTRIM(RTRIM(d.UHID)) FROM tblDonor d WHERE d.CaseId = r.CaseId), '') AS UhidNo,
    r.Name
FROM tblRecipient r
WHERE UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
ORDER BY TRY_CAST(r.CaseId AS int) DESC", new { take, unitCode });
	}

	public Task<List<Row>> SearchOpenCaseSuggestionsAsync(string prefix, int take = 8, string? unitCode = null)
	{
		prefix = (prefix ?? "").Trim();
		if (prefix.Length < 2) return Task.FromResult(new List<Row>());

		// Mirrors USP_GetOpenCases: open cases with their recipient/donor UHIDs so the
		// operator can type either the case number or any UHID in the case.
		// Searches tblRecipient/tblDonor directly: the legacy GetFingerId view is a heap
		// scan and took longer than the 30 second command timeout on this database.
		return _db.QueryRowsAsync(@"WITH matches AS (
    SELECT r.CaseId, r.Name
    FROM tblRecipient r
    WHERE UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
      AND (CAST(r.CaseId AS varchar(30)) LIKE @prefix + '%' OR r.UHID LIKE @prefix + '%')
    UNION
    SELECT r.CaseId, r.Name
    FROM tblDonor d
    JOIN tblRecipient r ON r.CaseId = d.CaseId
    WHERE UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
      AND d.UHID LIKE @prefix + '%'
)
SELECT TOP (@take) m.CaseId,
    LTRIM(RTRIM(r.UHID)) + ISNULL(' , ' + (SELECT TOP 1 LTRIM(RTRIM(d2.UHID)) FROM tblDonor d2 WHERE d2.CaseId = m.CaseId), '') AS UhidNo,
    m.Name
FROM matches m
JOIN tblRecipient r ON r.CaseId = m.CaseId
ORDER BY TRY_CAST(m.CaseId AS int) DESC", new { take, prefix, unitCode });
	}

	public Task<Row?> FindOpenCaseAsync(string value, string? unitCode = null)
	{
		value = (value ?? "").Trim();
		if (string.IsNullOrWhiteSpace(value)) return Task.FromResult<Row?>(null);

		// Separate indexed lookups; a single OR across case/UHID columns made SQL Server
		// scan and took several seconds.
		return _db.QueryFirstRowAsync(@"SELECT TOP 1 x.CaseId, x.Name
FROM (
    SELECT r.CaseId, r.Name, 0 AS MatchOrder
    FROM tblRecipient r
    WHERE CAST(r.CaseId AS varchar(30)) = @value
      AND UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
    UNION ALL
    SELECT r.CaseId, r.Name, 1
    FROM tblRecipient r
    WHERE r.UHID = @value
      AND UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
    UNION ALL
    SELECT r.CaseId, r.Name, 2
    FROM tblDonor d
    JOIN tblRecipient r ON r.CaseId = d.CaseId
    WHERE d.UHID = @value
      AND UPPER(LTRIM(RTRIM(ISNULL(r.CaseStatus, '')))) = 'OPEN'
      AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
) x
ORDER BY x.MatchOrder", new { value, unitCode });
	}

	public Task<List<Row>> GetAuthorisationTransplantsAsync(string caseId)
	{
		return _db.QueryRowsAsync("POPULATE_RECIPIENT_DONOR_TRANSPLANT",
			new { CASEID = caseId }, CommandType.StoredProcedure);
	}

	public async Task<List<List<Row>>> GetAuthorisationDetailsAsync(string caseId, int donorId)
	{
		var dbName = AdmsDatabaseName();
		if (string.IsNullOrWhiteSpace(dbName))
			throw new InvalidOperationException("The EasyWDMS database is not configured.");

		await using var conn = await _db.OpenAsync();
		using var multi = await conn.QueryMultipleAsync(new CommandDefinition(
			"spGetRecipientDonorDetailsByCaseIdWDMS",
			new { CaseId = caseId, DonorId = donorId, IClockDb = dbName },
			commandType: CommandType.StoredProcedure, commandTimeout: 30));

		var sets = new List<List<Row>>();
		while (!multi.IsConsumed)
		{
			var items = await multi.ReadAsync();
			var list = new List<Row>();
			foreach (var item in items)
			{
				var row = new Row();
				if (item is IDictionary<string, object> dict)
				{
					foreach (var kv in dict)
						row[kv.Key] = kv.Value is DBNull ? null : kv.Value;
				}
				list.Add(row);
			}
			sets.Add(list);
		}
		return sets;
	}

	public async Task<List<string>> GetAuthorisationVerifiedTypesAsync(string caseId, int donorId)
	{
		// Port of the legacy SetStatus query: which of the selected recipient/donor pair
		// already has an approved authorisation row.
		var rows = await _db.QueryRowsAsync(@"SELECT DISTINCT fin.Type
FROM tblFingerId fin
JOIN tblAuthorisation auth ON fin.CaseId = auth.CaseId
WHERE auth.CaseId = @caseId AND auth.ApproveReject = 'Approved'
  AND fin.Type = 'Recipient' AND fin.UhidNo = auth.Uhid
  AND fin.RecipientDonorKinId = auth.RecipientId
  AND fin.RecipientDonorKinId = (SELECT TOP 1 RecipientDonorKinId FROM tblFingerId WHERE CaseId = @caseId AND Type = 'Recipient')
UNION
SELECT DISTINCT fin.Type
FROM tblFingerId fin
JOIN tblAuthorisation auth ON fin.CaseId = auth.CaseId
WHERE auth.CaseId = @caseId AND auth.ApproveReject = 'Approved'
  AND fin.Type = 'Donor'
  AND fin.RecipientDonorKinId = auth.DonorId
  AND fin.RecipientDonorKinId = @donorId", new { caseId, donorId });

		return rows.Select(r => r.S("Type")).Where(t => t.Length > 0).ToList();
	}

	public async Task<long> GetAuthorisationValidPunchCountAsync(string caseId, string type)
	{
		var result = await _db.ScalarAsync("USP_ValidPunches",
			new { Process = "AUTH", Type = type, CaseId = caseId, Fingerid = 0 },
			CommandType.StoredProcedure);
		return long.TryParse(Convert.ToString(result), out var count) ? count : 0;
	}

	public async Task<int> CheckAuthorisationFingerPunchAsync(string fingerId, string sinceDateTime)
	{
		var dbName = AdmsDatabaseName();
		if (string.IsNullOrWhiteSpace(dbName))
			throw new InvalidOperationException("The EasyWDMS database is not configured.");

		var result = await _db.ScalarAsync("usp_FingerVerificationWDMS",
			new { FingerId = fingerId, CurrentDateTime = sinceDateTime, dbAdms = dbName, Type = "AUTH" },
			CommandType.StoredProcedure);
		return int.TryParse(Convert.ToString(result), out var code) ? code : 2;
	}

	public async Task<DateTime?> GetDatabaseDateTimeAsync()
	{
		var result = await _db.ScalarAsync("SELECT GETDATE()");
		return DateTime.TryParse(Convert.ToString(result), out var dt) ? dt : null;
	}

	public Task InsertAuthorisationDetailsAsync(string caseId, string recipientDonor, int donorId, string user, string clientIp)
	{
		return _db.ExecuteAsync("InsertAuthorisationDetailsAfterFingerVefication",
			new
			{
				CaseId = int.TryParse(caseId, out var id) ? id : 0,
				RecipientDonor = recipientDonor,
				DonorId = donorId,
				CreatedBy = user,
				ClientIp = clientIp,
				ApproveReject = "Approved"
			}, CommandType.StoredProcedure);
	}

	public Task LogAuthorisationDecisionAsync(string caseId, int donorId, string user, string clientIp)
	{
		return _db.ExecuteAsync(@"INSERT INTO activity_log (Trn_Date, Mod_Name, Usr_Name, SysName, CASEID, Misc2)
VALUES (GETDATE(), 'Authorisation', @user, @clientIp, @caseId, @donorId)", new { user, clientIp, caseId, donorId });
	}

	// ---- Check List Verification page (legacy Admin/FillVerificationForm.aspx) ----

	public Task<Row?> GetChecklistFormDataAsync(string caseId, string formName, int donorId)
	{
		// Returns the saved answers (FormName, *); null when the form was never filled.
		return _db.QueryFirstRowAsync("spGetFilledFormDataByUhidNumberAndFormName",
			new { CaseId = caseId, formName, donorId }, CommandType.StoredProcedure);
	}

	public Task<Row?> GetFilledChecklistFormAsync(string caseId, int donorId)
	{
		// Legacy CheckFormFilledForAnyRecipient: which of the seven forms is already filled.
		return _db.QueryFirstRowAsync("spCheckFormFilledForAnyRecipient",
			new { CaseId = caseId, donorId }, CommandType.StoredProcedure);
	}

	public async Task SaveChecklistFormAsync(ChecklistForm form, IDictionary<string, int> values,
		string caseId, string donorUhid, int donorId, string? reason, string user)
	{
		var parameters = new DynamicParameters();
		foreach (var item in form.Items)
			parameters.Add("@" + item.Column, values.TryGetValue(item.Column, out var value) ? value : -1, DbType.Int32);

		if (!string.IsNullOrWhiteSpace(form.DocumentsColumn))
			parameters.Add("@" + form.DocumentsColumn, null, DbType.String);

		parameters.Add("@CaseId", caseId);
		parameters.Add("@UHID", donorUhid);
		parameters.Add("@donorId", donorId);
		parameters.Add("@ApproveRejectReason", string.IsNullOrWhiteSpace(reason) ? null : reason);
		parameters.Add("@CreatedBy", user);

		await _db.ExecuteAsync(form.SaveProcedure, parameters, CommandType.StoredProcedure);
	}

	public async Task<string> SetChecklistFormStatusAsync(string caseId, int donorId, string approveRejected)
	{
		// spApproveRejectFormVerification updates tblDonor.FormVerificationStatus and returns a message.
		var result = await _db.ScalarAsync("spApproveRejectFormVerification",
			new { CaseId = caseId, DonorId = donorId, ApproveRejected = approveRejected }, CommandType.StoredProcedure);
		return Convert.ToString(result) ?? string.Empty;
	}

	public async Task<bool> IsDocStageVerifiedAsync(string caseId, string uhid)
	{
		// Legacy Authorisation.isVerified(uhid, caseId, "DOC").
		var result = await _db.ScalarAsync(@"SELECT COUNT(*) FROM tblAuthorisationstage
WHERE CaseId=@caseId AND Uhid=@uhid AND Stage='DOC' AND ApproveReject='Approved'", new { caseId, uhid });
		return Convert.ToInt32(result ?? 0) > 0;
	}

	public async Task<int> CheckDocFingerPunchAsync(string fingerId, string? sinceDateTime)
	{
		var dbName = AdmsDatabaseName();
		if (string.IsNullOrWhiteSpace(dbName))
			throw new InvalidOperationException("The EasyWDMS database is not configured.");

		// Legacy passes Type "DOC", i.e. ActiveNodes.Mode must be 'DOC'. This site's
		// documents/checklist device is registered with Mode 'LABT' (node
		// 'Checklist-verification'), so 'DOC' always returns 2 (no punch) even
		// after a real punch. Prefer 'DOC' when such a node is active; otherwise
		// use the mode set on an active node ('LABT' here), falling back to 'DOC'.
		var modeResult = await _db.ScalarAsync(
			"SELECT CASE WHEN EXISTS (SELECT 1 FROM ActiveNodes WHERE NStatus='1' AND LTRIM(RTRIM(ISNULL(Mode,'')))='DOC') THEN 'DOC' " +
			"ELSE (SELECT TOP 1 LTRIM(RTRIM(Mode)) FROM ActiveNodes WHERE NStatus='1' AND ISNULL(LTRIM(RTRIM(ISNULL(Mode,''))), '')<>'' ORDER BY NodeID) END");
		var mode = Convert.ToString(modeResult ?? string.Empty)?.Trim();
		if (string.IsNullOrWhiteSpace(mode)) mode = "DOC";

		var result = await _db.ScalarAsync("usp_FingerVerificationWDMS",
			new { FingerId = fingerId, CurrentDateTime = sinceDateTime, dbAdms = dbName, Type = mode },
			CommandType.StoredProcedure);
		return int.TryParse(Convert.ToString(result), out var code) ? code : 2;
	}

	public Task InsertDocAuthorisationDetailsAsync(string caseId, string recipientDonor, int donorId, string user, string clientIp)
	{
		return _db.ExecuteAsync("InsertAuthorisationDetailsAfterStageVefication",
			new
			{
				CaseId = int.TryParse(caseId, out var id) ? id : 0,
				RecipientDonor = recipientDonor,
				DonorId = donorId,
				CreatedBy = user,
				ClientIp = clientIp,
				ApproveReject = "Approved",
				Stage = "DOC"
			}, CommandType.StoredProcedure);
	}

	// ---- OT Verification page (legacy Admin/OTVerification.aspx) ----

	public async Task<int> CheckOtFingerPunchAsync(string fingerId, string? sinceDateTime)
	{
		// Legacy VerifyFingerPrintTransaction / btnVerifyFinger_Click: 1 punched, 0 not this
		// person, 2 no punch at all. A null date means "any punch ever on an OT reader".
		var dbName = AdmsDatabaseName();
		if (string.IsNullOrWhiteSpace(dbName))
			throw new InvalidOperationException("The EasyWDMS database is not configured.");

		var result = await _db.ScalarAsync("usp_FingerVerificationWDMS",
			new { FingerId = fingerId, CurrentDateTime = sinceDateTime, dbAdms = dbName, Type = "OT" },
			CommandType.StoredProcedure);
		return int.TryParse(Convert.ToString(result), out var code) ? code : 2;
	}

	public Task InsertOtTransplantDateAsync(string caseId, int donorId)
	{
		return _db.ExecuteAsync("EXEC dbo.sp_InsertTransplantDate @p0, @p1", new { p0 = caseId, p1 = donorId });
	}

	public Task LogOtVerificationAsync(string caseId, int donorId, string user, string clientIp)
	{
		// Legacy btnPrint_Click logs the module name with its original spelling.
		return _db.ExecuteAsync(@"INSERT INTO activity_log (Trn_Date, Mod_Name, Usr_Name, SysName, CASEID, misc2)
VALUES (GETDATE(), 'OT_Verifiation', @user, @clientIp, @caseId, @donorId)", new { user, clientIp, caseId, donorId });
	}

	public Task<List<Row>> GetAuthorisationMailRowsAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("usp_GetMailContentAuthorisation",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public async Task<bool> TrySendAuthorisationMailAsync(string subject, string htmlBody, string caseId)
	{
		// Mail is optional in the Blazor build. Legacy used the Web.config SMTP keys;
		// when they are not configured the decision is still recorded and the UI
		// reports that no notification was sent.
		var host = _config["Smtp:Host"];
		if (string.IsNullOrWhiteSpace(host)) return false;

		var from = _config["Smtp:From"];
		var to = _config["Smtp:To"];
		if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to)) return false;

		using var message = new System.Net.Mail.MailMessage(from, to)
		{
			Subject = subject,
			Body = htmlBody,
			IsBodyHtml = true
		};
		using var client = new System.Net.Mail.SmtpClient(host)
		{
			Port = int.TryParse(_config["Smtp:Port"], out var port) ? port : 25
		};
		var smtpUser = _config["Smtp:User"];
		if (!string.IsNullOrWhiteSpace(smtpUser))
			client.Credentials = new System.Net.NetworkCredential(smtpUser, _config["Smtp:Password"]);
		if (bool.TryParse(_config["Smtp:EnableSsl"], out var ssl)) client.EnableSsl = ssl;

		await client.SendMailAsync(message);
		return true;
	}

	public async Task<List<Row>> ListCounsellingAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT c.CounsellingId, c.CounsellorName, c.CounsellingDate, c.UhidNo, c.CreatDate, c.UpdateDate,\n       c.CreatedBy, c.RecipientId, c.DonorId,\n       ISNULL(r.Name,'') AS RecipientName, ISNULL(r.BloodGroup,'') AS BloodGroup,\n       ISNULL(d.Name,'') AS DonorName, ISNULL(d.BodyPart,'') AS BodyPart,\n       (SELECT COUNT(*) FROM tblWitness w WHERE w.CounsellingId=c.CounsellingId) AS Witnesses\nFROM tblCounselling c\nLEFT JOIN tblRecipient r ON r.RecipientId=c.RecipientId\nLEFT JOIN tblDonor d ON d.DonorId=c.DonorId\nWHERE (@search='' OR c.UhidNo LIKE '%' + @search + '%' OR r.Name LIKE '%' + @search + '%'\n       OR c.CounsellorName LIKE '%' + @search + '%')\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY c.CounsellingId DESC", new { search, unitCode });
	}

	// ---- Counselling page (legacy Admin/ManageCounselling.aspx) ----

	public async Task<List<List<Row>>> GetCounsellingPeopleAsync(string caseId, int donorId)
	{
		// Legacy VerificationDetail.GetRecipientDonorDetailsByCaseId -> sp_GetRecipientDonorDetailsByCaseId.
		// This old procedure reads GetFingerId only, so the details show without a device database check.
		await using var conn = await _db.OpenAsync();
		using var multi = await conn.QueryMultipleAsync(new CommandDefinition(
			"sp_GetRecipientDonorDetailsByCaseId",
			new { CaseId = caseId, DonorId = donorId },
			commandType: CommandType.StoredProcedure, commandTimeout: 30));

		var sets = new List<List<Row>>();
		while (!multi.IsConsumed)
		{
			var items = await multi.ReadAsync();
			var list = new List<Row>();
			foreach (var item in items)
			{
				var row = new Row();
				if (item is IDictionary<string, object> dict)
				{
					foreach (var kv in dict)
						row[kv.Key] = kv.Value is DBNull ? null : kv.Value;
				}
				list.Add(row);
			}
			sets.Add(list);
		}
		return sets;
	}

	public async Task<CounsellingDetails?> GetCounsellingAsync(string caseId, int donorId)
	{
		// Legacy spGetCounsellingDetailsByUhidNumber: saved session and witnesses for this case and transplant.
		var head = await _db.QueryFirstRowAsync(
			"SELECT TOP 1 CounsellingId, CounsellorName, CounsellingDate FROM tblCounselling WHERE UhidNo=@caseId AND DonorId=@donorId ORDER BY CounsellingId DESC",
			new { caseId, donorId });
		if (head is null) return null;

		// Same filter as the legacy procedure: the witnesses of this counselling row only.
		var witnesses = await _db.QueryRowsAsync(
			"SELECT Name, Relationship, Mobile AS MobileNo, IdNo FROM tblWitness WHERE CounsellingId=@id AND DonorId=@donorId AND UhidNo=@caseId ORDER BY WitnessId",
			new { id = head.I("CounsellingId"), caseId, donorId });

		return new CounsellingDetails(head.S("CounsellorName"), head.D("CounsellingDate"), witnesses);
	}

	public async Task<int> SaveCounsellingAsync(string caseId, int donorId, string counsellorName, DateTime counsellingDate,
		IReadOnlyList<WitnessInput> witnesses, string user)
	{
		// Legacy Counselling.InsertCounsellingDetails -> spInsertCounsellingDetails with the typeWitness table type.
		var table = new DataTable();
		table.Columns.Add("Name", typeof(string));
		table.Columns.Add("Relationship", typeof(string));
		table.Columns.Add("MobileNo", typeof(string));
		table.Columns.Add("IdNo", typeof(string));
		foreach (var w in witnesses)
			table.Rows.Add(CutText(w.Name, 50), CutText(w.Relationship, 50), CutText(w.MobileNo, 10), CutText(w.IdNo, 50));

		await using var conn = await _db.OpenAsync();
		using var cmd = new SqlCommand("spInsertCounsellingDetails", conn)
		{
			CommandType = CommandType.StoredProcedure,
			CommandTimeout = 30
		};
		cmd.Parameters.Add("@CounsellorName", SqlDbType.VarChar, 50).Value = CutText(counsellorName, 50);
		cmd.Parameters.Add("@CounsellingDate", SqlDbType.Date).Value = counsellingDate.Date;
		cmd.Parameters.Add("@UhidNo", SqlDbType.VarChar, 50).Value = caseId;
		cmd.Parameters.Add("@CreatedBy", SqlDbType.VarChar, 10).Value = CutText(user, 10);
		cmd.Parameters.Add("@DonorId", SqlDbType.Int).Value = donorId;
		var tvp = cmd.Parameters.AddWithValue("@tblWitness", table);
		tvp.SqlDbType = SqlDbType.Structured;
		tvp.TypeName = "typeWitness";

		var result = await cmd.ExecuteScalarAsync();
		// The procedure rolls back on error and returns no id.
		return result is null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
	}

	private static string CutText(string? value, int max)
	{
		var text = (value ?? string.Empty).Trim();
		return text.Length <= max ? text : text[..max];
	}

	public async Task<bool> IsCounsellingStageVerifiedAsync(string caseId, string uhid)
	{
		// Legacy Authorisation.isVerified(uhid, caseId, "CON").
		var result = await _db.ScalarAsync(@"SELECT COUNT(*) FROM tblAuthorisationstage
WHERE CaseId=@caseId AND Uhid=@uhid AND Stage='CON' AND ApproveReject='Approved'", new { caseId, uhid });
		return Convert.ToInt32(result ?? 0) > 0;
	}

	public async Task<int> CheckCounsellingFingerPunchAsync(string fingerId, string? sinceDateTime)
	{
		var dbName = AdmsDatabaseName();
		if (string.IsNullOrWhiteSpace(dbName))
			throw new InvalidOperationException("The EasyWDMS database is not configured.");

		var result = await _db.ScalarAsync("usp_FingerVerificationWDMS",
			new { FingerId = fingerId, CurrentDateTime = sinceDateTime, dbAdms = dbName, Type = "CON" },
			CommandType.StoredProcedure);
		return int.TryParse(Convert.ToString(result), out var code) ? code : 2;
	}

	public Task InsertCounsellingAuthorisationDetailsAsync(string caseId, string recipientDonor, int donorId, string user, string clientIp)
	{
		return _db.ExecuteAsync("InsertAuthorisationDetailsAfterStageVefication",
			new
			{
				CaseId = int.TryParse(caseId, out var id) ? id : 0,
				RecipientDonor = recipientDonor,
				DonorId = donorId,
				CreatedBy = user,
				ClientIp = clientIp,
				ApproveReject = "Approved",
				Stage = "CON"
			}, CommandType.StoredProcedure);
	}

	public async Task<List<Row>> ListOtVerificationAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT r.RecipientId, r.CaseId, r.Name AS RecipientName, r.UHID, r.BloodGroup,\n       r.TransplantDate, r.CreateDate, r.Unitcode,\n       ISNULL(d.Name,'') AS DonorName, ISNULL(d.BodyPart,'') AS BodyPart,\n       d.TransplantDate AS DonorTransplantDate\nFROM tblRecipient r\nOUTER APPLY (SELECT TOP 1 * FROM tblDonor d WHERE d.RecipientId=r.RecipientId ORDER BY d.DonorId DESC) d\nWHERE r.TransplantDate IS NOT NULL\n  AND (@search='' OR r.Name LIKE '%' + @search + '%' OR r.CaseId LIKE '%' + @search + '%')\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY r.TransplantDate DESC", new { search, unitCode });
	}

	public async Task<List<Row>> ListChecklistAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync(@"SELECT v.Id, v.Uhid, ISNULL(v.ApproveReject,'Pending') AS ApproveReject, v.CreateDate,
       v.UpdateDate, v.CreatedBy,
       ISNULL(p.Name,'') AS PatientName, ISNULL(p.Type,'') AS Type,
       (SELECT COUNT(*) FROM tblUploadedDocuments u WHERE u.UhidNo=v.Uhid) AS UploadedDocs
FROM tblPreRegistrationVerification v
OUTER APPLY (
    SELECT TOP 1 p.*, " + PreRegUnitExpr + @" AS Unitcode
    FROM tblPreRegistration p
    " + PreRegUnitSql + @"
    WHERE p.UhidNo = v.Uhid ORDER BY p.Id DESC) p
WHERE (@search='' OR v.Uhid LIKE '%' + @search + '%' OR p.Name LIKE '%' + @search + '%')
  AND (@unitCode IS NULL OR @unitCode = '' OR p.Unitcode = @unitCode)
ORDER BY v.Id DESC", new { search, unitCode });
	}

	public async Task<List<Row>> ListUploadedDocumentsAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync(@"SELECT u.UploadedDocumentId, u.CaseId, u.UhidNo, u.DocumentType,
       ISNULL(dt.DocumentName,'') AS DocumentTypeName, u.DocumentName, u.DocumentNo,
       u.IssuingAuthority, u.PlaceOfIssue, u.DateOfIssue, u.RecipientOrDonor,
       u.DocumentPath, u.CreateDate, u.CreatedBy,
       r.Unitcode AS Unitcode
FROM tblUploadedDocuments u
LEFT JOIN tblDocumentTypes dt ON dt.DocumentId=u.DocumentType
OUTER APPLY (SELECT TOP 1 r.Unitcode FROM tblRecipient r
             WHERE CAST(r.CaseId AS varchar(30)) = CAST(u.CaseId AS varchar(30)) OR r.UHID = u.UhidNo
             ORDER BY CASE WHEN CAST(r.CaseId AS varchar(30)) = CAST(u.CaseId AS varchar(30)) THEN 0 ELSE 1 END) r
WHERE (@search='' OR u.CaseId LIKE '%' + @search + '%' OR u.UhidNo LIKE '%' + @search + '%'
       OR u.DocumentName LIKE '%' + @search + '%')
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
ORDER BY u.UploadedDocumentId DESC", new { search, unitCode });
	}

	public async Task AddUploadedDocumentAsync(string caseId, string uhid, int documentType, string documentName, string? documentNo, string? authority, string? place, DateTime? issued, string party, string user)
	{
		await _db.ExecuteAsync("INSERT INTO tblUploadedDocuments\n    (CaseId, UhidNo, DocumentType, DocumentName, DocumentNo, IssuingAuthority, PlaceOfIssue,\n     DateOfIssue, RecipientOrDonor, CreateDate, CreatedBy)\nVALUES\n    (@caseId, @uhid, @documentType, @documentName, @documentNo, @authority, @place,\n     @issued, @party, GETDATE(), @user)", new { caseId, uhid, documentType, documentName, documentNo, authority, place, issued, party, user });
	}

	// ---- Upload Documents page (legacy Masters/UploadDocument.aspx) ----

	public async Task<bool> CheckKinsExistsByCaseIdAsync(string caseId)
	{
		var result = await _db.ScalarAsync("sp_CheckKinsExistsByCaseId",
			new { CaseId = caseId }, CommandType.StoredProcedure);
		return result is not null && result != DBNull.Value && Convert.ToBoolean(result);
	}

	public Task<List<Row>> GetUploadedDocumentsDetailAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("sp_GetUploadedDocumentsDetail",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public Task<int> InsertUploadedDocumentDetailAsync(string caseId, int donorId, string recipientOrDonor,
		int documentType, string? documentNo, string? issuingAuthority, string? placeOfIssue,
		DateTime dateOfIssue, string documentName, string createdBy)
	{
		return _db.ExecuteAsync("sp_InsertDocumentDetails",
			new
			{
				CaseId = caseId,
				DonorId = donorId,
				RecipientOrDonor = recipientOrDonor,
				DocumentType = documentType,
				DocumentNo = documentNo,
				IssuingAuthority = issuingAuthority,
				PlaceOfIssue = placeOfIssue,
				DateOfIssue = dateOfIssue,
				DocumentName = documentName,
				CreatedBy = createdBy
			}, CommandType.StoredProcedure);
	}

	public Task SetBloodVerificationStatusAsync(int id, string status, string user)
	{
		return _db.ExecuteAsync("UPDATE tblBloodLabVerification SET ApproveReject=@status, UpdateDate=GETDATE(), CreatedBy=@user WHERE Id=@id", new { id, status, user });
	}

	public Task<List<Row>> ListDevicesAsync()
	{
		return _db.QueryRowsAsync("SELECT d.Autoid, d.unitcode, d.nodeid, ISNULL(n.NodeName, d.nodeid) AS NodeName, ISNULL(n.Mode,'') AS Mode,\n       ISNULL(n.IP,'') AS IP, ISNULL(n.SerialNo,'') AS SerialNo, ISNULL(n.NStatus,'') AS NStatus\nFROM tb_unit_device d\nLEFT JOIN ActiveNodes n ON n.NodeID = d.nodeid\nORDER BY d.unitcode, d.nodeid");
	}

	public Task<List<Row>> ListActiveNodesAsync()
	{
		return _db.QueryRowsAsync("SELECT NodeID, NodeName, NStatus, HexD, ConnectTo, IP, Mode, UnitCode, SerialNo\nFROM ActiveNodes ORDER BY NodeID");
	}


	public async Task<List<Row>> ListAdmsSerialNosAsync(string filterMode = "ALL")
	{
		if (!IsAdmsEnabled()) return new List<Row>();
		var cs = AdmsConnectionString();
		if (string.IsNullOrWhiteSpace(cs)) return new List<Row>();
		var software = AdmsDeviceSoftware();
		string query;
		if (software == "ADMS")
		{
			if (string.Equals(filterMode, "ALL", StringComparison.OrdinalIgnoreCase))
				query = "SELECT [Alias] + ' # ' + [SN] AS device, sn FROM iclock WHERE [DelTag] = 0 ORDER BY [Alias]";
			else
			{
				var existing = await _db.ScalarAsync("SELECT STUFF((SELECT ''',''' + an.ConnectTo FROM ActiveNodes an WHERE ISNULL(an.ConnectTo,'')<>'' FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'),1,3,'')");
				var existingList = Convert.ToString(existing ?? "").Trim();
				query = "SELECT [Alias] + ' # ' + [SN] AS device, sn FROM iclock WHERE [DelTag] = 0";
				if (!string.IsNullOrWhiteSpace(existingList)) query += " AND sn NOT IN ('" + existingList.Replace("'", "''") + "')";
				query += " ORDER BY [Alias]";
			}
		}
		else
		{
			if (string.Equals(filterMode, "ALL", StringComparison.OrdinalIgnoreCase))
				query = "SELECT [Alias] + ' # ' + [SN] AS device, sn FROM iclock_terminal WHERE [status] = 0 ORDER BY [Alias]";
			else
			{
				var existing = await _db.ScalarAsync("SELECT STUFF((SELECT ''',''' + an.ConnectTo FROM ActiveNodes an WHERE ISNULL(an.ConnectTo,'')<>'' FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'),1,3,'')");
				var existingList = Convert.ToString(existing ?? "").Trim();
				query = "SELECT [Alias] + ' # ' + [SN] AS device, sn FROM iclock_terminal WHERE [status] = 0";
				if (!string.IsNullOrWhiteSpace(existingList)) query += " AND sn NOT IN ('" + existingList.Replace("'", "''") + "')";
				query += " ORDER BY [Alias]";
			}
		}
		try
		{
			await using var conn = new SqlConnection(cs);
			await conn.OpenAsync();
			var rows = await conn.QueryAsync(query);
			var list = new List<Row>();
			foreach (var item in rows)
			{
				var row = new Row();
				if (item is IDictionary<string, object> dict)
					foreach (var kv in dict) row[kv.Key] = kv.Value is DBNull ? null : kv.Value;
				list.Add(row);
			}
			return list;
		}
		catch { return new List<Row>(); }
	}

	public async Task<string> GetNextDeviceNodeIdAsync()
	{
		return Convert.ToString((await _db.ScalarAsync("SELECT ISNULL(MAX(CONVERT(INT,ISNULL(NodeID,0))),0)+1 FROM ActiveNodes")) ?? "1") ?? "1";
	}

	public async Task SaveDeviceAsync(string nodeId, string? nodeName, string? status, string? port, string? serialNo, string? ip, string? mode, bool isNew, string? unitCode = null)
	{
		nodeId = (nodeId ?? "").Trim();
		nodeName = (nodeName ?? "").Trim();
		serialNo = (serialNo ?? "").Trim();
		unitCode = (unitCode ?? "").Trim();
		ip = string.IsNullOrWhiteSpace(ip) ? "0.0.0.0" : ip.Trim();
		port = string.IsNullOrWhiteSpace(port) ? "4370" : port.Trim();
		mode = string.IsNullOrWhiteSpace(mode) ? "N/A" : mode.Trim();
		status = string.IsNullOrWhiteSpace(status) ? "1" : status.Trim();
		object obj = await _db.ScalarAsync("SELECT COUNT(1) FROM ActiveNodes WHERE NodeID=@nodeId", new { nodeId });
		int num = Convert.ToInt32(obj ?? 0);
		if (isNew && num > 0) throw new InvalidOperationException("Device / Node ID already exists.");
		if (!string.IsNullOrWhiteSpace(serialNo))
		{
			var dup = await _db.ScalarAsync("SELECT COUNT(*) FROM ActiveNodes WHERE ConnectTo=@serialNo AND NodeID<>@nodeId", new { serialNo, nodeId });
			if (Convert.ToInt32(dup ?? 0) > 0) throw new InvalidOperationException("Serial no. already given to some other device.");
		}
		if (num == 0)
			await _db.ExecuteAsync("INSERT INTO ActiveNodes (NodeID, NodeName, NStatus, HexD, ConnectTo, IP, Mode, SerialNo, UnitCode) VALUES (@nodeId, @nodeName, @status, @port, @serialNo, @ip, @mode, @serialNo, @unitCode)", new { nodeId, nodeName, status, port, serialNo, ip, mode, unitCode = (string.IsNullOrWhiteSpace(unitCode) ? null : unitCode) });
		else
			await _db.ExecuteAsync("UPDATE ActiveNodes SET NodeName=@nodeName, NStatus=@status, HexD=@port, ConnectTo=@serialNo, IP=@ip, Mode=@mode, SerialNo=@serialNo, UnitCode=@unitCode WHERE NodeID=@nodeId", new { nodeId, nodeName, status, port, serialNo, ip, mode, unitCode = (string.IsNullOrWhiteSpace(unitCode) ? null : unitCode) });
	}

	public Task DeleteDeviceAsync(string nodeId)
	{
		return _db.ExecuteAsync("DELETE FROM ActiveNodes WHERE NodeID=@nodeId", new { nodeId });
	}

	public Task<List<Row>> ListDeviceMappingsAsync(string? unitCode = null)
	{
		return _db.QueryRowsAsync("SELECT AN.NodeID, AN.NodeName, UM.U_Code AS LocationID, UM.U_Name AS LocationName, ISNULL(AN.IP,'') AS IP\nFROM dbo.tb_unit_device tud\nINNER JOIN dbo.ActiveNodes AS AN ON AN.NodeID = tud.nodeid\nINNER JOIN dbo.Unit_Master AS UM ON UM.U_Code = tud.unitcode\nWHERE (@unitCode IS NULL OR @unitCode = '' OR @unitCode = 'All' OR UM.U_Code = @unitCode)\nORDER BY UM.U_Name, AN.NodeID", new { unitCode });
	}

	public async Task SaveDeviceMappingAsync(string unitCode, IEnumerable<string> nodeIds, bool overrideExisting)
	{
		string list = string.Join(",", (from x in nodeIds
			where !string.IsNullOrWhiteSpace(x)
			select x.Trim()).Distinct());
		if (string.IsNullOrWhiteSpace(unitCode) || string.IsNullOrWhiteSpace(list))
		{
			throw new InvalidOperationException("Unit and at least one device are required.");
		}
		await _db.ExecuteAsync("EXEC dbo.usp_Save_DeviceByLocation @unitCode, @nodeList, @flag", new
		{
			unitCode = unitCode,
			nodeList = list,
			flag = (overrideExisting ? "Y" : "N")
		});
	}

	public Task DeleteDeviceMappingAsync(string nodeId, string locationId)
	{
		return _db.ExecuteAsync("DELETE FROM tb_unit_device WHERE nodeid=@nodeId AND unitcode=@locationId", new { nodeId, locationId });
	}

	// ---- Add Authorised Members page (legacy Admin/AddAuthoriMembers.aspx) ----

	public Task<List<Row>> GetAuthorisedMemberOptionsAsync(string kind)
	{
		var procedure = kind switch
		{
			"hospital" => "sp_GetHospitalCommitteeMembers",
			"government" => "sp_GetGovermentNominees",
			"chairperson" => "sp_GetChairPersons",
			_ => "sp_GetDoctors"
		};
		return _db.QueryRowsAsync(procedure, commandType: CommandType.StoredProcedure);
	}

	public Task<List<Row>> ListAuthorisedMemberDetailsAsync()
	{
		return _db.QueryRowsAsync(@"SELECT d.DoctorId,
       ISNULL(d.Gender,'') AS Gender,
       ISNULL(q.Qualification,'') AS Qualification,
       ISNULL(dg.Designation,'') AS Designation,
       ISNULL(d.CurrentlyWorkingHostpial,'') AS CurrentlyWorkingHostpial
FROM tblDoctor d
LEFT JOIN tblQualification q ON q.QualificationId=d.QualificationId
LEFT JOIN tblDesignation dg ON dg.DesignationId=d.DesignationId");
	}

	public Task<List<Row>> GetHospitalCommitteeMembersAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("sp_GetHostpitalCommiteeMemberByCaseId",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public Task<List<Row>> GetGovernmentNomineesAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("sp_GetGovermentNomineesMemberByCaseId",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public Task<List<Row>> GetChairPersonsAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("sp_GetChairPersonMemberByCaseId",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public Task<List<Row>> GetDoctorMembersAsync(string caseId, int donorId)
	{
		return _db.QueryRowsAsync("sp_GetDoctorMemberByCaseId",
			new { CaseId = caseId, DonorId = donorId }, CommandType.StoredProcedure);
	}

	public async Task<int> SaveAuthorisedMembersAsync(string caseId, int donorId, string user,
		IReadOnlyList<int> hospitalMembers, IReadOnlyList<int> governmentNominees,
		IReadOnlyList<int> chairPersons, IReadOnlyList<(int MemberId, string FormNumber)> doctors)
	{
		// Legacy AuthorizedPerson.InsertRecipientDonor -> sp_AddAuthorizedMembers with typeAuthorizedMember.
		static DataTable BuildTable(IEnumerable<(int MemberId, string? FormNumber)> rows)
		{
			var table = new DataTable();
			table.Columns.Add("MemberId", typeof(int));
			table.Columns.Add("FormNumber", typeof(string));
			foreach (var row in rows)
				table.Rows.Add(row.MemberId, row.FormNumber is null ? DBNull.Value : row.FormNumber);
			return table;
		}

		var hospitalTable = BuildTable(hospitalMembers.Select(id => (id, (string?)null)));
		var governmentTable = BuildTable(governmentNominees.Select(id => (id, (string?)null)));
		var chairTable = BuildTable(chairPersons.Select(id => (id, (string?)null)));
		var doctorTable = BuildTable(doctors.Select(d => (d.MemberId, (string?)d.FormNumber)));

		await using var conn = await _db.OpenAsync();
		using var cmd = new SqlCommand("sp_AddAuthorizedMembers", conn)
		{
			CommandType = CommandType.StoredProcedure,
			CommandTimeout = 30
		};
		cmd.Parameters.Add("@CaseId", SqlDbType.VarChar, 10).Value = CutText(caseId, 10);
		cmd.Parameters.Add("@DonorId", SqlDbType.Int).Value = donorId;
		cmd.Parameters.Add("@CreatedBy", SqlDbType.VarChar, 50).Value = CutText(user, 50);
		AddAuthorizedMemberTvp(cmd, "@tblHospitalCommitees", hospitalTable);
		AddAuthorizedMemberTvp(cmd, "@tblGovermentNominees", governmentTable);
		AddAuthorizedMemberTvp(cmd, "@tblChairPersons", chairTable);
		AddAuthorizedMemberTvp(cmd, "@tblDoctors", doctorTable);
		return await cmd.ExecuteNonQueryAsync();
	}

	private static void AddAuthorizedMemberTvp(SqlCommand cmd, string name, DataTable table)
	{
		var tvp = cmd.Parameters.AddWithValue(name, table);
		tvp.SqlDbType = SqlDbType.Structured;
		tvp.TypeName = "typeAuthorizedMember";
	}

	public Task<int> DeleteAuthorisedMemberAsync(int id, string commandName)
	{
		return _db.ExecuteAsync("sp_DeleteAuthorisedMember",
			new { Id = id, CommandName = commandName }, CommandType.StoredProcedure);
	}

	public Task<List<Row>> BloodGroupSummaryAsync(string? unitCode = null)
	{
		return _db.QueryRowsAsync("SELECT ISNULL(NULLIF(BloodGroup,''),'(unknown)') AS BloodGroup, COUNT(*) AS Cnt\nFROM tblRecipient\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode)\nGROUP BY BloodGroup ORDER BY Cnt DESC", new { unitCode });
	}

	public async Task<List<Row>> ListBloodVerificationsAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync(@"SELECT v.Id, v.CaseId, v.Uhid, ISNULL(v.ApproveReject,'Pending') AS ApproveReject, v.CreateDate, v.UpdateDate, v.CreatedBy
FROM tblBloodLabVerification v
OUTER APPLY (SELECT TOP 1 r.Unitcode FROM tblRecipient r
             WHERE CAST(r.CaseId AS varchar(30)) = CAST(v.CaseId AS varchar(30)) OR r.UHID = v.Uhid
             ORDER BY CASE WHEN CAST(r.CaseId AS varchar(30)) = CAST(v.CaseId AS varchar(30)) THEN 0 ELSE 1 END) r
WHERE (@search='' OR v.Uhid LIKE '%' + @search + '%' OR v.CaseId LIKE '%' + @search + '%')
  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)
ORDER BY v.Id DESC", new { search, unitCode });
	}

	public async Task<List<Row>> ListLabTestingAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync(@"SELECT v.Id, v.Uhid, ISNULL(v.ApproveReject,'Pending') AS ApproveReject, v.CreateDate, v.CreatedBy,
       ISNULL(p.Name,'') AS PatientName, ISNULL(p.Type,'') AS Type, ISNULL(p.BloodGroup,'') AS BloodGroup
FROM tblBloodLabVerification v
OUTER APPLY (
    SELECT TOP 1 p.*, " + PreRegUnitExpr + @" AS Unitcode
    FROM tblPreRegistration p
    " + PreRegUnitSql + @"
    WHERE p.UhidNo = v.Uhid ORDER BY p.Id DESC) p
WHERE (@search='' OR v.Uhid LIKE '%' + @search + '%' OR p.Name LIKE '%' + @search + '%')
  AND (@unitCode IS NULL OR @unitCode = '' OR p.Unitcode = @unitCode)
ORDER BY v.Id DESC", new { search, unitCode });
	}

	public async Task<List<Row>> ListAppointmentsAsync(string search = "", string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT r.RecipientId, r.CaseId, r.Name AS RecipientName, r.UHID, r.MobileNo,\n       r.AppointmentDate, r.IsAppointmentMailSent, r.CreateDate\nFROM tblRecipient r\nWHERE r.AppointmentDate IS NOT NULL\n  AND (@search='' OR r.Name LIKE '%' + @search + '%' OR r.CaseId LIKE '%' + @search + '%')\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY r.AppointmentDate DESC", new { search, unitCode });
	}

	public async Task<List<Row>> SearchCasesAsync(string caseId, string name, DateTime? from, DateTime? to, string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT r.CaseId, r.Name AS RecipientName, r.UHID, r.Gender, r.BloodGroup, r.DateOfBirth,\n       r.MobileNo, r.CreateDate, r.Unitcode, r.TransplantDate,\n       ISNULL(d.Name,'') AS DonorName, ISNULL(d.BodyPart,'') AS BodyPart,\n       ISNULL(d.Relationship,'') AS Relationship,\n       (SELECT COUNT(*) FROM tblBodyPartRecipientDonor bp WHERE bp.RecipientId=r.RecipientId) AS BodyParts\nFROM tblRecipient r\nOUTER APPLY (SELECT TOP 1 * FROM tblDonor d WHERE d.RecipientId=r.RecipientId ORDER BY d.DonorId DESC) d\nWHERE (@caseId='' OR r.CaseId LIKE '%' + @caseId + '%')\n  AND (@name='' OR r.Name LIKE '%' + @name + '%')\n  AND (@from IS NULL OR r.CreateDate >= @from)\n  AND (@to IS NULL OR r.CreateDate < DATEADD(day,1,@to))\n  AND (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nORDER BY r.CreateDate DESC", new { caseId, name, from, to, unitCode });
	}

	public async Task<List<Row>> MonthlyRegistrationsAsync(string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT YEAR(CreateDate) AS Yr, MONTH(CreateDate) AS Mn,\n       FORMAT(DATEFROMPARTS(YEAR(CreateDate),MONTH(CreateDate),1),'MMM yyyy') AS MonthLabel,\n       COUNT(*) AS Cnt\nFROM tblRecipient\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode)\nGROUP BY YEAR(CreateDate), MONTH(CreateDate)\nORDER BY Yr DESC, Mn DESC", new { unitCode });
	}

	public async Task<List<Row>> MrdByBodyPartAsync(string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT ISNULL(b.BodyPart,'(unknown)') AS BodyPart, COUNT(*) AS Cnt\nFROM tblBodyPartRecipientDonor rp\nLEFT JOIN tblBodyPart b ON b.BodyPartId=rp.BodyPartId\nLEFT JOIN tblRecipient r ON r.RecipientId=rp.RecipientId\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(r.Unitcode)) = @unitCode)\nGROUP BY b.BodyPart\nORDER BY Cnt DESC", new { unitCode });
	}

	public async Task<List<Row>> MrdByGenderAsync(string? unitCode = null)
	{
		return await _db.QueryRowsAsync("SELECT ISNULL(NULLIF(Gender,''),'(unknown)') AS Gender, COUNT(*) AS Cnt\nFROM tblRecipient\nWHERE (@unitCode IS NULL OR @unitCode = '' OR LTRIM(RTRIM(Unitcode)) = @unitCode)\nGROUP BY Gender ORDER BY Cnt DESC", new { unitCode });
	}

	public async Task<List<Row>> ReportCatalogAsync()
	{
		return await _db.QueryRowsAsync("SELECT MenuCode, MenuDescription, URL, SEQUENCE\nFROM MenuMaster WHERE URL LIKE '%Reports/%' ORDER BY MenuCode");
	}
}

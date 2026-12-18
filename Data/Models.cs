namespace OTMS.Blazor.Data;

public sealed record UserRecord(string UsrName, string PsWord, string U_Code, string? L_Code)
{
    public string Role => (L_Code ?? string.Empty).Trim();
}

public sealed record UnitRecord(string U_Code, string? U_Name, string? U_Add, string? U_Phone, string? U_Email, string? U_Fax, string? U_FaceIdprifix = null, string? U_FaceIdFormat = null, string? U_UhidPrefix = null);

public sealed record RoleRecord(long Code, string? RoleDescription, string? UnitCode = null);

public sealed record MenuRecord(string MenuCode, string? MenuDescription, string? URL, int? SEQUENCE);

public sealed record PrivilegeRecord(string Role, string? MenuCode, string? Status);

public sealed record DocumentTypeRecord(int DocumentId, string DocumentName, string? Description);

public sealed record BodyPartRecord(int BodyPartId, string? BodyPart, string? Description);

public sealed record DesignationRecord(int DesignationId, string Designation, string? Description);

public sealed record QualificationRecord(int QualificationId, string Qualification, string? Description);

public sealed record DoctorRecord(int DoctorId, string Name, string? Gender, string? DoctorType,
    string? PhoneNo, string? Email, string? MedicalInstituteName);

public sealed record MenuNode(string Code, string Name, string Url, string Route, int Sequence)
{
    public List<MenuNode> Children { get; } = new();
    public bool HasChildren => Children.Count > 0;
}

public sealed record CurrentUser(string UserName, string Role, string Unit, string RoleDisplay, string UnitName);

public sealed record PlatformAdminInfo(string AdminId, bool HasCredential);

public sealed record PlatformAdminRow(string AdminId, string Role, bool IsPrimary);

public sealed record WitnessInput(string Name, string Relationship, string MobileNo, string IdNo);

public sealed record CounsellingDetails(string CounsellorName, DateTime? CounsellingDate, List<Row> Witnesses);

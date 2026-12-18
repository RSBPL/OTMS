using System.Security.Cryptography;
using System.Text;
using OTMS.Blazor.Data;

namespace OTMS.Blazor.Services;

/// <summary>
/// Mirrors the legacy <c>EncodeDecode.BaseEncDec</c> scheme (base64) and also understands the
/// newer <c>$OTMS1$iterations$salt$hash</c> PBKDF2 format found in a few rows of Users_Master.
/// </summary>
public sealed class AuthService
{
    private readonly Db _db;
    private readonly ILogger<AuthService> _logger;

    public AuthService(Db db, ILogger<AuthService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public const string PlatformAdminParam = "Admins";
    public const string PlatformAdminIdParam = "Admins_ID";
    public const string PlatformAdminsParam = "PlatformAdmins";
    private const string PlatformAdminDescription = "Platform administrator credential";
    private const string PlatformAdminIdDescription = "Platform administrator ID";
    private const string PlatformAdminRole = "TP"; // legacy super-user role: full access to every menu
    private const string PlatformAdminUnit = "GU";

    public static string Base64Encode(string plainText)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));

    /// <summary>Hashes a password with PBKDF2-SHA256 in the $OTMS1$ format used by Users_Master.</summary>
    public static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, 100000, HashAlgorithmName.SHA256, 32);
        return $"$OTMS1$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static string? Base64Decode(string encoded)
    {
        try
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(encoded.Trim()));
        }
        catch
        {
            return null;
        }
    }

    public bool VerifyStoredPassword(string stored, string supplied)
    {
        if (string.IsNullOrEmpty(stored)) return false;

        stored = stored.Trim();

        // New PBKDF2 format: $OTMS1$100000$<base64 salt>$<base64 hash>
        if (stored.StartsWith("$OTMS1$", StringComparison.Ordinal))
        {
            var parts = stored.Split('$');
            if (parts.Length == 5 &&
                int.TryParse(parts[2], out var iterations))
            {
                try
                {
                    var salt = Convert.FromBase64String(parts[3]);
                    var expected = Convert.FromBase64String(parts[4]);
                    var actual = Rfc2898DeriveBytes.Pbkdf2(
                        Encoding.UTF8.GetBytes(supplied), salt, iterations, HashAlgorithmName.SHA256, expected.Length);
                    return CryptographicOperations.FixedTimeEquals(actual, expected);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not verify PBKDF2 password hash");
                    return false;
                }
            }
        }

        // Legacy base64 encoded plain text.
        var decoded = Base64Decode(stored);
        if (decoded is not null && string.Equals(decoded, supplied, StringComparison.Ordinal))
            return true;

        // Fall back to plain text (a couple of legacy rows are stored unencoded).
        return string.Equals(stored, supplied, StringComparison.Ordinal);
    }

    private async Task<string?> GetPrimaryHashAsync()
    {
        return await _db.ScalarAsync(
            @"SELECT TOP 1 ParamValue FROM Sft_Settings
              WHERE ParameterInfo = @key AND UPPER(LTRIM(RTRIM(ISNULL(Status, 'Y')))) <> 'N'",
            new { key = PlatformAdminParam }) as string;
    }

    private async Task UpsertPrimaryCredentialAsync(string adminId, string hash)
    {
        await _db.ExecuteAsync(@"
IF EXISTS (SELECT 1 FROM Sft_Settings WHERE ParameterInfo = @hashKey)
    UPDATE Sft_Settings SET ParamValue = @hash, Status = 'Y', DESCRIPTION = @hashDesc WHERE ParameterInfo = @hashKey
ELSE
    INSERT INTO Sft_Settings (ParameterInfo, ParamValue, Status, DESCRIPTION) VALUES (@hashKey, @hash, 'Y', @hashDesc);

IF EXISTS (SELECT 1 FROM Sft_Settings WHERE ParameterInfo = @idKey)
    UPDATE Sft_Settings SET ParamValue = @adminId, Status = 'Y', DESCRIPTION = @idDesc WHERE ParameterInfo = @idKey
ELSE
    INSERT INTO Sft_Settings (ParameterInfo, ParamValue, Status, DESCRIPTION) VALUES (@idKey, @adminId, 'Y', @idDesc);",
            new
            {
                hashKey = PlatformAdminParam,
                hash,
                hashDesc = PlatformAdminDescription,
                idKey = PlatformAdminIdParam,
                adminId,
                idDesc = PlatformAdminIdDescription
            });
    }

    private static string? ValidateAdminId(string adminId)
    {
        if (adminId.Length < 3 || adminId.Length > 30)
            return "Admin ID must be 3 to 30 characters.";
        if (!adminId.All(ch => char.IsLetterOrDigit(ch) || ch == '.' || ch == '_' || ch == '-'))
            return "Admin ID can use only letters, numbers, dot, underscore and hyphen.";
        return null;
    }

    // Extra platform admins are saved in Sft_Settings as ParameterInfo = 'PlatformAdmins'
    // with ParamValue = "<adminId>|<passwordHash>".
    private static string PackExtraAdmin(string adminId, string hash) => adminId + "|" + hash;

    private async Task<List<(string AdminId, string Hash)>> GetExtraAdminsAsync()
    {
        var values = await _db.QueryAsync<string>(
            @"SELECT ParamValue FROM Sft_Settings
              WHERE ParameterInfo = @key AND UPPER(LTRIM(RTRIM(ISNULL(Status, 'Y')))) <> 'N'",
            new { key = PlatformAdminsParam });

        var list = new List<(string AdminId, string Hash)>();
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value)) continue;
            var sep = value.IndexOf('|');
            if (sep <= 0 || sep >= value.Length - 1) continue;
            var id = value[..sep].Trim();
            var hash = value[(sep + 1)..].Trim();
            if (id.Length == 0 || hash.Length == 0) continue;
            list.Add((id, hash));
        }
        return list;
    }

    /// <summary>Reads the primary platform admin ID and password hash from Sft_Settings.</summary>
    public async Task<PlatformAdminInfo> GetPlatformAdminAsync()
    {
        var hash = await GetPrimaryHashAsync();
        var hasCredential = !string.IsNullOrWhiteSpace(hash);

        var adminId = await _db.ScalarAsync(
            @"SELECT TOP 1 ParamValue FROM Sft_Settings
              WHERE ParameterInfo = @key AND UPPER(LTRIM(RTRIM(ISNULL(Status, 'Y')))) <> 'N'",
            new { key = PlatformAdminIdParam }) as string;

        if (string.IsNullOrWhiteSpace(adminId))
            adminId = "Admins";

        return new PlatformAdminInfo(adminId!.Trim(), hasCredential);
    }

    /// <summary>Checks an admin ID and password against platform admins stored in Sft_Settings only.</summary>
    public async Task<CurrentUser?> ValidatePlatformAdminAsync(string userName, string password)
    {
        userName = (userName ?? string.Empty).Trim();
        if (userName.Length == 0 || string.IsNullOrEmpty(password))
            return null;

        var hash = await GetPrimaryHashAsync();
        var info = await GetPlatformAdminAsync();
        if (!string.IsNullOrWhiteSpace(hash) &&
            string.Equals(info.AdminId, userName, StringComparison.OrdinalIgnoreCase) &&
            VerifyStoredPassword(hash!, password))
        {
            return new CurrentUser(info.AdminId, PlatformAdminRole, PlatformAdminUnit, "Platform Administrator", PlatformAdminUnit);
        }

        var extras = await GetExtraAdminsAsync();
        foreach (var extra in extras)
        {
            if (string.Equals(extra.AdminId, userName, StringComparison.OrdinalIgnoreCase) &&
                VerifyStoredPassword(extra.Hash, password))
            {
                return new CurrentUser(extra.AdminId, PlatformAdminRole, PlatformAdminUnit, "Platform Administrator", PlatformAdminUnit);
            }
        }

        return null;
    }

    /// <summary>Returns all platform administrators stored in Sft_Settings.</summary>
    public async Task<List<PlatformAdminRow>> GetPlatformAdminsAsync()
    {
        var primary = await GetPlatformAdminAsync();
        var extras = await GetExtraAdminsAsync();

        var list = new List<PlatformAdminRow>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (primary.HasCredential && !string.IsNullOrWhiteSpace(primary.AdminId))
        {
            var id = primary.AdminId.Trim();
            list.Add(new PlatformAdminRow(id, PlatformAdminRole, true));
            seen.Add(id);
        }

        foreach (var extra in extras)
        {
            var id = extra.AdminId.Trim();
            if (id.Length == 0 || !seen.Add(id)) continue;
            list.Add(new PlatformAdminRow(id, PlatformAdminRole, false));
        }

        return list;
    }

    /// <summary>Creates a platform admin in Sft_Settings only. Seeds the primary credential when none exists.</summary>
    public async Task<(bool ok, string message)> CreatePlatformAdminAsync(string adminId, string password)
    {
        adminId = (adminId ?? string.Empty).Trim();
        var idError = ValidateAdminId(adminId);
        if (idError is not null) return (false, idError);
        if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            return (false, "Password must be at least 6 characters.");

        var admins = await GetPlatformAdminsAsync();
        if (admins.Any(a => string.Equals(a.AdminId, adminId, StringComparison.OrdinalIgnoreCase)))
            return (false, $"Admin ID '{adminId}' already exists in Sft_Settings.");

        var hash = HashPassword(password);
        var primary = await GetPlatformAdminAsync();
        if (!primary.HasCredential)
        {
            await UpsertPrimaryCredentialAsync(adminId, hash);
        }
        else
        {
            await _db.ExecuteAsync(
                "INSERT INTO Sft_Settings (ParameterInfo, ParamValue, Status, DESCRIPTION) VALUES (@key, @value, 'Y', @desc)",
                new
                {
                    key = PlatformAdminsParam,
                    value = PackExtraAdmin(adminId, hash),
                    desc = PlatformAdminDescription
                });
        }

        return (true, $"Platform admin '{adminId}' created with full access.");
    }

    /// <summary>Updates a platform admin in Sft_Settings (empty password keeps the current hash).</summary>
    public async Task<(bool ok, string message)> UpdatePlatformAdminAsync(string originalId, string newAdminId, string? newPassword)
    {
        originalId = (originalId ?? string.Empty).Trim();
        newAdminId = (newAdminId ?? string.Empty).Trim();
        newPassword = string.IsNullOrWhiteSpace(newPassword) ? null : newPassword;

        if (originalId.Length == 0)
            return (false, "Select an admin to edit.");
        var idError = ValidateAdminId(newAdminId);
        if (idError is not null) return (false, idError);
        if (newPassword is not null && newPassword.Length < 6)
            return (false, "Password must be at least 6 characters.");

        var primary = await GetPlatformAdminAsync();
        var isPrimary = primary.HasCredential && string.Equals(primary.AdminId, originalId, StringComparison.OrdinalIgnoreCase);

        string? existingHash = null;
        if (!isPrimary)
        {
            var extras = await GetExtraAdminsAsync();
            var match = extras.FirstOrDefault(e => string.Equals(e.AdminId, originalId, StringComparison.OrdinalIgnoreCase));
            if (match.AdminId is null)
                return (false, $"Platform admin '{originalId}' was not found in Sft_Settings.");
            existingHash = match.Hash;
        }

        if (!string.Equals(originalId, newAdminId, StringComparison.OrdinalIgnoreCase))
        {
            var admins = await GetPlatformAdminsAsync();
            if (admins.Any(a => string.Equals(a.AdminId, newAdminId, StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(a.AdminId, originalId, StringComparison.OrdinalIgnoreCase)))
                return (false, $"Admin ID '{newAdminId}' already exists in Sft_Settings.");
        }

        string? hash;
        if (newPassword is not null)
            hash = HashPassword(newPassword);
        else if (isPrimary)
            hash = await GetPrimaryHashAsync();
        else
            hash = existingHash;

        if (string.IsNullOrWhiteSpace(hash))
            return (false, "Enter a password for this admin.");

        if (isPrimary)
        {
            await UpsertPrimaryCredentialAsync(newAdminId, hash);
        }
        else
        {
            var oldPrefix = originalId + "|";
            var updated = await _db.ExecuteAsync(
                @"UPDATE Sft_Settings SET ParamValue = @newValue, Status = 'Y', DESCRIPTION = @desc
                  WHERE ParameterInfo = @key AND UPPER(LEFT(ParamValue, LEN(@oldPrefix))) = UPPER(@oldPrefix)",
                new
                {
                    key = PlatformAdminsParam,
                    newValue = PackExtraAdmin(newAdminId, hash),
                    oldPrefix,
                    desc = PlatformAdminDescription
                });

            if (updated == 0)
                return (false, $"Platform admin '{originalId}' was not found in Sft_Settings.");
        }

        return (true, $"Platform admin '{newAdminId}' updated.");
    }

    /// <summary>Deletes a platform admin from Sft_Settings only.</summary>
    public async Task<(bool ok, string message)> DeletePlatformAdminAsync(string adminId)
    {
        adminId = (adminId ?? string.Empty).Trim();
        if (adminId.Length == 0)
            return (false, "Select an admin to delete.");

        var primary = await GetPlatformAdminAsync();
        var isPrimary = primary.HasCredential && string.Equals(primary.AdminId, adminId, StringComparison.OrdinalIgnoreCase);

        if (isPrimary)
        {
            await _db.ExecuteAsync(
                "DELETE FROM Sft_Settings WHERE ParameterInfo IN (@hashKey, @idKey)",
                new { hashKey = PlatformAdminParam, idKey = PlatformAdminIdParam });
            return (true, $"Platform admin '{adminId}' deleted.");
        }

        var prefix = adminId + "|";
        var deleted = await _db.ExecuteAsync(
            @"DELETE FROM Sft_Settings
              WHERE ParameterInfo = @key AND UPPER(LEFT(ParamValue, LEN(@prefix))) = UPPER(@prefix)",
            new { key = PlatformAdminsParam, prefix });

        if (deleted == 0)
            return (false, $"Platform admin '{adminId}' was not found in Sft_Settings.");

        return (true, $"Platform admin '{adminId}' deleted.");
    }

    /// <summary>Validates credentials exactly like the legacy Login page, including the rs/TP super user.</summary>
    public async Task<CurrentUser?> ValidateAsync(string userName, string password)
    {
        userName = (userName ?? string.Empty).Trim();

        // Legacy hard-coded super user.
        if (string.Equals(userName, "rs", StringComparison.OrdinalIgnoreCase) &&
            password == "rsbpl@123321")
        {
            return new CurrentUser(userName, "TP", "GU", "Transplant Coordinator (Full Access)", "GU");
        }

        // Platform administrators saved in Sft_Settings.
        var platformAdmin = await ValidatePlatformAdminAsync(userName, password);
        if (platformAdmin is not null)
            return platformAdmin;

        var user = await _db.FirstAsync<UserRecord>(
            "SELECT UsrName, PsWord, U_Code, L_Code FROM Users_Master WHERE UsrName = @userName",
            new { userName });

        if (user is null || !VerifyStoredPassword(user.PsWord, password))
            return null;

        var role = user.Role;
        var roleDisplay = await _db.ScalarAsync(
            "SELECT TOP 1 RoleDescription FROM RoleMaster WHERE RoleDescription = @role OR CAST(Code AS varchar(20)) = @role",
            new { role }) as string;

        var unitName = await _db.ScalarAsync(
            "SELECT TOP 1 U_Name FROM Unit_Master WHERE U_Code = @unit", new { unit = user.U_Code }) as string;

        var effectiveRole = !string.IsNullOrWhiteSpace(roleDisplay) ? roleDisplay.Trim() : role;

        return new CurrentUser(
            user.UsrName,
            effectiveRole,
            user.U_Code,
            string.IsNullOrWhiteSpace(roleDisplay) ? effectiveRole : roleDisplay!.Trim(),
            string.IsNullOrWhiteSpace(unitName) ? user.U_Code : unitName!);
    }

    public async Task<(bool ok, string message)> ChangePasswordAsync(string userName, string currentPassword, string newPassword)
    {
        var user = await _db.FirstAsync<UserRecord>(
            "SELECT UsrName, PsWord, U_Code, L_Code FROM Users_Master WHERE UsrName = @userName", new { userName });

        if (user is null)
            return (false, "User not found.");

        if (!VerifyStoredPassword(user.PsWord, currentPassword))
            return (false, "Current password is incorrect.");

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            return (false, "New password must be at least 6 characters.");

        await _db.ExecuteAsync(
            "UPDATE Users_Master SET PsWord = @pwd WHERE UsrName = @userName",
            new { pwd = Base64Encode(newPassword), userName });

        return (true, "Password changed successfully.");
    }
}

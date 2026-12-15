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

    public static string Base64Encode(string plainText)
        => Convert.ToBase64String(Encoding.UTF8.GetBytes(plainText));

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

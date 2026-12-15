using OTMS.Blazor.Data;

namespace OTMS.Blazor.Services;

/// <summary>
/// Builds the role driven navigation tree from MenuMaster / PrivilegeMaster, the same way the
/// legacy MasterPage did with GetParentMenusByRole / GetChildMenusByRole.
/// </summary>
public sealed class MenuService
{
    private readonly Db _db;

    public MenuService(Db db) => _db = db;

    /// <summary>Maps the legacy WebForms URL stored in MenuMaster.URL to the Blazor route.</summary>
    public static readonly IReadOnlyDictionary<string, string> RouteMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["~/Account/Level_Management.aspx"] = "/account/privileges",
            ["~/Admin/UnitMaster.aspx"] = "/account/units",
            ["~/Account/User.aspx"] = "/account/users",
            ["~/Account/Change_Password.aspx"] = "/account/change-password",
            ["~/Account/MenuManagement.aspx"] = "/account/menus",
            ["~/Account/Role_Management.aspx"] = "/account/roles",
            ["~/AddDevice.aspx"] = "/admin/devices",
            ["~/DeviceMapping.aspx"] = "/admin/device-mapping",
            ["~/Admin/PreRegistration.aspx"] = "/operation/pre-registration",
            ["~/Admin/PreRegistrationVerification.aspx"] = "/operation/pre-registration-verification",
            ["~/Admin/NewDonorRecipient.aspx"] = "/operation/registration",
            ["~/Admin/Authorization.aspx"] = "/operation/authorisation",
            ["~/Admin/OTVerification.aspx"] = "/operation/ot-verification",
            ["~/Admin/FillVerificationForm.aspx"] = "/operation/checklist-verification",
            ["~/Admin/ManageCounselling.aspx"] = "/operation/counselling",
            ["~/Masters/UploadDocument.aspx"] = "/operation/upload-documents",
            ["~/Admin/AddAuthoriMembers.aspx"] = "/operation/authorised-members",
            ["~/Masters/DocumentTypes.aspx"] = "/masters/document-types",
            ["~/Masters/OtherMaster.aspx"] = "/masters/other",
            ["~/Masters/Doctor_Master.aspx"] = "/masters/doctors",
            ["~/Masters/UploadForms.aspx"] = "/masters/upload-forms",
            ["~/Reports/SearchReports.aspx"] = "/reports/search",
            ["~/Reports/MRD_Data.aspx"] = "/reports/mrd",
            ["~/Reports/Report.aspx"] = "/reports/list",
            ["~/Admin/BloodVerification.aspx"] = "/operation/blood-verification",
            ["~/Admin/LABTESTING.aspx"] = "/operation/lab-testing",
            ["~/Admin/Admission.aspx"] = "/operation/admission",
            ["~/Admin/ManageAppointment.aspx"] = "/operation/appointments",
        };

    private static readonly IReadOnlyDictionary<string, string[]> RouteAliases =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["/operation/registration"] = ["/operation/new-donor-recipient", "/operation/registration-list"],
        };

    private static readonly HashSet<string> AlwaysAllowedRoutes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "/",
            "/access-denied",
            "/login",
            "/error",
        };

    public static bool IsSuperUser(string? role)
        => string.Equals((role ?? string.Empty).Trim(), "TP", StringComparison.OrdinalIgnoreCase);

    public static string NormalizeRoute(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/";
        var value = path.Trim();
        var qIndex = value.IndexOfAny(['?', '#']);
        if (qIndex >= 0) value = value[..qIndex];
        if (!value.StartsWith('/')) value = "/" + value;
        if (value.Length > 1) value = value.TrimEnd('/');
        return value;
    }

    public static string ToRoute(string? legacyUrl)
    {
        if (string.IsNullOrWhiteSpace(legacyUrl)) return string.Empty;
        var trimmed = legacyUrl.Trim();
        if (RouteMap.TryGetValue(trimmed, out var route)) return route;
        if (trimmed.StartsWith('/')) return NormalizeRoute(trimmed);
        if (trimmed.StartsWith("~/", StringComparison.Ordinal))
            return "/" + trimmed[2..].Replace(".aspx", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace('_', '-').ToLowerInvariant();
        return string.Empty;
    }

    private async Task<List<MenuRecord>> GetPermittedMenusAsync(string role)
    {
        role = (role ?? string.Empty).Trim();

        if (IsSuperUser(role))
        {
            return await _db.QueryAsync<MenuRecord>(
                "SELECT MenuCode, MenuDescription, URL, SEQUENCE FROM MenuMaster ORDER BY SEQUENCE, MenuCode");
        }

        if (string.IsNullOrWhiteSpace(role))
            return [];

        // Matches legacy GetParentMenusByRole / GetChildMenusByRole / sp_getMenus:
        // only menus explicitly granted in PrivilegeMaster with Status = '1' for the user's role.
        return await _db.QueryAsync<MenuRecord>(
            @"SELECT DISTINCT m.MenuCode, m.MenuDescription, m.URL, m.SEQUENCE
              FROM PrivilegeMaster p
              INNER JOIN MenuMaster m ON LTRIM(RTRIM(p.MenuCode)) = LTRIM(RTRIM(m.MenuCode))
              WHERE LTRIM(RTRIM(p.Role)) = @role AND LTRIM(RTRIM(p.Status)) = '1'
              ORDER BY m.SEQUENCE, m.MenuCode",
            new { role });
    }

    public async Task<bool> IsRouteAllowedAsync(string? role, string? path)
    {
        var normalized = NormalizeRoute(path);
        if (AlwaysAllowedRoutes.Contains(normalized))
            return true;

        if (IsSuperUser(role))
            return true;

        if (string.IsNullOrWhiteSpace(role))
            return false;

        var permitted = await GetPermittedMenusAsync(role);
        foreach (var menu in permitted)
        {
            var route = ToRoute(menu.URL);
            if (string.IsNullOrWhiteSpace(route)) continue;

            if (string.Equals(route, normalized, StringComparison.OrdinalIgnoreCase))
                return true;

            if (RouteAliases.TryGetValue(route, out var aliases) &&
                aliases.Any(alias => string.Equals(alias, normalized, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }
        }

        return false;
    }

    public async Task<List<MenuNode>> GetMenuAsync(string role)
    {
        var permitted = (await GetPermittedMenusAsync(role))
            .OrderBy(m => m.SEQUENCE ?? int.MaxValue)
            .ThenBy(m => (m.MenuCode ?? string.Empty).Trim())
            .ToList();

        // Two-pass build (order-independent): roots first, then children.
        // This preserves the old Admin/Operation/Master/Reports grouping.
        var rootsByCode = new Dictionary<string, MenuNode>(StringComparer.OrdinalIgnoreCase);
        var roots = new List<MenuNode>();

        foreach (var m in permitted)
        {
            var code = (m.MenuCode ?? string.Empty).Trim();
            if (code.Length == 0 || code.Contains('.')) continue;

            if (rootsByCode.ContainsKey(code)) continue; // duplicate root row
            var node = new MenuNode(
                code,
                string.IsNullOrWhiteSpace(m.MenuDescription) ? code : m.MenuDescription!.Trim(),
                m.URL?.Trim() ?? string.Empty,
                ToRoute(m.URL),
                m.SEQUENCE ?? 0);
            rootsByCode[code] = node;
            roots.Add(node);
        }

        foreach (var m in permitted)
        {
            var code = (m.MenuCode ?? string.Empty).Trim();
            if (code.Length == 0 || !code.Contains('.')) continue;

            var node = new MenuNode(
                code,
                string.IsNullOrWhiteSpace(m.MenuDescription) ? code : m.MenuDescription!.Trim(),
                m.URL?.Trim() ?? string.Empty,
                ToRoute(m.URL),
                m.SEQUENCE ?? 0);

            var dot = code.LastIndexOf('.');
            var parentCode = dot > 0 ? code[..dot] : string.Empty;
            if (parentCode.Length > 0 && rootsByCode.TryGetValue(parentCode, out var parent))
            {
                // Avoid exact duplicates (same code+name+route) but keep real duplicate menu codes.
                var exists = parent.Children.Any(c =>
                    string.Equals(c.Code, node.Code, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(c.Name, node.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(c.Route, node.Route, StringComparison.OrdinalIgnoreCase));
                if (!exists) parent.Children.Add(node);
            }
            else
            {
                // Orphan child (parent not granted/missing) - keep it reachable.
                var exists = roots.Any(r =>
                    string.Equals(r.Code, node.Code, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.Name, node.Name, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(r.Route, node.Route, StringComparison.OrdinalIgnoreCase));
                if (!exists) roots.Add(node);
            }
        }

        roots.RemoveAll(r => r.Children.Count == 0 && string.IsNullOrWhiteSpace(r.Route) && string.IsNullOrWhiteSpace(r.Url));
        foreach (var root in roots)
            root.Children.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));

        return roots.OrderBy(r => r.Sequence).ThenBy(r => r.Code).ToList();
    }
}

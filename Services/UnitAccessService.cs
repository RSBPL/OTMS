using Microsoft.AspNetCore.Components.Authorization;
using OTMS.Blazor.Data;

namespace OTMS.Blazor.Services;

public sealed record UnitOption(string Code, string Name)
{
    public string Label => string.IsNullOrWhiteSpace(Name) || string.Equals(Name, Code, StringComparison.OrdinalIgnoreCase)
        ? Code
        : $"{Name} ({Code})";
}

/// <summary>
/// Keeps the units that the signed-in user may see and the unit selected on the pages.
/// Administrators (ADMIN / TP) can see every unit. Other users see only their assigned unit.
/// </summary>
public sealed class UnitAccessService
{
    private readonly AuthenticationStateProvider _authProvider;
    private readonly OtmsRepository _repo;

    private bool _loaded;
    private List<UnitOption> _authorizedUnits = new();

    public UnitAccessService(AuthenticationStateProvider authProvider, OtmsRepository repo)
    {
        _authProvider = authProvider;
        _repo = repo;
    }

    public IReadOnlyList<UnitOption> AuthorizedUnits => _authorizedUnits;
    public bool CanSeeAllUnits { get; private set; }
    public string SelectedUnit { get; private set; } = string.Empty;
    public bool HasMultipleUnits => _authorizedUnits.Count > 1;
    public UnitOption? SelectedUnitInfo => _authorizedUnits.FirstOrDefault(u =>
        string.Equals(u.Code, SelectedUnit, StringComparison.OrdinalIgnoreCase));

    public async Task EnsureLoadedAsync()
    {
        if (_loaded) return;

        List<Row> allRows;
        try
        {
            allRows = await _repo.ListUnitsAsyncRows();
        }
        catch
        {
            allRows = new List<Row>();
        }

        var allUnits = allRows
            .Select(r => new UnitOption(r.S("U_Code").Trim(), r.S("U_Name").Trim()))
            .Where(u => u.Code.Length > 0)
            .GroupBy(u => u.Code, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var state = await _authProvider.GetAuthenticationStateAsync();
        var role = (state.User.FindFirst("Role")?.Value ?? string.Empty).Trim();
        var rawUnit = (state.User.FindFirst("Unit")?.Value ?? string.Empty).Trim();

        var canSeeAllUnits =
            string.Equals(role, "TP", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(role, "ADMIN", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(rawUnit, "GU", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(rawUnit, "ALL", StringComparison.OrdinalIgnoreCase) ||
            rawUnit == "*";

        CanSeeAllUnits = canSeeAllUnits;

        List<UnitOption> allowed;
        if (canSeeAllUnits)
        {
            allowed = allUnits;
        }
        else
        {
            var requested = rawUnit
                .Split(new[] { ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            allowed = allUnits
                .Where(u => requested.Any(code => string.Equals(code, u.Code, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            foreach (var code in requested)
            {
                if (allowed.All(u => !string.Equals(u.Code, code, StringComparison.OrdinalIgnoreCase)))
                    allowed.Add(new UnitOption(code, code));
            }
        }

        _authorizedUnits = allowed;
        SelectedUnit = _authorizedUnits.FirstOrDefault()?.Code ?? string.Empty;
        _loaded = true;
    }

    /// <summary>Reads the user's units without changing the selection on other pages.</summary>
    public async Task<IReadOnlyList<UnitOption>> GetAuthorizedUnitsAsync()
    {
        await EnsureLoadedAsync();
        return _authorizedUnits;
    }

    public bool IsUnitAllowed(string? unitCode)
    {
        if (string.IsNullOrWhiteSpace(unitCode)) return false;
        var code = unitCode.Trim();
        return _authorizedUnits.Count == 0 ||
               _authorizedUnits.Any(u => string.Equals(u.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    public void SelectUnit(string? unitCode)
    {
        var code = (unitCode ?? string.Empty).Trim();
        if (code.Length == 0) return;
        if (_authorizedUnits.Any(u => string.Equals(u.Code, code, StringComparison.OrdinalIgnoreCase)))
            SelectedUnit = _authorizedUnits.First(u => string.Equals(u.Code, code, StringComparison.OrdinalIgnoreCase)).Code;
    }
}

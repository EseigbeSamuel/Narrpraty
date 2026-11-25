using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Narrpraty.Controls;
using Narrpraty.Models;
using Narrpraty.Services;

namespace Narrpraty.ViewModels;

public sealed record PropertyListItem(
    Property Model,
    int TotalUnits,
    int OccupiedUnits,
    decimal MonthlyPotential,
    string CurrencySymbol)
{
    public string OccupancySummary => $"{OccupiedUnits}/{TotalUnits} occupied";
    public string PotentialFormatted => $"{CurrencySymbol}{MonthlyPotential:N0}/mo";
    public string TypeLabel => Model.Type switch
    {
        PropertyType.MultiFamily => "Multi-Family",
        PropertyType.SingleFamily => "Single-Family",
        PropertyType.Commercial => "Commercial",
        PropertyType.MixedUse => "Mixed-Use",
        _ => Model.Type.ToString()
    };
}

public sealed record UnitListItem(
    Unit Model,
    string TenantName,
    string CurrencySymbol)
{
    public string RentFormatted => $"{CurrencySymbol}{Model.MonthlyRent:N0}/mo";
    public string Specs => Model.Bedrooms == 0
        ? $"Commercial · {Model.SquareFeet:N0} sq ft"
        : $"{Model.Bedrooms} bd · {Model.Bathrooms:0.#} ba · {Model.SquareFeet:N0} sq ft";

    public BadgeTone StatusTone => Model.Status switch
    {
        UnitStatus.Occupied => BadgeTone.Success,
        UnitStatus.Vacant => BadgeTone.Info,
        UnitStatus.Maintenance => BadgeTone.Warning,
        _ => BadgeTone.Neutral
    };
}

public partial class PropertiesViewModel : ViewModelBase
{
    private readonly IPropertyRepository _repository;

    [ObservableProperty]
    public partial string SearchQuery { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PropertyListItem? SelectedProperty { get; set; }

    [ObservableProperty]
    public partial bool IsAddingProperty { get; set; }

    [ObservableProperty]
    public partial string NewPropertyName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPropertyAddress { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewPropertyCityZip { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PropertyType NewPropertyType { get; set; } = PropertyType.MultiFamily;

    [ObservableProperty]
    public partial bool IsAddingUnit { get; set; }

    [ObservableProperty]
    public partial string NewUnitNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewUnitRent { get; set; } = "1800";

    [ObservableProperty]
    public partial string NewUnitBedrooms { get; set; } = "2";

    [ObservableProperty]
    public partial string NewUnitSqFt { get; set; } = "900";

    [ObservableProperty]
    public partial bool IsWideLayout { get; set; } = true;

    [ObservableProperty]
    public partial bool IsMobileDetailOpen { get; set; }

    public bool ShowListPane => IsWideLayout || !IsMobileDetailOpen;
    public bool ShowDetailPane => IsWideLayout || IsMobileDetailOpen;

    public PropertyType[] PropertyTypes { get; } = Enum.GetValues<PropertyType>();
    public ObservableCollection<PropertyListItem> Properties { get; } = [];
    public ObservableCollection<UnitListItem> SelectedPropertyUnits { get; } = [];

    public PropertiesViewModel(IPropertyRepository repository)
    {
        _repository = repository;
        _repository.DataChanged += Refresh;
        Refresh();
    }

    partial void OnSearchQueryChanged(string value) => Refresh();

    partial void OnIsWideLayoutChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowListPane));
        OnPropertyChanged(nameof(ShowDetailPane));
    }

    partial void OnIsMobileDetailOpenChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowListPane));
        OnPropertyChanged(nameof(ShowDetailPane));
    }

    partial void OnSelectedPropertyChanged(PropertyListItem? value)
    {
        LoadUnitsForSelected();
    }

    [RelayCommand]
    private void OpenPropertyDetail(PropertyListItem? item)
    {
        if (item is null) return;
        SelectedProperty = item;
        if (!IsWideLayout) IsMobileDetailOpen = true;
    }

    [RelayCommand]
    private void BackToList() => IsMobileDetailOpen = false;

    public void Refresh()
    {
        var previousId = SelectedProperty?.Model.Id;
        var cur = _repository.GetSettings().CurrencySymbol;
        var allUnits = _repository.GetUnits();

        var filtered = _repository.GetProperties()
            .Where(p => string.IsNullOrWhiteSpace(SearchQuery) ||
                        p.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        p.Address.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase) ||
                        p.CityStateZip.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
            .ToList();

        Properties.Clear();
        foreach (var prop in filtered)
        {
            var propUnits = allUnits.Where(u => u.PropertyId == prop.Id).ToList();
            var occupied = propUnits.Count(u => u.Status == UnitStatus.Occupied);
            var potential = propUnits.Sum(u => u.MonthlyRent);
            Properties.Add(new PropertyListItem(prop, propUnits.Count, occupied, potential, cur));
        }

        SelectedProperty = Properties.FirstOrDefault(p => p.Model.Id == previousId)
                           ?? Properties.FirstOrDefault();
    }

    private void LoadUnitsForSelected()
    {
        SelectedPropertyUnits.Clear();
        if (SelectedProperty is null)
            return;

        var cur = _repository.GetSettings().CurrencySymbol;
        var tenants = _repository.GetTenants();
        var units = _repository.GetUnits(SelectedProperty.Model.Id);

        foreach (var unit in units)
        {
            var tenant = tenants.FirstOrDefault(t => t.UnitId == unit.Id);
            SelectedPropertyUnits.Add(new UnitListItem(
                unit,
                tenant?.FullName ?? "Vacant",
                cur));
        }
    }

    [RelayCommand]
    private void ToggleAddProperty() => IsAddingProperty = !IsAddingProperty;

    [RelayCommand]
    private void SaveNewProperty()
    {
        if (string.IsNullOrWhiteSpace(NewPropertyName) || string.IsNullOrWhiteSpace(NewPropertyAddress))
            return;

        var prop = new Property
        {
            Name = NewPropertyName.Trim(),
            Address = NewPropertyAddress.Trim(),
            CityStateZip = string.IsNullOrWhiteSpace(NewPropertyCityZip) ? "Austin, TX" : NewPropertyCityZip.Trim(),
            Type = NewPropertyType
        };

        _repository.AddProperty(prop);
        NewPropertyName = string.Empty;
        NewPropertyAddress = string.Empty;
        NewPropertyCityZip = string.Empty;
        IsAddingProperty = false;
        SelectedProperty = Properties.FirstOrDefault(p => p.Model.Id == prop.Id);
    }

    [RelayCommand]
    private void ToggleAddUnit() => IsAddingUnit = !IsAddingUnit;

    [RelayCommand]
    private void SaveNewUnit()
    {
        if (SelectedProperty is null || string.IsNullOrWhiteSpace(NewUnitNumber))
            return;

        decimal.TryParse(NewUnitRent, out var rent);
        int.TryParse(NewUnitBedrooms, out var beds);
        int.TryParse(NewUnitSqFt, out var sqft);

        var unit = new Unit
        {
            PropertyId = SelectedProperty.Model.Id,
            UnitNumber = NewUnitNumber.Trim(),
            Bedrooms = Math.Max(0, beds),
            Bathrooms = beds > 1 ? 2 : 1,
            SquareFeet = sqft > 0 ? sqft : 850,
            MonthlyRent = rent > 0 ? rent : 1500m,
            Status = UnitStatus.Vacant
        };

        _repository.AddUnit(unit);
        NewUnitNumber = string.Empty;
        IsAddingUnit = false;
    }
}

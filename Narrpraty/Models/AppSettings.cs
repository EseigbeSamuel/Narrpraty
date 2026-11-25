namespace Narrpraty.Models;

public sealed class AppSettings
{
    public string PortfolioName { get; set; } = "Narrpraty Portfolio";
    public string CurrencySymbol { get; set; } = "$";
    public ThemePreference Theme { get; set; } = ThemePreference.System;
}

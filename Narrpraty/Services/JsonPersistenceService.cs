using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Narrpraty.Models;

namespace Narrpraty.Services;

public sealed class PortfolioSnapshot
{
    public List<Property> Properties { get; set; } = [];
    public List<Unit> Units { get; set; } = [];
    public List<Tenant> Tenants { get; set; } = [];
    public List<RentPayment> Payments { get; set; } = [];
    public List<MaintenanceTicket> Tickets { get; set; } = [];
    public AppSettings Settings { get; set; } = new();
}

[JsonSerializable(typeof(PortfolioSnapshot))]
[JsonSourceGenerationOptions(WriteIndented = true)]
internal sealed partial class PortfolioJsonContext : JsonSerializerContext
{
}

public sealed class JsonPersistenceService
{
    private readonly string? _filePath;

    public bool IsFilePersistenceAvailable { get; }

    public JsonPersistenceService()
    {
        try
        {
            var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(baseDir))
            {
                var appDir = Path.Combine(baseDir, "Narrpraty");
                Directory.CreateDirectory(appDir);
                _filePath = Path.Combine(appDir, "portfolio.json");
                IsFilePersistenceAvailable = true;
            }
        }
        catch
        {
            _filePath = null;
            IsFilePersistenceAvailable = false;
        }
    }

    public PortfolioSnapshot? Load()
    {
        if (!IsFilePersistenceAvailable || _filePath is null || !File.Exists(_filePath))
            return null;

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize(json, PortfolioJsonContext.Default.PortfolioSnapshot);
        }
        catch
        {
            return null;
        }
    }

    public void Save(PortfolioSnapshot snapshot)
    {
        if (!IsFilePersistenceAvailable || _filePath is null)
            return;

        try
        {
            var json = JsonSerializer.Serialize(snapshot, PortfolioJsonContext.Default.PortfolioSnapshot);
            File.WriteAllText(_filePath, json);
        }
        catch
        {
            // Ignore write errors on restricted platforms (e.g. Browser WASM)
        }
    }

    public void Clear()
    {
        if (!IsFilePersistenceAvailable || _filePath is null)
            return;

        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
        catch
        {
            // Ignore delete errors on restricted platforms
        }
    }
}

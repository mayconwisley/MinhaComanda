using System.Text.Json;
using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Infrastructure;

public sealed class JsonTabRepository : ITabRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string _filePath = Path.Combine(FileSystem.AppDataDirectory, "tabs.json");
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(_filePath)) return [];
            await using var stream = File.OpenRead(_filePath);
            return await JsonSerializer.DeserializeAsync<List<TabSnapshot>>(stream, JsonOptions, cancellationToken) ?? [];
        }
        finally { _gate.Release(); }
    }

    public async Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var tabs = await GetAllAsync(cancellationToken);
        return tabs.FirstOrDefault(tab => tab.Id == id);
    }

    public async Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var tabs = await ReadAllAsync(cancellationToken);
            var index = tabs.FindIndex(existing => existing.Id == tab.Id);
            if (index < 0) tabs.Add(tab); else tabs[index] = tab;

            await WriteAllAsync(tabs, cancellationToken);
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var tabs = await ReadAllAsync(cancellationToken);
            if (tabs.RemoveAll(tab => tab.Id == id) == 0) return false;
            await WriteAllAsync(tabs, cancellationToken);
            return true;
        }
        finally { _gate.Release(); }
    }

    private async Task WriteAllAsync(List<TabSnapshot> tabs, CancellationToken cancellationToken)
    {
        var temporaryPath = $"{_filePath}.tmp";
        await using (var stream = File.Create(temporaryPath))
            await JsonSerializer.SerializeAsync(stream, tabs, JsonOptions, cancellationToken);
        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private async Task<List<TabSnapshot>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath)) return [];

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<TabSnapshot>>(stream, JsonOptions, cancellationToken) ?? [];
    }
}

using System.Text.Json;

namespace Focus.Api;

public interface IFocusStore
{
    Task<T> ReadAsync<T>(Func<FocusData, T> read);
    Task<T> WriteAsync<T>(Func<FocusData, T> change);
}

public sealed class FocusStore : IFocusStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _path;
    private FocusData _data;

    public FocusStore(IConfiguration configuration, IHostEnvironment environment)
        : this(ResolvePath(configuration, environment)) { }

    public FocusStore(string path)
    {
        _path = path;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        _data = File.Exists(_path)
            ? JsonSerializer.Deserialize<FocusData>(File.ReadAllText(_path), JsonOptions)
                ?? throw new InvalidDataException("O arquivo de dados está vazio.")
            : new FocusData();
    }

    private static string ResolvePath(IConfiguration configuration, IHostEnvironment environment)
    {
        var configured = configuration["FocusDataFile"] ?? Path.Combine("data", "focus.json");
        return Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(environment.ContentRootPath, configured);
    }

    public async Task<T> ReadAsync<T>(Func<FocusData, T> read)
    {
        await _gate.WaitAsync();
        try { return read(_data); }
        finally { _gate.Release(); }
    }

    public async Task<T> WriteAsync<T>(Func<FocusData, T> change)
    {
        await _gate.WaitAsync();
        try
        {
            // A failed write must leave both the file and in-memory state untouched.
            var candidate = JsonSerializer.Deserialize<FocusData>(JsonSerializer.Serialize(_data, JsonOptions), JsonOptions)!;
            var result = change(candidate);
            var temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(candidate, JsonOptions));
                await ReplaceWithRetryAsync(temp, _path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            _data = candidate;
            return result;
        }
        finally { _gate.Release(); }
    }

    private static async Task ReplaceWithRetryAsync(string source, string destination)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(source, destination, true);
                return;
            }
            catch (Exception ex) when (attempt < 6 && ex is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(50 * attempt);
            }
        }
    }
}

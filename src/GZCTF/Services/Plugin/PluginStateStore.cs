using System.Text.Json;
using System.Text.Json.Serialization;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Persists per-plugin enabled state in a small JSON file so the setting survives restarts.
/// Unknown plugins default to enabled.
/// </summary>
internal sealed class PluginStateStore
{
    private sealed class StateFile
    {
        [JsonPropertyName("plugins")]
        public Dictionary<string, bool> Plugins { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly object _lock = new();
    private readonly string _path;
    private readonly Dictionary<string, bool> _states = new(StringComparer.OrdinalIgnoreCase);

    public PluginStateStore(string path)
    {
        _path = path;
        Load();
    }

    public string Path => _path;

    public string? LastError { get; private set; }

    public bool IsEnabled(string id)
    {
        lock (_lock)
            return !_states.TryGetValue(id, out var enabled) || enabled;
    }

    public void SetEnabled(string id, bool enabled)
    {
        lock (_lock)
        {
            _states[id] = enabled;
            Save();
        }
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_path))
                return;

            var state = JsonSerializer.Deserialize<StateFile>(File.ReadAllText(_path), JsonOptions);
            if (state?.Plugins is null)
                return;

            foreach (var (id, enabled) in state.Plugins)
                _states[id] = enabled;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }

    private void Save()
    {
        try
        {
            var directory = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory))
                System.IO.Directory.CreateDirectory(directory);

            var temporary = _path + ".tmp";
            var state = new StateFile
            {
                Plugins = new Dictionary<string, bool>(_states, StringComparer.OrdinalIgnoreCase)
            };
            File.WriteAllText(temporary, JsonSerializer.Serialize(state, JsonOptions));
            File.Move(temporary, _path, true);
            LastError = null;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }
    }
}

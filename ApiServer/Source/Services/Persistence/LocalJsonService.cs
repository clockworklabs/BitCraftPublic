using System.Collections.Concurrent;
using Newtonsoft.Json;

namespace ApiServer.Services.Persistence;

public class LocalJsonService
{
    private const string FilePath = "DevIdentityCache.json";
    private readonly ConcurrentDictionary<string, SerializedIdentity> _identityByEmail = new();
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    #region Constructor

    public LocalJsonService()
    {
        LoadFromDisk();
    }

    #endregion

    #region Private Methods

    private void LoadFromDisk()
    {
        if (!File.Exists(FilePath))
        {
            return;
        }

        var json = File.ReadAllText(FilePath);
        var identityByEmail = JsonConvert.DeserializeObject<Dictionary<string, SerializedIdentity>>(json);
        foreach (var kvp in identityByEmail!)
        {
            _identityByEmail.TryAdd(kvp.Key, kvp.Value);
        }
    }

    private async Task SaveToDiskAsync()
    {
        await _fileLock.WaitAsync();
        try
        {
            await File.WriteAllTextAsync(FilePath, JsonConvert.SerializeObject(_identityByEmail, Formatting.Indented));
        }
        finally
        {
            _fileLock.Release();
        }
    }

    #endregion

    #region Public Methods

    public bool TryGetIdentity(string email, out string identity, out string authToken)
    {
        if (_identityByEmail.TryGetValue(email, out var serializedIdentity))
        {
            identity = serializedIdentity.Identity;
            authToken = serializedIdentity.Token;

            return true;
        }

        identity = string.Empty;
        authToken = string.Empty;
        return false;
    }

    public async Task AddIdentityAsync(string email, string identity, string authToken)
    {
        _identityByEmail.TryAdd(email, new SerializedIdentity
        {
            Identity = identity,
            Token = authToken
        });

        await SaveToDiskAsync();
    }

    #endregion

    #region Inner Types

    private struct SerializedIdentity
    {
        public string Identity { get; set; }
        public string Token { get; set; }
    }

    #endregion
}
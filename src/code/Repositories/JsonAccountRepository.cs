using System.Text.Json;
using BankApi.Models;

namespace BankApi.Repositories;

/// <summary>
/// Repositorio de cuentas bancarias con persistencia en archivo JSON.
/// Soporta concurrencia mediante SemaphoreSlim.
/// </summary>
public class JsonAccountRepository : IAccountRepository
{
    private readonly string _filePath;
    private List<Account> _accounts;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions;

    public JsonAccountRepository(string filePath)
    {
        _filePath = filePath;
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
        _accounts = new List<Account>();
        InitializeAsync().Wait();
    }

    private async Task InitializeAsync()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (File.Exists(_filePath))
        {
            await LoadDataAsync();
        }
        else
        {
            await SeedDataAsync();
        }
    }

    private async Task LoadDataAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var json = await File.ReadAllTextAsync(_filePath);
            var data = JsonSerializer.Deserialize<AccountData>(json, _jsonOptions);
            _accounts = data?.Accounts ?? new List<Account>();
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task SaveDataAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var data = new AccountData { Accounts = _accounts };
            var json = JsonSerializer.Serialize(data, _jsonOptions);
            await File.WriteAllTextAsync(_filePath, json);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task SeedDataAsync()
    {
        var now = DateTime.UtcNow;
        _accounts = new List<Account>
        {
            new Account
            {
                Id = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890"),
                AccountNumber = "100001",
                OwnerName = "Juan Pérez",
                Balance = 5000.00m,
                Currency = "USD",
                Status = "Active",
                CreatedAt = now,
                UpdatedAt = null
            },
            new Account
            {
                Id = Guid.Parse("b2c3d4e5-f6a7-8901-bcde-f12345678901"),
                AccountNumber = "100002",
                OwnerName = "María García",
                Balance = 2500.50m,
                Currency = "EUR",
                Status = "Active",
                CreatedAt = now,
                UpdatedAt = null
            },
            new Account
            {
                Id = Guid.Parse("c3d4e5f6-a7b8-9012-cdef-123456789012"),
                AccountNumber = "100003",
                OwnerName = "Carlos López",
                Balance = 10000.00m,
                Currency = "USD",
                Status = "Active",
                CreatedAt = now,
                UpdatedAt = null
            }
        };

        await SaveDataAsync();
    }

    public async Task<List<Account>> GetAllAsync()
    {
        await _lock.WaitAsync();
        try
        {
            return _accounts.ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Account?> GetByIdAsync(Guid id)
    {
        await _lock.WaitAsync();
        try
        {
            return _accounts.FirstOrDefault(a => a.Id == id);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Account> CreateAsync(Account account)
    {
        await _lock.WaitAsync();
        try
        {
            account.Id = account.Id == Guid.Empty ? Guid.NewGuid() : account.Id;
            account.CreatedAt = DateTime.UtcNow;
            account.UpdatedAt = null;
            _accounts.Add(account);
        }
        finally
        {
            _lock.Release();
        }

        await SaveDataAsync();
        return account;
    }

    public async Task<Account?> UpdateAsync(Guid id, Account account)
    {
        await _lock.WaitAsync();
        Account? existingAccount;
        try
        {
            existingAccount = _accounts.FirstOrDefault(a => a.Id == id);
            if (existingAccount == null)
                return null;

            existingAccount.OwnerName = account.OwnerName ?? existingAccount.OwnerName;
            existingAccount.Status = account.Status ?? existingAccount.Status;
            existingAccount.Balance = account.Balance;
            existingAccount.Currency = account.Currency ?? existingAccount.Currency;
            existingAccount.UpdatedAt = DateTime.UtcNow;
        }
        finally
        {
            _lock.Release();
        }

        await SaveDataAsync();
        return existingAccount;
    }

    public async Task SaveChangesAsync()
    {
        await SaveDataAsync();
    }

    private class AccountData
    {
        public List<Account> Accounts { get; set; } = new();
    }
}
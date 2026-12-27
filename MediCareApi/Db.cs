using Npgsql;
using System.Security.Cryptography;

namespace MediCareApi;

/// <summary>Połączenie z bazą, hasła, auth-key, walidacja PESEL.</summary>
public static class Db
{
    public static string ConnectionString
    {
        get
        {
            var raw = Environment.GetEnvironmentVariable("DATABASE_URL")
                ?? throw new InvalidOperationException("DATABASE_URL nie jest ustawione");
            // compose podaje URL (postgresql://user:pass@db:5432/baza) — Npgsql chce format key=value
            if (raw.StartsWith("postgres://") || raw.StartsWith("postgresql://"))
            {
                var uri = new Uri(raw);
                var creds = uri.UserInfo.Split(':');
                return $"Host={uri.Host};Port={uri.Port};Username={creds[0]};" +
                       $"Password={(creds.Length > 1 ? Uri.UnescapeDataString(creds[1]) : "")};" +
                       $"Database={uri.AbsolutePath.TrimStart('/')}";
            }
            return raw;
        }
    }

    public static async Task<NpgsqlConnection> OpenAsync()
    {
        var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();
        return conn;
    }

    // PBKDF2-SHA256, 100k iteracji, losowa sól — format: pbkdf2_sha256$iter$salt$hash
    public static string HashPassword(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2_sha256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2_sha256") return false;
        byte[] salt = Convert.FromBase64String(parts[2]);
        byte[] expected = Convert.FromBase64String(parts[3]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, int.Parse(parts[1]), HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    // 16 bajtów -> 32 znaki hex, dokładnie wg definicji Auth-KEY z IO.md
    public static string NewAuthKey() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    /// <summary>Zwraca id użytkownika dla ważnego auth-key albo null.</summary>
    public static async Task<int?> UserIdFromKeyAsync(NpgsqlConnection conn, string? authKey)
    {
        if (string.IsNullOrWhiteSpace(authKey) || authKey.Length != 32) return null;
        await using var cmd = new NpgsqlCommand(
            "SELECT user_id FROM auth_keys WHERE key = @k AND expires_at > now()", conn);
        cmd.Parameters.AddWithValue("k", authKey);
        var res = await cmd.ExecuteScalarAsync();
        return res is int id ? id : null;
    }

    // Prefiks numeru skierowania -> specjalizacja (umowa kursowa: "oku", "der", ...)
    public static readonly Dictionary<string, string> PrefixToSpecialty = new(StringComparer.Ordinal)
    {
        ["kar"] = "Kardiologia",
        ["ort"] = "Ortopedia",
        ["neu"] = "Neurologia",
        ["der"] = "Dermatologia",
        ["oku"] = "Okulista",
    };

    // Pełna walidacja sumy kontrolnej PESEL (wagi 1,3,7,9,1,3,7,9,1,3)
    public static bool IsValidPesel(string? pesel)
    {
        if (string.IsNullOrEmpty(pesel) || pesel.Length != 11 || !pesel.All(char.IsDigit)) return false;
        int[] w = { 1, 3, 7, 9, 1, 3, 7, 9, 1, 3 };
        int sum = 0;
        for (int i = 0; i < 10; i++) sum += w[i] * (pesel[i] - '0');
        return (10 - sum % 10) % 10 == pesel[10] - '0';
    }
}

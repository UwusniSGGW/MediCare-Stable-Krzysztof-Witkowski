using System.Text.Json.Serialization;

namespace MediCareApi.Models;

// --- żądania (binding z JSON jest case-insensitive: "imie" -> Imie) ---

public record LoginRequest(string Login, string Haslo);

public record RegisterRequest(
    [property: JsonPropertyName("imie")] string Imie,
    [property: JsonPropertyName("nazwisko")] string Nazwisko,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("pesel")] string Pesel,
    [property: JsonPropertyName("data_ur")] string DataUr,
    [property: JsonPropertyName("tel")] string Tel,
    [property: JsonPropertyName("haslo")] string Haslo,
    [property: JsonPropertyName("login")] string Login);

public record EditRequest(
    [property: JsonPropertyName("auth-key")] string AuthKey,
    [property: JsonPropertyName("imie")] string Imie,
    [property: JsonPropertyName("nazwisko")] string Nazwisko,
    [property: JsonPropertyName("email")] string Email,
    [property: JsonPropertyName("pesel")] string? Pesel,
    [property: JsonPropertyName("data_ur")] string DataUr,
    [property: JsonPropertyName("tel")] string Tel,
    [property: JsonPropertyName("haslo")] string? Haslo,
    [property: JsonPropertyName("login")] string Login);

public record AuthKeyBody([property: JsonPropertyName("auth-key")] string AuthKey);
public record ReferralRegisterBody([property: JsonPropertyName("auth-key")] string AuthKey,
                                   [property: JsonPropertyName("nr_skier")] string NrSkier);
public record ReserveBody([property: JsonPropertyName("auth-key")] string AuthKey,
                          [property: JsonPropertyName("slot_id")] int SlotId,
                          [property: JsonPropertyName("nr_skier")] string NrSkier);

// --- odpowiedzi ---

public record AuthKeyResponse([property: JsonPropertyName("auth-key")] string AuthKey);

public record ReferralIdsResponse(
    [property: JsonPropertyName("status_code")] int StatusCode,
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("id_s")] int[] IdS);

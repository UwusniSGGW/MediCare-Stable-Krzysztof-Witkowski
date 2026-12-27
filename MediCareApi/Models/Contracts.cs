using System.Text.Json.Serialization;

namespace MediCareApi.Models;

// --- żądania (binding z JSON jest case-insensitive: "imie" -> Imie) ---

public record LoginRequest(string Login, string Haslo);

public record RegisterRequest(
    string Imie, string Nazwisko, string Email, string Pesel,
    string DataUr, string Tel, string Haslo, string Login);

public record EditRequest(
    string AuthKey, string Imie, string Nazwisko, string Email, string Pesel,
    string DataUr, string Tel, string? Haslo, string Login);

public record AuthKeyBody(string AuthKey);
public record ReferralRegisterBody(string AuthKey, string NrSkier);
public record ReserveBody(string AuthKey, int SlotId, string NrSkier);

// --- odpowiedzi ---

public record AuthKeyResponse([property: JsonPropertyName("auth-key")] string AuthKey);

public record ReferralIdsResponse(int StatusCode, int Total, int[] IdS);

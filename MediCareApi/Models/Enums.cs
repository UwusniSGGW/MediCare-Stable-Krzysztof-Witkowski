namespace MediCareApi.Models;

/// <summary>Kody odpowiedzi: 0 = OK, dodatnie = błąd (szczegóły w "message").</summary>
public enum StatusCode
{
    Ok = 0,
    Validation = 1,
    Auth = 2,
    Conflict = 3,
    NotFound = 4,
}

using Microsoft.AspNetCore.Mvc;
using Npgsql;
using MediCareApi;
using MediCareApi.Models;
using Status = MediCareApi.Models.StatusCode;

[ApiController]
[Route("api")]
public class FacilitiesController : ControllerBase
{
    // GET /api/facilities/{id}?auth-key=...  ->  {status_code, data: {id, nazwa, adres, lokalizacja}}
    [HttpGet("facilities/{id:int}")]
    public async Task<IActionResult> Facility(int id, [FromQuery(Name = "auth-key")] string? authKey)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        await using var cmd = new NpgsqlCommand(
            "SELECT h.id, h.name, h.address, rg.name FROM hospitals h " +
            "JOIN regions rg ON rg.id = h.region_id WHERE h.id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync())
            return Ok(new { status_code = (int)Status.NotFound, message = "Nie ma takiej placówki" });
        return Ok(new
        {
            status_code = (int)Status.Ok,
            data = new
            {
                id = r.GetInt32(0),
                nazwa = r.GetString(1),
                adres = r.GetString(2),
                lokalizacja = r.GetString(3),
            }
        });
    }

    // GET /api/doctors/{id}?auth-key=...  ->  {status_code, data: {id, imie, nazwisko, specjalizacja, placowka}}
    [HttpGet("doctors/{id:int}")]
    public async Task<IActionResult> Doctor(int id, [FromQuery(Name = "auth-key")] string? authKey)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        await using var cmd = new NpgsqlCommand(
            "SELECT d.id, d.name, d.surname, s.name, h.name FROM doctors d " +
            "JOIN specialties s ON s.id = d.specialty_id " +
            "JOIN hospitals h ON h.id = d.hospital_id " +
            "WHERE d.id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync())
            return Ok(new { status_code = (int)Status.NotFound, message = "Nie ma takiego lekarza" });
        return Ok(new
        {
            status_code = (int)Status.Ok,
            data = new
            {
                id = r.GetInt32(0),
                imie = r.GetString(1),
                nazwisko = r.GetString(2),
                specjalizacja = r.GetString(3),
                placowka = r.GetString(4),
            }
        });
    }
}

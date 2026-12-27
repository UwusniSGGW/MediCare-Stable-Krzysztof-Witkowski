using Microsoft.AspNetCore.Mvc;
using Npgsql;
using MediCareApi;
using MediCareApi.Models;
using Status = MediCareApi.Models.StatusCode;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    // GET /api/appointments/search?auth-key=...&lokalizacja=Ursynów&data_od=...&data_do=...&nr_skier=...
    // Zwraca wolne terminy posortowane rosnąco po dacie (najbliższe pierwsze).
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery(Name = "auth-key")] string? authKey,
        [FromQuery] string? lokalizacja,
        [FromQuery(Name = "data_od")] string? dataOd,
        [FromQuery(Name = "data_do")] string? dataDo,
        [FromQuery(Name = "nr_skier")] string? nrSkier)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        DateOnly od = DateOnly.FromDateTime(DateTime.Today);
        DateOnly do_ = od.AddDays(30);
        if (!string.IsNullOrWhiteSpace(dataOd) && !DateOnly.TryParse(dataOd, out od))
            return Ok(new { status_code = (int)Status.Validation, message = "data_od: format RRRR-MM-DD" });
        if (!string.IsNullOrWhiteSpace(dataDo) && !DateOnly.TryParse(dataDo, out do_))
            return Ok(new { status_code = (int)Status.Validation, message = "data_do: format RRRR-MM-DD" });

        int? specialtyId = null;
        if (!string.IsNullOrWhiteSpace(nrSkier))
        {
            string prefix = nrSkier.Trim().ToLowerInvariant();
            prefix = prefix.Length >= 3 ? prefix[..3] : prefix;
            if (!Db.PrefixToSpecialty.TryGetValue(prefix, out var specName))
                return Ok(new { status_code = (int)Status.Validation, message = "Nieznany prefiks numeru skierowania" });
            await using var sc = new NpgsqlCommand("SELECT id FROM specialties WHERE name = @s", conn);
            sc.Parameters.AddWithValue("s", specName);
            specialtyId = await sc.ExecuteScalarAsync() as int?;
            if (specialtyId == null)
                return Ok(new { status_code = (int)Status.NotFound, message = "Nieznana specjalizacja" });
        }

        await using var cmd = new NpgsqlCommand(
            "SELECT a.id, h.name, h.address, rg.name, s.name, d.name, d.surname, a.start_date " +
            "FROM appointments a " +
            "JOIN hospitals h ON h.id = a.hospital_id " +
            "JOIN regions rg ON rg.id = h.region_id " +
            "JOIN specialties s ON s.id = a.specialty_id " +
            "LEFT JOIN doctors d ON d.id = a.doctor_id " +
            "JOIN statuses st ON st.id = a.status_id " +
            "WHERE st.name = 'available' " +
            "AND a.start_date >= @od AND a.start_date < @do " +
            "AND (@rg = '' OR rg.name ILIKE '%' || @rg || '%') " +
            "AND (@spec = 0 OR a.specialty_id = @spec) " +
            "ORDER BY a.start_date ASC LIMIT 200", conn);
        cmd.Parameters.AddWithValue("od", od.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("do", do_.AddDays(1).ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("rg", (string?)lokalizacja ?? "");
        cmd.Parameters.AddWithValue("spec", specialtyId ?? 0);

        var terminy = new List<object>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            terminy.Add(new
            {
                id = r.GetInt32(0),
                placowka = r.GetString(1),
                adres = r.GetString(2),
                lokalizacja = r.GetString(3),
                specjalizacja = r.GetString(4),
                lekarz = r.IsDBNull(5) ? null : $"{r.GetString(5)} {r.GetString(6)}",
                termin = r.GetFieldValue<DateTime>(7).ToString("yyyy-MM-dd HH:mm"),
            });
        }
        return Ok(new { status_code = (int)Status.Ok, terminy });
    }

    // POST /api/appointments/reserve  {auth-key, slot_id, nr_skier}
    // Transakcyjnie: blokujemy podwójną rezerwację (status available -> booked)
    // i oznaczamy skierowanie jako wykorzystane.
    [HttpPost("reserve")]
    public async Task<IActionResult> Reserve([FromBody] ReserveBody req)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, req.AuthKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            int referralId;
            await using (var rc = new NpgsqlCommand(
                "SELECT id, is_used FROM referrals WHERE number = @n AND patient_id = @u FOR UPDATE", conn, tx))
            {
                rc.Parameters.AddWithValue("n", (req.NrSkier ?? "").Trim().ToLowerInvariant());
                rc.Parameters.AddWithValue("u", uid.Value);
                await using var rr = await rc.ExecuteReaderAsync();
                if (!await rr.ReadAsync())
                    return Ok(new { status_code = (int)Status.NotFound, message = "Zarejestruj najpierw to skierowanie" });
                referralId = rr.GetInt32(0);
                if (rr.GetBoolean(1))
                    return Ok(new { status_code = (int)Status.Conflict, message = "To skierowanie zostało już wykorzystane" });
            }

            await using var up = new NpgsqlCommand(
                "UPDATE appointments SET status_id = (SELECT id FROM statuses WHERE name = 'booked'), " +
                "referral_id = @r " +
                "WHERE id = @slot AND status_id = (SELECT id FROM statuses WHERE name = 'available') " +
                "AND start_date > now()", conn, tx);
            up.Parameters.AddWithValue("r", referralId);
            up.Parameters.AddWithValue("slot", req.SlotId);
            int rows = await up.ExecuteNonQueryAsync();
            if (rows == 0)
                return Ok(new { status_code = (int)Status.Conflict, message = "Termin jest już zajęty lub był w przeszłości" });

            await using var mark = new NpgsqlCommand(
                "UPDATE referrals SET is_used = true WHERE id = @r", conn, tx);
            mark.Parameters.AddWithValue("r", referralId);
            await mark.ExecuteNonQueryAsync();

            await tx.CommitAsync();
            return Ok(new { status_code = (int)Status.Ok });
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}

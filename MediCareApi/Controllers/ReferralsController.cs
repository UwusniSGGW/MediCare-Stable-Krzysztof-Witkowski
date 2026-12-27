using Microsoft.AspNetCore.Mvc;
using Npgsql;
using MediCareApi;
using MediCareApi.Models;
using Status = MediCareApi.Models.StatusCode;

[ApiController]
[Route("api/referrals")]
public class ReferralsController : ControllerBase
{
    // GET /api/referrals?auth-key=...&page=0&count=20  ->  {status_code, total, id_s: [id,...]}
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery(Name = "auth-key")] string? authKey,
        [FromQuery] int page = 0,
        [FromQuery] int count = 20)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });
        if (page < 0 || count < 1 || count > 100)
            return Ok(new { status_code = (int)Status.Validation, message = "page >= 0, count 1-100" });

        await using var tc = new NpgsqlCommand("SELECT count(*) FROM referrals WHERE patient_id = @u", conn);
        tc.Parameters.AddWithValue("u", uid.Value);
        int total = (int)(long)(await tc.ExecuteScalarAsync())!;

        await using var cmd = new NpgsqlCommand(
            "SELECT id FROM referrals WHERE patient_id = @u ORDER BY id LIMIT @c OFFSET @o", conn);
        cmd.Parameters.AddWithValue("u", uid.Value);
        cmd.Parameters.AddWithValue("c", count);
        cmd.Parameters.AddWithValue("o", page * count);
        var ids = new List<int>();
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) ids.Add(r.GetInt32(0));

        return Ok(new ReferralIdsResponse((int)Status.Ok, total, ids.ToArray()));
    }

    // GET /api/referrals/{id}?auth-key=...  ->  {status_code, data: {...}}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, [FromQuery(Name = "auth-key")] string? authKey)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        await using var cmd = new NpgsqlCommand(
            "SELECT rf.id, rf.number, s.name, rf.issue_date, rf.is_used " +
            "FROM referrals rf JOIN specialties s ON s.id = rf.specialty_id " +
            "WHERE rf.id = @id AND rf.patient_id = @u", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.Parameters.AddWithValue("u", uid.Value);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync())
            return Ok(new { status_code = (int)Status.NotFound, message = "Nie ma takiego skierowania" });
        return Ok(new
        {
            status_code = (int)Status.Ok,
            data = new
            {
                id = r.GetInt32(0),
                number = r.IsDBNull(1) ? null : r.GetString(1),
                specjalizacja = r.GetString(2),
                data_wystawienia = r.GetFieldValue<DateOnly>(3).ToString("yyyy-MM-dd"),
                wykorzystane = r.GetBoolean(4),
            }
        });
    }

    // POST /api/referrals  {auth-key, nr_skier}  ->  {status_code, data}
    // Numer: 3 litery specjalizacji + min. 6 znaków (np. "oku123456").
    [HttpPost]
    public async Task<IActionResult> Register([FromBody] ReferralRegisterBody req)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, req.AuthKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        string nr = (req.NrSkier ?? "").Trim().ToLowerInvariant();
        if (nr.Length < 9 || !nr.All(char.IsLetterOrDigit) || !nr.All(char.IsAscii))
            return Ok(new { status_code = (int)Status.Validation, message = "Numer skierowania: 3 litery + min. 6 znaków, np. oku123456" });

        string prefix = nr[..3];
        if (!Db.PrefixToSpecialty.TryGetValue(prefix, out var specialty))
            return Ok(new { status_code = (int)Status.Validation, message = "Nieznany prefiks specjalizacji (dozwolone: kar, ort, neu, der, oku)" });

        await using var chk = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM referrals WHERE number = @n AND patient_id = @u)", conn);
        chk.Parameters.AddWithValue("n", nr);
        chk.Parameters.AddWithValue("u", uid.Value);
        if ((bool)(await chk.ExecuteScalarAsync())!)
            return Ok(new { status_code = (int)Status.Conflict, message = "To skierowanie jest już zarejestrowane" });

        int specialtyId;
        await using (var sc = new NpgsqlCommand("SELECT id FROM specialties WHERE name = @s", conn))
        {
            sc.Parameters.AddWithValue("s", specialty);
            var sid = await sc.ExecuteScalarAsync();
            if (sid == null) return Ok(new { status_code = (int)Status.NotFound, message = "Nieznana specjalizacja" });
            specialtyId = (int)sid;
        }

        await using var ins = new NpgsqlCommand(
            "INSERT INTO referrals (patient_id, specialty_id, number) VALUES (@u, @s, @n) RETURNING id, issue_date", conn);
        ins.Parameters.AddWithValue("u", uid.Value);
        ins.Parameters.AddWithValue("s", specialtyId);
        ins.Parameters.AddWithValue("n", nr);
        await using var ir = await ins.ExecuteReaderAsync();
        await ir.ReadAsync();
        int newId = ir.GetInt32(0);
        DateOnly issue = await ir.GetFieldValueAsync<DateOnly>(1);
        await ir.DisposeAsync();

        return Ok(new
        {
            status_code = (int)Status.Ok,
            data = new
            {
                id = newId,
                number = nr,
                specjalizacja = specialty,
                data_wystawienia = issue.ToString("yyyy-MM-dd"),
                wykorzystane = false,
            }
        });
    }
}

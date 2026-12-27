using Microsoft.AspNetCore.Mvc;
using Npgsql;
using MediCareApi;
using MediCareApi.Models;
using Status = MediCareApi.Models.StatusCode;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    // POST /api/auth/login  {login, haslo}  ->  {"auth-key": "..."} albo null
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Login) || string.IsNullOrWhiteSpace(req.Haslo))
            return Ok(new { status_code = (int)Status.Validation, message = "Podaj login i hasło" });

        await using var conn = await Db.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id, password_hash FROM users WHERE login = @l OR lower(email) = @l", conn);
        cmd.Parameters.AddWithValue("l", req.Login.Trim().ToLowerInvariant());
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return new OkObjectResult(null);
        int userId = r.GetInt32(0);
        string hash = r.GetString(1);
        await r.DisposeAsync();

        if (!Db.VerifyPassword(req.Haslo, hash)) return new OkObjectResult(null);

        string key = Db.NewAuthKey();
        await using var ins = new NpgsqlCommand(
            "INSERT INTO auth_keys (key, user_id, expires_at) VALUES (@k, @u, now() + interval '7 days')", conn);
        ins.Parameters.AddWithValue("k", key);
        ins.Parameters.AddWithValue("u", userId);
        await ins.ExecuteNonQueryAsync();

        return Ok(new AuthKeyResponse(key));
    }

    // POST /api/auth/register  ->  {"status_code": 0} lub błąd z "message"
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        string? err = null;
        if (string.IsNullOrWhiteSpace(req.Imie) || string.IsNullOrWhiteSpace(req.Nazwisko))
            err = "Imię i nazwisko są wymagane";
        else if (string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@'))
            err = "Niepoprawny e-mail";
        else if (!Db.IsValidPesel(req.Pesel))
            err = "Niepoprawny PESEL";
        else if (!DateOnly.TryParse(req.DataUr, out _))
            err = "Niepoprawna data urodzenia (format: RRRR-MM-DD)";
        else if (string.IsNullOrWhiteSpace(req.Tel))
            err = "Podaj numer telefonu";
        else if (string.IsNullOrWhiteSpace(req.Login) || req.Login.Trim().Length < 3)
            err = "Login musi mieć min. 3 znaki";
        else if (string.IsNullOrWhiteSpace(req.Haslo) || req.Haslo.Length < 8)
            err = "Hasło musi mieć min. 8 znaków";
        if (err != null) return Ok(new { status_code = (int)Status.Validation, message = err });

        await using var conn = await Db.OpenAsync();
        await using var chk = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM users WHERE lower(email)=@e), " +
            "EXISTS(SELECT 1 FROM users WHERE lower(login)=@l), " +
            "EXISTS(SELECT 1 FROM users WHERE pesel=@p)", conn);
        chk.Parameters.AddWithValue("e", req.Email.Trim().ToLowerInvariant());
        chk.Parameters.AddWithValue("l", req.Login.Trim().ToLowerInvariant());
        chk.Parameters.AddWithValue("p", req.Pesel);
        await using var cr = await chk.ExecuteReaderAsync();
        await cr.ReadAsync();
        if (cr.GetBoolean(0)) return Ok(new { status_code = (int)Status.Conflict, message = "Ten e-mail jest już zarejestrowany" });
        if (cr.GetBoolean(1)) return Ok(new { status_code = (int)Status.Conflict, message = "Ten login jest już zajęty" });
        if (cr.GetBoolean(2)) return Ok(new { status_code = (int)Status.Conflict, message = "Ten PESEL jest już zarejestrowany" });
        await cr.DisposeAsync();

        await using var ins = new NpgsqlCommand(
            "INSERT INTO users (name, surname, pesel, email, phone, password_hash, login, data_ur) " +
            "VALUES (@n, @s, @p, @e, @t, @h, @l, @d)", conn);
        ins.Parameters.AddWithValue("n", req.Imie.Trim());
        ins.Parameters.AddWithValue("s", req.Nazwisko.Trim());
        ins.Parameters.AddWithValue("p", req.Pesel);
        ins.Parameters.AddWithValue("e", req.Email.Trim().ToLowerInvariant());
        ins.Parameters.AddWithValue("t", req.Tel.Trim());
        ins.Parameters.AddWithValue("h", Db.HashPassword(req.Haslo));
        ins.Parameters.AddWithValue("l", req.Login.Trim().ToLowerInvariant());
        ins.Parameters.AddWithValue("d", DateOnly.Parse(req.DataUr));
        await ins.ExecuteNonQueryAsync();

        return Ok(new { status_code = (int)Status.Ok });
    }

    // PUT /api/auth/edit  {auth-key, imie, nazwisko, email, pesel, data_ur, tel, [haslo], login}
    [HttpPut("edit")]
    public async Task<IActionResult> Edit([FromBody] EditRequest req)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, req.AuthKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        if (string.IsNullOrWhiteSpace(req.Imie) || string.IsNullOrWhiteSpace(req.Nazwisko))
            return Ok(new { status_code = (int)Status.Validation, message = "Imię i nazwisko są wymagane" });
        if (!string.IsNullOrWhiteSpace(req.Pesel) && !Db.IsValidPesel(req.Pesel))
            return Ok(new { status_code = (int)Status.Validation, message = "Niepoprawny PESEL" });
        if (!string.IsNullOrWhiteSpace(req.Haslo) && req.Haslo.Length < 8)
            return Ok(new { status_code = (int)Status.Validation, message = "Hasło musi mieć min. 8 znaków" });

        await using var cmd = new NpgsqlCommand(
            "UPDATE users SET name=@n, surname=@s, email=@e, phone=@t, login=@l, " +
            "data_ur=COALESCE(@d, data_ur), " +
            "pesel=COALESCE(NULLIF(@p,''), pesel), " +
            "password_hash=COALESCE(@h, password_hash) " +
            "WHERE id=@u", conn);
        cmd.Parameters.AddWithValue("n", req.Imie.Trim());
        cmd.Parameters.AddWithValue("s", req.Nazwisko.Trim());
        cmd.Parameters.AddWithValue("e", req.Email.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("t", req.Tel.Trim());
        cmd.Parameters.AddWithValue("l", req.Login.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue("d", DateOnly.TryParse(req.DataUr, out var d) ? d : (object)DBNull.Value);
        cmd.Parameters.AddWithValue("p", (string?)req.Pesel ?? "");
        cmd.Parameters.AddWithValue("h", string.IsNullOrWhiteSpace(req.Haslo) ? DBNull.Value : Db.HashPassword(req.Haslo));
        cmd.Parameters.AddWithValue("u", uid.Value);
        int rows = await cmd.ExecuteNonQueryAsync();
        return rows > 0
            ? Ok(new { status_code = (int)Status.Ok })
            : Ok(new { status_code = (int)Status.NotFound, message = "Użytkownik nie istnieje" });
    }

    // POST /api/auth/logout  {auth-key}
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] AuthKeyBody req)
    {
        await using var conn = await Db.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM auth_keys WHERE key = @k", conn);
        cmd.Parameters.AddWithValue("k", req.AuthKey ?? "");
        await cmd.ExecuteNonQueryAsync();
        return Ok(new { status_code = (int)Status.Ok });
    }

    // GET /api/auth/me?auth-key=...
    [HttpGet("me")]
    public async Task<IActionResult> Me([FromQuery(Name = "auth-key")] string? authKey)
    {
        await using var conn = await Db.OpenAsync();
        int? uid = await Db.UserIdFromKeyAsync(conn, authKey);
        if (uid == null) return Ok(new { status_code = (int)Status.Auth, message = "Niewłaściwy lub wygasły auth-key" });

        await using var cmd = new NpgsqlCommand(
            "SELECT login, name, surname, email, pesel, data_ur, phone FROM users WHERE id = @u", conn);
        cmd.Parameters.AddWithValue("u", uid.Value);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return Ok(new { status_code = (int)Status.NotFound, message = "Użytkownik nie istnieje" });
        return Ok(new
        {
            status_code = (int)Status.Ok,
            login = r.GetString(0),
            imie = r.GetString(1),
            nazwisko = r.GetString(2),
            email = r.GetString(3),
            pesel = r.GetString(4),
            data_ur = r.IsDBNull(5) ? null : r.GetFieldValue<DateOnly>(5).ToString("yyyy-MM-dd"),
            tel = r.GetString(6),
        });
    }
}

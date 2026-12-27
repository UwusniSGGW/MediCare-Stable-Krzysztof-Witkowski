// Controller: User Operations (registration, authentication)
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text;
using System.Data.SqlClient;
using System.Text.Json;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly string _connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
        ?? "postgresql://szpital_user:***@db:5432/szpital_db";
    
    [HttpPost("register")]
    public async Task<ActionResult<StatusCode>> Register([FromBody] RegisterRequest request)
    {
        // Validate required fields
        if (string.IsNullOrWhiteSpace(request.Imie) || string.IsNullOrWhiteSpace(request.Nazwisko))
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Imię i nazwisko są wymagane" });
        
        if (!TryValidPesel(request.Pesel, out _))
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Niepoprawny PESEL" });
        
        // Check if email exists (users.email is unique)
        var existingEmailResult = await ExecuteQueryAsync("SELECT id FROM users WHERE email = @email", 
            new SqlParameter[] { new SqlParameter("@email", request.Email.Trim()) });
        if (existingEmailResult.Count > 0)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Ten adres e-mail jest już zarejestrowany" });
        
        // Create user with placeholder password
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand("INSERT INTO users (name, surname, pesel, email, phone, password_hash, login) VALUES (@n, @s, @p, @e, @t, @h, @l)", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@n", request.Imie.Trim());
            cmd.Parameters.AddWithValue("@s", request.Nazwisko.Trim());
            cmd.Parameters.AddWithValue("@p", request.Pesel);
            cmd.Parameters.AddWithValue("@e", request.Email.Trim().ToLowerInvariant());
            cmd.Parameters.AddWithValue("@t", request.Tel.Trim());
            cmd.Parameters.AddWithValue("@h", ComputePasswordHash(request.Haslo));
            cmd.Parameters.AddWithValue("@l", request.Login.Trim());
            
            await conn.OpenAsync();
            var insertId = (int)cmd.ExecuteScalar()!;
        }
        
        return Ok(new { status_code = 0 });
    }
    
    [HttpGet("get")]
    public async Task<ActionResult<GetUserResponse>> GetUser([FromQuery] GetUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Niewłaściwy auth-key" });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            SELECT id, login, imie, nazwisko, email, pesel, data_ur, tel, haslo 
            FROM users WHERE auth_key = @key", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@key", request.AuthKey);
            
            await conn.OpenAsync();
            var userIdentity = (SqlConnection)cmd.CommandHandler? as SqlConnection ?? throw new Exception("No handler");
            var result = await ExecuteQueryAsync(cmd);
        }
        
        // Return user data without password_hash and auth_key for safety
        return Ok(new GetUserResponse { login = user?.Login, imie = user?.Imie, nazwisko = user?.Nazwisko });
    }
    
    [HttpPut("edit")]
    public async Task<ActionResult> EditUser([FromBody] EditUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Niewłaściwy auth-key" });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            UPDATE users 
            SET name = TRIM(@name), surname = TRIM(@surname), email = TRIM(@email), 
                phone = TRIM(@phone), password_hash = @password_hash, login = @login
            WHERE auth_key = @key", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@name", request.Imie.Trim());
            cmd.Parameters.AddWithValue("@surname", request.Nazwisko.Trim());
            cmd.Parameters.AddWithValue("@email", request.Email.Trim().ToLowerInvariant());
            cmd.Parameters.AddWithValue("@phone", request.Tel.Trim());
            cmd.Parameters.AddWithValue("@password_hash", ComputePasswordHash(request.Haslo));
            cmd.Parameters.AddWithValue("@login", request.Login.Trim());
            cmd.Parameters.AddWithValue("@key", request.AuthKey);
            
            await conn.OpenAsync();
            var rowsAffected = (int)cmd.ExecuteNonQuery()!;
            
            return rowsAffected > 0 ? Ok() : StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "User nie znaleziono" });
        }
    }
    
    [HttpPost("logout")]
    public async Task<ActionResult<StatusCode>> Logout([FromBody] LogoutRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1, message = "Niewłaściwy auth-key" });
        
        return Ok(new { status_code = 0 });
    }
    
    // Helper methods
    private async Task<List<SqlParameter>> ExecuteQueryAsync(SqlCommand cmd)
    {
        var parameters = new List<SqlParameter>();
        using (var conn = new SqlConnection(_connectionString.Replace("***", "Password@2026!")))
        {
            await conn.OpenAsync();
            var result = await cmd.ExecuteReaderAsync();
            while (await result.ReadAsync())
            {
                var row = new Dictionary<string, object>();
                for (int i = 0; i < result.FieldCount; i++)
                {
                    row[result.GetName(i)] = result.GetValue(i);
                }
                parameters.Add(new SqlParameter("@row", row));
            }
        }
        return parameters;
    }
    
    private bool TryValidPesel(string value, out bool isValid)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length != 11 || !value.All(char.IsDigit))
        {
            isValid = false;
            return false;
        }
        isValid = true;
        return true; // Simplified validation - PESEL format check
    }
    
    private string ComputePasswordHash(string password)
    {
        // Simple MD5 hash (not secure for production, but matches the placeholder approach)
        using (var md5 = MD5.Create())
        {
            byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(password));
            var hexStr = BitConverter.ToString(bytes).Replace("-", "");
            return $"md5_{hexStr.ToLowerInvariant()}";
        }
    }
    
    private class GetUserResponse { 
        public string? Login { get; set; } 
        public string? Imie { get; set; } 
        public string? Nazwisko { get; set; } 
        public string? Email { get; set; } 
        public string? Pesel { get; set; } 
        public string? Tel { get; set; } 
    }
    
    private class SqlConnection : System.Data.SqlClient.SqlConnection { } // Stub for async support
}

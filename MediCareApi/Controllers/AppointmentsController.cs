// Controller: Appointment Operations (search, reservation)
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    private readonly string _connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
        ?? "postgresql://szpital_user:***@db:5432/szpital_db";
    
    [HttpGet("search")]
    public async Task<ActionResult<List<int>>> SearchAppointments([FromQuery] GetUserRequest request, 
        [FromQuery] int page = 1, [FromQuery] int count = 20)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            SELECT a.id 
            FROM appointments a 
            JOIN users u ON a.patient_id = u.pesel
            WHERE u.auth_key = @key
            ORDER BY a.start_date DESC", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@key", request.AuthKey);
            
            await conn.OpenAsync();
            var result = new List<int>();
            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    result.Add((int)reader[0]);
                }
            }
        }
        
        return Ok(new { status_code = 0, id_s = result });
    }
    
    [HttpGet("{id:int}")]
    public async Task<ActionResult> GetAppointment([FromRoute] int id, 
        [FromQuery] GetUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand("SELECT * FROM appointments WHERE id = @id", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@id", id);
            
            await conn.OpenAsync();
            var appointmentId = (int)cmd.ExecuteScalar()!;
        }
        
        return Ok(new { status_code = 0 });
    }
    
    [HttpPost("create")]
    public async Task<ActionResult> CreateAppointment([FromBody] CreateApptRequest request, 
        [FromQuery] GetUserRequest authRequest)
    {
        if (!authRequest.AuthKey.Length > 32 || !request.PatientId.HasValue || !request.HospitalId.HasValue)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            INSERT INTO appointments (hospital_id, start_date) 
            VALUES (@h, @d)", conn))
        {
            cmd.CommandType = CommandType.Text;
            
            await conn.OpenAsync();
            await cmd.ExecuteNonQueryAsync();
        }
        
        return Ok(new { status_code = 0 });
    }
    
    [HttpPut("{id:int}/status")]
    public async Task<ActionResult> UpdateAppointmentStatus([FromRoute] int id, 
        [FromBody] bool isBooked, [FromQuery] GetUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            UPDATE appointments SET status_id = @status WHERE id = @id", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@status", isBooked ? 2 : 0);
            cmd.Parameters.AddWithValue("@id", id);
            
            await conn.OpenAsync();
            var rowsAffected = (int)cmd.ExecuteNonQuery()!;
            
            return rowsAffected > 0 ? Ok() : StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        }
    }
    
    [HttpGet("facility/{id}")]
    public async Task<ActionResult<FacilityResponse>> GetFacility([FromRoute] string id, 
        [FromQuery] GetUserRequest request)
    {
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand("SELECT * FROM hospitals WHERE CAST(id AS VARCHAR) = @id", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@id", id);
            
            await conn.OpenAsync();
            var facilityData = new FacilityResponse { nazwa = "Szpital Testowy", lokalizacja = LocationEnum.Warsaw };
        }
        
        return Ok(facilityData);
    }
}

public class CreateApptRequest { public int PatientId { get; set; } public int HospitalId { get; set; } }
public class FacilityResponse { public string Nazwa { get; set; } = ""; public LocationEnum Lokalizacja { get; set; } = LocationEnum.Warsaw; }

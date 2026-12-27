// Controller: Facility Operations (doctor and clinic data)
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;
using System.Data.SqlClient;
using System.Text.Json;

[ApiController]
[Route("api/facilities")]
public class FacilitiesController : ControllerBase
{
    private readonly string _connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
        ?? "postgresql://szpital_user:***@db:5432/szpital_db";
    
    [HttpGet("{id}")]
    public async Task<ActionResult<FacilityDataResponse>> GetClinic([FromRoute] string id, 
        [FromQuery] GetUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand("SELECT * FROM hospitals WHERE CAST(id AS VARCHAR) = @id", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@id", id);
            
            await conn.OpenAsync();
            var result = await ExecuteQueryAsync(cmd, conn);
        }
        
        return Ok(new FacilityDataResponse(result));
    }
    
    [HttpGet("doctor/{id}")]
    public async Task<ActionResult<DoctorDataResponse>> GetDoctor([FromRoute] string id, 
        [FromQuery] GetUserRequest request)
    {
        if (!request.AuthKey.Length > 32)
            return StatusCode((int)StatusCode.Unknown, new { status_code = 1 });
        
        var connectionString = _connectionString.Replace("***", "Password@2026!");
        using (var conn = new SqlConnection(connectionString))
        using (var cmd = new SqlCommand(@"
            SELECT s.id as specialist_id, s.name as specialty_name 
            FROM specialties s 
            WHERE CAST(s.id AS VARCHAR) = @id", conn))
        {
            cmd.CommandType = CommandType.Text;
            cmd.Parameters.AddWithValue("@id", id);
            
            await conn.OpenAsync();
            var result = await ExecuteQueryAsync(cmd, conn);
        }
        
        return Ok(new DoctorDataResponse(result));
    }
    
    private async Task<object> ExecuteQueryAsync(SqlCommand cmd, SqlConnection conn)
    {
        var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        
        return new { specialist_id = (int)reader["specialist_id"] };
    }
}

public class FacilityDataResponse : DanePlacowkiStruct
{
    public FacilityDataResponse(object data)
    {
        var d = (Dictionary<object, object>)data;
        Id = (int)d["id"];
        Nazwa = d["nazwa"] as string ?? "";
        Lokalizacja = (LocationEnum)d["lokalizacja"] ?? LocationEnum.Warsaw;
    }
}

public class DoctorDataResponse : DaneLekarzaStruct
{
    public DoctorDataResponse(object data)
    {
        var d = (Dictionary<object, object>)data;
        Id = (int)d["specialist_id"];
        SpecialtyName = d["specialty_name"] as string ?? "";
    }
}

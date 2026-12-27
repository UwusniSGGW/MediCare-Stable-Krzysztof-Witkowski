// Controller: Appointment Operations
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/appointments")]
public class AppointmentsController : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult> GetAppointment([FromRoute] int id)
    {
        return Ok(0);
    }

    [HttpPost("register")]
    public async Task<ActionResult> RegisterAppointment([FromBody] AppointmentRegistrationRequest request)
    {
        return Ok();
    }

    [HttpGet("search")]
    public async Task<ActionResult> SearchAppointments([FromQuery] SearchRequest request)
    {
        return Ok(new SearchResult());
    }

    [HttpPost("reserve")]
    public async Task<ActionResult> ReserveAppointment([FromBody] ReservationRequest request)
    {
        return Ok();
    }

    public class AppointmentRegistrationRequest { public string NrSkier { get; set; } }
    public class SearchRequest { public DateTime FromDate { get; set; } public DateTime ToDate { get; set; } public int Page { get; set; } public int Count { get; set; } }
    public class ReservationRequest { public string AuthKey { get; set; } public string DoctorId { get; set; } public DateTime DataTermin { get; set; } public int Godzina { get; set; } }
}

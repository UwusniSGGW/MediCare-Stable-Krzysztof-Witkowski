// Controller: Facility Operations
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/facilities")]
public class FacilitiesController : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DanePlacowkiStruct>> GetFacility([FromRoute] int id)
    {
        return Ok(new DanePlacowkiStruct());
    }

    [HttpPost("getDoctor")]
    public async Task<ActionResult> GetDoctor([FromBody] DoctorRequest request)
    {
        return Ok();
    }

    public class DoctorRequest { public string AuthKey { get; set; } public int IdLekarza { get; set; } }
}

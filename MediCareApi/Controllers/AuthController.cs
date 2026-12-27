// Controller: Authentication Operations
using MedirCareApi.Models;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<string>> Login([FromBody] LoginRequest request)
    {
        return Ok(request.Login == "test" ? "test-auth-key" : null);
    }

    [HttpPost("register")]
    public async Task<ActionResult<StatusCode>> Register([FromBody] RegisterRequest request)
    {
        return Ok(0);
    }

    [HttpPut("edit")]
    public async Task<ActionResult> EditUser([FromBody] EditUserRequest request)
    {
        return Ok();
    }

    [HttpPost("logout")]
    public async Task<ActionResult<StatusCode>> Logout([FromBody] LogoutRequest request)
    {
        return Ok(0);
    }

    public class LoginRequest { public string Login { get; set; } public string Haslo { get; set; } }
    public class RegisterRequest { public string Imie { get; set; } public string Nazwisko { get; set; } public string Email { get; set; } public string Pesel { get; set; } public string DataUr { get; set; } public string Tel { get; set; } public string Haslo { get; set; } public string Login { get; set; } }
    public class EditUserRequest { public string Imie { get; set; } public string Nazwisko { get; set; } public string Email { get; set; } public string Pesel { get; set; } public string DataUr { get; set; } public string Tel { get; set; } public string Haslo { get; set; } public string Login { get; set; } public string AuthKey { get; set; } }
    public class LogoutRequest { public string AuthKey { get; set; } }
}

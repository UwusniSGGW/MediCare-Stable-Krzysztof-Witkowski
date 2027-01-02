// Struct: User Model with auth-key support
namespace MedirCareApi.Models;

public class User
{
    public string Id { get; set; } = "";
    public string Login { get; set; } = "";
    public string Imie { get; set; } = "";
    public string Nazwisko { get; set; } = "";
    public string Email { get; set; } = "";
    public string Pesel { get; set; } = "";
    public string DataUr { get; set; } = "";
    public string Tel { get; set; } = "";
    public string Haslo { get; set; } = "";
    public string AuthKey { get; set; } = "";
    public List<int> SkierowaniaId { get; set; } = new();
    
    private HashSet<string> passwords = new() { "Psword123!" }; // Placeholder - will load from database
    
    public bool ValidateAuthKey(string authKey) => AuthKey == authKey;
    
    public User CreateUser(string login, string password, string hash)
    {
        Login = login.Trim();
        Haslo = password;
        AuthKey = GenerateAuthKey(hash);
        return this;
    }
    
    private string GenerateAuthKey(string passwordHash)
    {
        return new Guid(passwordHash).ToString("N32").ToLowerInvariant();
    }
}

// Request Models
public class LoginRequest { public string Login { get; set; } = ""; public string Haslo { get; set; } = ""; }
public class RegisterRequest { 
    public string Imie { get; set; } = ""; 
    public string Nazwisko { get; set; } = ""; 
    public string Email { get; set; } = ""; 
    public string Pesel { get; set; } = ""; 
    public string DataUr { get; set; } = ""; 
    public string Tel { get; set; } = ""; 
    public string Haslo { get; set; } = ""; 
    public string Login { get; set; } = ""; 
}
public class EditUserRequest { 
    public string Imie { get; set; } = ""; 
    public string Nazwisko { get; set; } = ""; 
    public string Email { get; set; } = ""; 
    public string Pesel { get; set; } = ""; 
    public string DataUr { get; set; } = ""; 
    public string Tel { get; set; } = ""; 
    public string Haslo { get; set; } = ""; 
    public string Login { get; set; } = ""; 
    public string AuthKey { get; set; } = ""; 
}
public class LogoutRequest { public string AuthKey { get; set; } = ""; }
public class GetUserRequest { public string AuthKey { get; set; } = ""; }

// Appointment models
public class CreateAppointmentRequest { 
    public int PatientId { get; set; } 
    public int HospitalId { get; set; } 
    public DateTime DataTermin { get; set; } 
}
public class UpdateAppointmentRequest { 
    public int Id { get; set; } 
    public bool Status { get; set; } 
}

namespace MedirCareApi.Models;

// Struct: DanePlacowki (Clinic Data)
public class DanePlacowkiStruct
{
    public int Id { get; set; }
    public string Nazwa { get; set; }
    public LocationEnum Lokalizacja { get; set; }
}

// Struct: DaneLekarza (Doctor Data)
public class DaneLekarzaStruct
{
    public int Id { get; set; }
    public string Imie { get; set; }
    public string Nazwisko { get; set; }
    public int Nrzlek { get; set; }
}

// Struct: RezerwacjaTerminu (Appointment Reservation)
public class RezerwacjaTerminuStruct
{
    public int Id { get; set; }
    public string NrSkier { get; set; }
    public DateTime DataTermin { get; set; }
    public int Godzina { get; set; }
}

// User Model
public class User
{
    public string Id { get; set; }
    public string Login { get; set; }
    public string Imie { get; set; }
    public string Nazwisko { get; set; }
    public string Email { get; set; }
    public string Pesel { get; set; }
    public string DataUr { get; set; }
    public string Tel { get; set; }
    public string Haslo { get; set; }
    public string AuthKey { get; set; }
    public List<int> SkierowaniaId { get; set; } = new();
}

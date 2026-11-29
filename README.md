# PametnaBiblioteka - Zadaća 2

U ovoj zadaći sam proširio postojeću aplikaciju iz Zadaće 1 novim dijelom za rezervaciju knjiga unaprijed i napisao unit testove koristeći MSTest.

## Šta je urađeno

1. **Sistem rezervacija knjiga (`Rezervacija.cs`, `RezervacijaServis.cs`)**
   * Dodao sam klasu `Rezervacija` (sa statusima `Aktivna`, `Ispunjenja`, `Otkazana`) i servis `RezervacijaServis`.
   * Korisnik može rezervisati knjigu unaprijed ako trenutno nema slobodnih primjeraka, otkazati svoju rezervaciju i vidjeti listu svojih rezervacija.
   * Kada se knjiga vrati, aplikacija automatski provjerava ima li aktivnih rezervacija i obraduje prvu rezervaciju po redu.
   * U `Program.cs` sam dodao opcije 8 i 9 u glavni meni za kreiranje i pregled rezervacija.

2. **Zamjenski objekat (`IEmailServis.cs`, `MockEmailServis`)**
   * Napravio sam interfejs `IEmailServis` i u testnom projektu njegovu mock verziju `MockEmailServis`.
   * Na taj način sam testirao slanje obavijesti prvom korisniku na listi čekanja kada se knjiga vrati, bez potrebe za pravim slanjem emailova.

3. **Unit testovi i pokrivenost koda (`PametnaBiblioteka.Tests`)**
   * Napisao sam 26 unit testova koji pokrivaju glavne funkcionalnosti i rubne slučajeve za sve klase u projektu, uključujući i data-driven testove (`[DataRow]`) za provjeru unosa i obračun zakasnine.
   * Svi testovi prolaze, a ukupna pokrivenost koda iznosi **96.89%**.

## Pokretanje
* Pokretanje aplikacije: `dotnet run`
* Pokretanje testova: `dotnet test PametnaBiblioteka.Tests/PametnaBiblioteka.Tests.csproj --collect:"XPlat Code Coverage"`

using System;

namespace PametnaBiblioteka
{
    public enum StatusRezervacije
    {
        Aktivna,
        Ispunjenja,
        Otkazana
    }

    public class Rezervacija
    {
        public int Id { get; set; }
        public int KorisnikId { get; set; }
        public int KnjigaId { get; set; }
        public DateTime DatumRezervacije { get; set; }
        public StatusRezervacije Status { get; set; }

        public Rezervacija(int id, int korisnikId, int knjigaId, DateTime datumRezervacije)
        {
            if (id <= 0)
                throw new ArgumentException("ID rezervacije mora biti pozitivan broj.");
            if (korisnikId <= 0)
                throw new ArgumentException("ID korisnika mora biti pozitivan broj.");
            if (knjigaId <= 0)
                throw new ArgumentException("ID knjige mora biti pozitivan broj.");

            Id = id;
            KorisnikId = korisnikId;
            KnjigaId = knjigaId;
            DatumRezervacije = datumRezervacije;
            Status = StatusRezervacije.Aktivna;
        }
    }
}
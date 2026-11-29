using System;
using System.Collections.Generic;
using System.Linq;

namespace PametnaBiblioteka
{
    public class RezervacijaServis
    {
        private readonly List<Rezervacija> rezervacije = new List<Rezervacija>();
        private readonly KnjigaServis knjigaServis;
        private readonly KorisnikServis korisnikServis;
        private readonly IEmailServis? emailServis;
        private int sljedeciId = 1;

        public RezervacijaServis(KnjigaServis knjigaServis, KorisnikServis korisnikServis, IEmailServis? emailServis = null)
        {
            this.knjigaServis = knjigaServis ?? throw new ArgumentNullException(nameof(knjigaServis));
            this.korisnikServis = korisnikServis ?? throw new ArgumentNullException(nameof(korisnikServis));
            this.emailServis = emailServis;
        }

        public Rezervacija KreirajRezervaciju(int korisnikId, int knjigaId)
        {
            Korisnik? korisnik = korisnikServis.PronadjiKorisnika(korisnikId);
            if (korisnik == null)
                throw new KeyNotFoundException("Korisnik nije pronadjen.");

            Knjiga? knjiga = knjigaServis.knjige.FirstOrDefault(k => k.Id == knjigaId);
            if (knjiga == null)
                throw new KeyNotFoundException("Knjiga nije pronadjena.");

            if (knjiga.DostupnoPrimjeraka > 0)
                throw new InvalidOperationException("Knjiga je trenutno dostupna i moze se direktno posuditi.");

            if (rezervacije.Any(r => r.KorisnikId == korisnikId && r.KnjigaId == knjigaId && r.Status == StatusRezervacije.Aktivna))
                throw new InvalidOperationException("Korisnik vec ima aktivnu rezervaciju za ovu knjigu.");

            Rezervacija nova = new Rezervacija(sljedeciId++, korisnikId, knjigaId, DateTime.Today);
            rezervacije.Add(nova);
            return nova;
        }

        public void OtkaziRezervaciju(int rezervacijaId)
        {
            Rezervacija? rez = rezervacije.FirstOrDefault(r => r.Id == rezervacijaId);
            if (rez == null)
                throw new KeyNotFoundException("Rezervacija nije pronadjena.");

            if (rez.Status != StatusRezervacije.Aktivna)
                throw new InvalidOperationException("Moguce je otkazati samo aktivnu rezervaciju.");

            rez.Status = StatusRezervacije.Otkazana;
        }

        public List<Rezervacija> DajAktivneRezervacijeZaKnjigu(int knjigaId)
        {
            return rezervacije
                .Where(r => r.KnjigaId == knjigaId && r.Status == StatusRezervacije.Aktivna)
                .OrderBy(r => r.Id)
                .ToList();
        }

        public List<Rezervacija> DajRezervacijeKorisnika(int korisnikId)
        {
            return rezervacije
                .Where(r => r.KorisnikId == korisnikId)
                .ToList();
        }

        public Rezervacija? ObradiVracenuKnjigu(int knjigaId)
        {
            Rezervacija? prvaUredu = DajAktivneRezervacijeZaKnjigu(knjigaId).FirstOrDefault();
            if (prvaUredu == null)
                return null;

            prvaUredu.Status = StatusRezervacije.Ispunjenja;

            Korisnik? korisnik = korisnikServis.PronadjiKorisnika(prvaUredu.KorisnikId);
            Knjiga? knjiga = knjigaServis.knjige.FirstOrDefault(k => k.Id == knjigaId);

            if (korisnik != null && knjiga != null && emailServis != null)
            {
                emailServis.PosaljiObavijestORezervaciji(
                    korisnik.Email,
                    $"{korisnik.Ime} {korisnik.Prezime}",
                    knjiga.Naslov
                );
            }

            return prvaUredu;
        }
    }
}
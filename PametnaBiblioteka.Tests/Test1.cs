using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PametnaBiblioteka;

namespace PametnaBiblioteka.Tests
{
    public class MockEmailServis : IEmailServis
    {
        public List<(string Primalac, string ImeKorisnika, string NaslovKnjige)> PoslaniEmailovi { get; } = new();

        public void PosaljiObavijestORezervaciji(string primalacEmail, string imeKorisnika, string naslovKnjige)
        {
            PoslaniEmailovi.Add((primalacEmail, imeKorisnika, naslovKnjige));
        }
    }

    [TestClass]
    public class PametnaBibliotekaTests
    {
        private KnjigaServis knjigaServis = null!;
        private KorisnikServis korisnikServis = null!;
        private PosudbaServis posudbaServis = null!;
        private MockEmailServis mockEmailServis = null!;
        private RezervacijaServis rezervacijaServis = null!;

        [TestInitialize]
        public void Setup()
        {
            knjigaServis = new KnjigaServis();
            posudbaServis = null!;
            korisnikServis = new KorisnikServis(
                id => posudbaServis != null && posudbaServis.DajAktivnePosudbe().Exists(p => p.KorisnikId == id)
            );
            posudbaServis = new PosudbaServis(knjigaServis, korisnikServis);
            mockEmailServis = new MockEmailServis();
            rezervacijaServis = new RezervacijaServis(knjigaServis, korisnikServis, mockEmailServis);

            korisnikServis.RegistrujKorisnika(1, "Ilhan", "Lulic", "ilhan@test.ba", UlogaKorisnika.Clan);
            korisnikServis.RegistrujKorisnika(2, "Faris", "Test", "faris@test.ba", UlogaKorisnika.Clan);
            knjigaServis.DodajKnjigu(10, "Clean Code", "Robert C. Martin", "Programiranje", 1);
        }

        [TestMethod]
        public void KreirajRezervaciju_KnjigaNedostupna_UspjesnoKreiraAktivnuRezervaciju()
        {
            posudbaServis.PosudiKnjigu(1, 10);

            Rezervacija rez = rezervacijaServis.KreirajRezervaciju(2, 10);

            Assert.IsNotNull(rez);
            Assert.AreEqual(2, rez.KorisnikId);
            Assert.AreEqual(10, rez.KnjigaId);
            Assert.AreEqual(StatusRezervacije.Aktivna, rez.Status);
            Assert.AreEqual(1, rezervacijaServis.DajAktivneRezervacijeZaKnjigu(10).Count);
        }

        [TestMethod]
        public void KreirajRezervaciju_KnjigaDostupna_BacaInvalidOperationException()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                rezervacijaServis.KreirajRezervaciju(2, 10)
            );
        }

        [TestMethod]
        public void KreirajRezervaciju_NepostojeciKorisnik_BacaKeyNotFoundException()
        {
            posudbaServis.PosudiKnjigu(1, 10);

            Assert.ThrowsExactly<KeyNotFoundException>(() =>
                rezervacijaServis.KreirajRezervaciju(999, 10)
            );
        }

        [TestMethod]
        public void KreirajRezervaciju_NepostojecaKnjiga_BacaKeyNotFoundException()
        {
            Assert.ThrowsExactly<KeyNotFoundException>(() =>
                rezervacijaServis.KreirajRezervaciju(1, 999)
            );
        }

        [TestMethod]
        public void KreirajRezervaciju_DuplaAktivnaRezervacijaIstogKorisnika_BacaInvalidOperationException()
        {
            posudbaServis.PosudiKnjigu(1, 10);
            rezervacijaServis.KreirajRezervaciju(2, 10);

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                rezervacijaServis.KreirajRezervaciju(2, 10)
            );
        }

        [TestMethod]
        public void OtkaziRezervaciju_AktivnaRezervacija_MijenjaStatusUOtkazana()
        {
            posudbaServis.PosudiKnjigu(1, 10);
            Rezervacija rez = rezervacijaServis.KreirajRezervaciju(2, 10);

            rezervacijaServis.OtkaziRezervaciju(rez.Id);

            Assert.AreEqual(StatusRezervacije.Otkazana, rez.Status);
            Assert.AreEqual(0, rezervacijaServis.DajAktivneRezervacijeZaKnjigu(10).Count);
        }

        [TestMethod]
        public void OtkaziRezervaciju_VecOtkazanaIliNepostojeca_BacaIzuzetak()
        {
            Assert.ThrowsExactly<KeyNotFoundException>(() =>
                rezervacijaServis.OtkaziRezervaciju(500)
            );

            posudbaServis.PosudiKnjigu(1, 10);
            Rezervacija rez = rezervacijaServis.KreirajRezervaciju(2, 10);
            rezervacijaServis.OtkaziRezervaciju(rez.Id);

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                rezervacijaServis.OtkaziRezervaciju(rez.Id)
            );
        }

        [TestMethod]
        public void DajRezervacijeKorisnika_VracaSveRezervacijeKorisnika()
        {
            posudbaServis.PosudiKnjigu(1, 10);
            rezervacijaServis.KreirajRezervaciju(2, 10);

            var lista = rezervacijaServis.DajRezervacijeKorisnika(2);
            Assert.AreEqual(1, lista.Count);
            Assert.AreEqual(10, lista[0].KnjigaId);
        }

        [TestMethod]
        public void ObradiVracenuKnjigu_SaAktivnomRezervacijom_SaljeEmailPutemMockServisa()
        {
            posudbaServis.PosudiKnjigu(1, 10);
            Rezervacija rez = rezervacijaServis.KreirajRezervaciju(2, 10);

            posudbaServis.VratiKnjigu(1, 10);
            Rezervacija? obradjena = rezervacijaServis.ObradiVracenuKnjigu(10);

            Assert.IsNotNull(obradjena);
            Assert.AreEqual(rez.Id, obradjena.Id);
            Assert.AreEqual(StatusRezervacije.Ispunjenja, obradjena.Status);
            Assert.AreEqual(1, mockEmailServis.PoslaniEmailovi.Count);
            Assert.AreEqual("faris@test.ba", mockEmailServis.PoslaniEmailovi[0].Primalac);
            Assert.AreEqual("Faris Test", mockEmailServis.PoslaniEmailovi[0].ImeKorisnika);
            Assert.AreEqual("Clean Code", mockEmailServis.PoslaniEmailovi[0].NaslovKnjige);
        }

        [TestMethod]
        public void ObradiVracenuKnjigu_NemaRezervacija_VracaNullINeSaljeEmail()
        {
            Rezervacija? rezultat = rezervacijaServis.ObradiVracenuKnjigu(10);

            Assert.IsNull(rezultat);
            Assert.AreEqual(0, mockEmailServis.PoslaniEmailovi.Count);
        }

        [TestMethod]
        [DataRow(0, 1, 10)]
        [DataRow(-5, 1, 10)]
        [DataRow(1, 0, 10)]
        [DataRow(1, 1, -2)]
        public void RezervacijaKonstruktor_NeispravniIdParametri_BacaArgumentException(int id, int korisnikId, int knjigaId)
        {
            Assert.ThrowsExactly<ArgumentException>(() =>
                new Rezervacija(id, korisnikId, knjigaId, DateTime.Today)
            );
        }

        [TestMethod]
        [DataRow(0, 0.0)]
        [DataRow(3, 3.0)]
        [DataRow(10, 10.0)]
        public void ObracunajZakasninu_RazlicitiDaniKasnjenja_TacnoRacunaIznos(int danaKasnjenja, double ocekivanaZakasnina)
        {
            posudbaServis.PosudiKnjigu(1, 10);
            var aktivna = posudbaServis.DajAktivnePosudbe()[0];
            aktivna.RokVracanja = DateTime.Today.AddDays(-danaKasnjenja);

            decimal zakasnina = posudbaServis.ObracunajZakasninu(aktivna.Id);

            Assert.AreEqual((decimal)ocekivanaZakasnina, zakasnina);
        }

        [TestMethod]
        public void KnjigaServis_PretragaIAzuriranje_RadiIspravno()
        {
            knjigaServis.DodajKnjigu(20, "Refactoring", "Martin Fowler", "Softver", 3);
            var nadjene = knjigaServis.PretraziKnjige("Fowler");
            Assert.AreEqual(1, nadjene.Count);
            Assert.AreEqual("Refactoring", nadjene[0].Naslov);

            knjigaServis.ObrisiKnjigu(20);
            Assert.AreEqual(0, knjigaServis.PretraziKnjige("Refactoring").Count);
        }

        [TestMethod]
        public void PosudbaServis_PosudbaIVracanje_AzuriraDostupnostIHistoriju()
        {
            posudbaServis.PosudiKnjigu(1, 10);
            Assert.AreEqual(0, knjigaServis.knjige[0].DostupnoPrimjeraka);
            Assert.AreEqual(1, posudbaServis.DajAktivnePosudbe().Count);

            posudbaServis.VratiKnjigu(1, 10);
            Assert.AreEqual(1, knjigaServis.knjige[0].DostupnoPrimjeraka);
            Assert.AreEqual(0, posudbaServis.DajAktivnePosudbe().Count);
            Assert.AreEqual(1, posudbaServis.DajHistorijuKorisnika(1).Count);
        }

        [TestMethod]
        public void PosudbaServis_DuplaPosudbaIliNedostupnaKnjiga_BacaIzuzetak()
        {
            posudbaServis.PosudiKnjigu(1, 10);

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                posudbaServis.PosudiKnjigu(2, 10)
            );
        }

        [TestMethod]
        public void KorisnikServis_RegistracijaIPretraga_RadiIspravno()
        {
            var korisnik = korisnikServis.PronadjiKorisnika(1);
            Assert.IsNotNull(korisnik);
            Assert.AreEqual("Ilhan", korisnik.Ime);
            Assert.AreEqual(2, korisnikServis.PrikaziSveKorisnike().Count);
        }

        [TestMethod]
        public void Program_PokreniSaIzlazom_IzvrsavaBezGreske()
        {
            var ulaz = new StringReader("0\n");
            var izlaz = new StringWriter();
            Console.SetIn(ulaz);
            Console.SetOut(izlaz);

            Program.Pokreni();

            Assert.IsTrue(izlaz.ToString().Contains("PAMETNA BIBLIOTEKA"));
        }

        [TestMethod]
        public void KnjigaServis_SveMetodeIValidacije_PokrivajuRubneSlucajeve()
        {
            knjigaServis.DodajKnjigu(10, "Duplikat", "Autor", "Zanr", 1);
            knjigaServis.DodajKnjigu(11, "", "Autor", "Zanr", 1);
            knjigaServis.DodajKnjigu(12, "Naslov", "Autor", "Zanr", 0);

            Assert.IsTrue(knjigaServis.DaLiJeDostupna(10));
            Assert.IsFalse(knjigaServis.DaLiJeDostupna(999));
            Assert.AreEqual(0, knjigaServis.PretraziKnjige("").Count);

            posudbaServis.PosudiKnjigu(1, 10);
            knjigaServis.AzurirajKnjigu(10, "Clean Code Novo", "R. Martin", "IT", 0);
            knjigaServis.ObrisiKnjigu(10);
            Assert.AreEqual(1, knjigaServis.knjige.Count);

            knjigaServis.AzurirajKnjigu(10, "Clean Code 2", "R. Martin", "IT", 3);
            Assert.AreEqual("Clean Code 2", knjigaServis.knjige[0].Naslov);
            Assert.AreEqual(2, knjigaServis.knjige[0].DostupnoPrimjeraka);

            knjigaServis.AzurirajKnjigu(999, "Nema", "Nema", "Nema", 1);
            knjigaServis.ObrisiKnjigu(999);
        }

        [TestMethod]
        public void KorisnikIKorisnikServis_SveMetodeIValidacije_PokrivajuRubneSlucajeve()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new Korisnik(0, "Ana", "Anic", "ana@test.ba"));
            Assert.ThrowsExactly<ArgumentException>(() => new Korisnik(5, "A", "Anic", "ana@test.ba"));
            Assert.ThrowsExactly<ArgumentException>(() => new Korisnik(5, "Ana", "Anic", "los-email"));

            Assert.ThrowsExactly<ArgumentException>(() =>
                korisnikServis.RegistrujKorisnika(1, "Drugi", "Korisnik", "drugi@test.ba"));
            Assert.ThrowsExactly<ArgumentException>(() =>
                korisnikServis.RegistrujKorisnika(5, "Drugi", "Korisnik", "ilhan@test.ba"));

            var azuriran = korisnikServis.AzurirajKorisnika(2, "Faris", "Novi", "faris.novi@test.ba");
            Assert.AreEqual("Novi", azuriran.Prezime);

            var admin = korisnikServis.DodijeliUlogu(2, UlogaKorisnika.Administrator);
            Assert.AreEqual(UlogaKorisnika.Administrator, admin.Uloga);

            posudbaServis.PosudiKnjigu(1, 10);
            Assert.ThrowsExactly<InvalidOperationException>(() => korisnikServis.ObrisiKorisnika(1));

            korisnikServis.ObrisiKorisnika(2);
            Assert.IsNull(korisnikServis.PronadjiKorisnika(2));
            Assert.ThrowsExactly<KeyNotFoundException>(() => korisnikServis.ObrisiKorisnika(999));
        }

        [TestMethod]
        public void PosudbaServis_DodatneMetodeIIzuzeci_PokrivajuSveGrane()
        {
            Assert.ThrowsExactly<ArgumentException>(() => posudbaServis.PosudiKnjigu(0, 10));
            Assert.ThrowsExactly<KeyNotFoundException>(() => posudbaServis.PosudiKnjigu(999, 10));
            Assert.ThrowsExactly<KeyNotFoundException>(() => posudbaServis.PosudiKnjigu(1, 999));
            Assert.ThrowsExactly<InvalidOperationException>(() => posudbaServis.VratiKnjigu(1, 10));
            Assert.ThrowsExactly<KeyNotFoundException>(() => posudbaServis.ObracunajZakasninu(999));

            knjigaServis.DodajKnjigu(30, "Design Patterns", "GoF", "Softver", 2);
            posudbaServis.PosudiKnjigu(1, 30);
            Assert.ThrowsExactly<InvalidOperationException>(() => posudbaServis.PosudiKnjigu(1, 30));

            Assert.AreEqual(1, posudbaServis.DajSvePosudbe().Count);
            posudbaServis.PrikaziHistorijuKorisnika(2);
            posudbaServis.PrikaziHistorijuKorisnika(1);
        }

        [TestMethod]
        public void Program_SveOpcijeMenija_IzvrsavajuSeIspravno()
        {
            string simuliraniUnos = string.Join("\n", new[]
            {
                "1", "5", "Ana", "Anic", "ana@test.ba", "2",
                "2",
                "3", "50", "Dune", "Frank Herbert", "Sci-Fi", "1",
                "4", "Dune",
                "5", "5", "50",
                "8", "5", "50",
                "9", "5",
                "6", "5", "50",
                "7", "5",
                "9", "99",
                "99",
                "0"
            }) + "\n";

            Console.SetIn(new StringReader(simuliraniUnos));
            var izlaz = new StringWriter();
            Console.SetOut(izlaz);

            Program.Pokreni();

            string tekst = izlaz.ToString();
            Assert.IsTrue(tekst.Contains("Korisnik uspjesno registrovan."));
            Assert.IsTrue(tekst.Contains("Rezervacija #1 uspjesno kreirana."));
            Assert.IsTrue(tekst.Contains("Nepoznata opcija."));
        }
    }
}
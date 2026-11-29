namespace PametnaBiblioteka
{
    public interface IEmailServis
    {
        void PosaljiObavijestORezervaciji(string primalacEmail, string imeKorisnika, string naslovKnjige);
    }
}
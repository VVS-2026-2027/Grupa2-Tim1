using System.Globalization;
using System.Text.RegularExpressions;
using PopravkaBa.Domain.Enums;

namespace PopravkaBa.Domain.Shared
{
    public static class JacinaLozinke
    {
        private const int MinimalnaDuzina = 8;
        private const int DuzinaZaDodatniBod = 12;
        private const int DuzinaObrasca = 3;
        private const int MinimalniBodoviZaSrednju = 2;
        private const int BodoviZaJaku = 4;
        private const int MinimalnaDuzinaDijelaEmaila = 5;

        // Indeks je broj bodova pomaknut za kaznu: bodovi idu od -1 (samo kazna) do 5 (sva pravila)
        private const int NajmanjiBodovi = -1;
        private static readonly Jacina[] JacinaPoBodovima =
        {
            Jacina.Slaba, Jacina.Slaba, Jacina.Slaba,   // -1, 0, 1
            Jacina.Srednja, Jacina.Srednja,             // 2, 3
            Jacina.Jaka, Jacina.Jaka                    // 4, 5
        };

        private static readonly string[] CesteLozinke =
        {
            "lozinka", "password", "qwerty", "12345678", "sifra", "admin123", "abc12345"
        };

        // Datum sa razdvajačem: 15.03.1998, 15-03-98, 15/03/1998 ili 1998-03-15
        private static readonly Regex DatumSaRazdvajacem =
            new(@"\d{1,2}[./-]\d{1,2}[./-]\d{2}(?:\d{2})?|\d{4}[./-]\d{1,2}[./-]\d{1,2}", RegexOptions.Compiled);

        // Svaki niz od 8 cifara, i kad se preklapaju (u "x150319981" su to 15031998 i 50319981)
        private static readonly Regex OsamCifara = new(@"(?=(\d{8}))", RegexOptions.Compiled);

        private static readonly string[] FormatiSaRazdvajacem =
        {
            "d.M.yyyy", "d-M-yyyy", "d/M/yyyy",
            "d.M.yy", "d-M-yy", "d/M/yy",
            "yyyy.M.d", "yyyy-M-d", "yyyy/M/d"
        };

        private static readonly string[] FormatiBezRazdvajaca = { "ddMMyyyy", "yyyyMMdd" };

        public static Jacina Procijeni(string lozinka, string? email)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(lozinka);
            var bezRazmaka = UkloniRazmake(lozinka);

            if (SadrziDioEmaila(bezRazmaka, email) || JeCestaLozinka(bezRazmaka) || SadrziDatum(bezRazmaka))
                return Jacina.Slaba;

            int cifre = 0, velika = 0, mala = 0, specijalni = 0;
            var imaSlabObrazac = false;

            for (int i = 0; i < bezRazmaka.Length; i++)
            {
                var znak = bezRazmaka[i];

                if (char.IsDigit(znak)) cifre++;
                else if (char.IsUpper(znak)) velika++;
                else if (char.IsLower(znak)) mala++;
                else specijalni++;

                if (i >= 2)
                {
                    var prvi = bezRazmaka[i - 2];
                    var drugi = bezRazmaka[i - 1];
                    var istiZnakovi = prvi == drugi && drugi == znak;
                    var rastuciNiz = drugi == prvi + 1 && znak == drugi + 1;
                    if (istiZnakovi || rastuciNiz) imaSlabObrazac = true;
                }
            }

            var bodovi = 0;
            if (bezRazmaka.Length >= MinimalnaDuzina) bodovi++;
            if (bezRazmaka.Length >= DuzinaZaDodatniBod) bodovi++;
            if (cifre > 0) bodovi++;
            if (velika > 0 && mala > 0) bodovi++;
            if (specijalni > 0) bodovi++;
            if (imaSlabObrazac) bodovi--;

            if (bodovi >= BodoviZaJaku) return Jacina.Jaka;
            return bodovi >= MinimalniBodoviZaSrednju ? Jacina.Srednja : Jacina.Slaba;
        }

        // Code tuning, tehnika 1: lazy evaluacija.
        // UkloniRazmake (LINQ + novi niz + novi string) poziva se samo kad lozinka zaista ima razmak.
        public static Jacina Procijeni2(string lozinka, string? email)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(lozinka);
            var bezRazmaka = SadrziRazmak(lozinka) ? UkloniRazmake(lozinka) : lozinka;

            if (SadrziDioEmaila(bezRazmaka, email) || JeCestaLozinka(bezRazmaka) || SadrziDatum(bezRazmaka))
                return Jacina.Slaba;

            int cifre = 0, velika = 0, mala = 0, specijalni = 0;
            var imaSlabObrazac = false;

            for (int i = 0; i < bezRazmaka.Length; i++)
            {
                var znak = bezRazmaka[i];

                if (char.IsDigit(znak)) cifre++;
                else if (char.IsUpper(znak)) velika++;
                else if (char.IsLower(znak)) mala++;
                else specijalni++;

                if (i >= 2)
                {
                    var prvi = bezRazmaka[i - 2];
                    var drugi = bezRazmaka[i - 1];
                    var istiZnakovi = prvi == drugi && drugi == znak;
                    var rastuciNiz = drugi == prvi + 1 && znak == drugi + 1;
                    if (istiZnakovi || rastuciNiz) imaSlabObrazac = true;
                }
            }

            var bodovi = 0;
            if (bezRazmaka.Length >= MinimalnaDuzina) bodovi++;
            if (bezRazmaka.Length >= DuzinaZaDodatniBod) bodovi++;
            if (cifre > 0) bodovi++;
            if (velika > 0 && mala > 0) bodovi++;
            if (specijalni > 0) bodovi++;
            if (imaSlabObrazac) bodovi--;

            if (bodovi >= BodoviZaJaku) return Jacina.Jaka;
            return bodovi >= MinimalniBodoviZaSrednju ? Jacina.Srednja : Jacina.Slaba;
        }

        // Code tuning, tehnika 2: uređivanje testova po frekvenciji.
        // Mala slova su najčešći znak u lozinci, pa se provjeravaju prva, a cifre poslije slova.
        public static Jacina Procijeni3(string lozinka, string? email)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(lozinka);
            var bezRazmaka = SadrziRazmak(lozinka) ? UkloniRazmake(lozinka) : lozinka;

            if (SadrziDioEmaila(bezRazmaka, email) || JeCestaLozinka(bezRazmaka) || SadrziDatum(bezRazmaka))
                return Jacina.Slaba;

            int cifre = 0, velika = 0, mala = 0, specijalni = 0;
            var imaSlabObrazac = false;

            for (int i = 0; i < bezRazmaka.Length; i++)
            {
                var znak = bezRazmaka[i];

                if (char.IsLower(znak)) mala++;
                else if (char.IsUpper(znak)) velika++;
                else if (char.IsDigit(znak)) cifre++;
                else specijalni++;

                if (i >= 2)
                {
                    var prvi = bezRazmaka[i - 2];
                    var drugi = bezRazmaka[i - 1];
                    var istiZnakovi = prvi == drugi && drugi == znak;
                    var rastuciNiz = drugi == prvi + 1 && znak == drugi + 1;
                    if (istiZnakovi || rastuciNiz) imaSlabObrazac = true;
                }
            }

            var bodovi = 0;
            if (bezRazmaka.Length >= MinimalnaDuzina) bodovi++;
            if (bezRazmaka.Length >= DuzinaZaDodatniBod) bodovi++;
            if (cifre > 0) bodovi++;
            if (velika > 0 && mala > 0) bodovi++;
            if (specijalni > 0) bodovi++;
            if (imaSlabObrazac) bodovi--;

            if (bodovi >= BodoviZaJaku) return Jacina.Jaka;
            return bodovi >= MinimalniBodoviZaSrednju ? Jacina.Srednja : Jacina.Slaba;
        }

        // Code tuning, tehnika 3: lookup tabela umjesto složenih izraza.
        // Jačina se čita direktno iz niza po broju bodova, umjesto lanca if i ?: provjera.
        public static Jacina Procijeni4(string lozinka, string? email)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(lozinka);
            var bezRazmaka = SadrziRazmak(lozinka) ? UkloniRazmake(lozinka) : lozinka;

            if (JeOcitoSlaba(bezRazmaka, email))
                return Jacina.Slaba;

            return JacinaPoBodovima[IzracunajBodove(bezRazmaka) - NajmanjiBodovi];
        }

        private static bool JeOcitoSlaba(string lozinka, string? email) =>
            SadrziDioEmaila(lozinka, email) || JeCestaLozinka(lozinka) || SadrziDatum(lozinka);

        private static int IzracunajBodove(string lozinka)
        {
            var sastav = AnalizirajZnakove(lozinka);

            var bodovi = 0;
            if (lozinka.Length >= MinimalnaDuzina) bodovi++;
            if (lozinka.Length >= DuzinaZaDodatniBod) bodovi++;
            if (sastav.Cifre > 0) bodovi++;
            if (sastav.Velika > 0 && sastav.Mala > 0) bodovi++;
            if (sastav.Specijalni > 0) bodovi++;
            if (sastav.ImaSlabObrazac) bodovi--;
            return bodovi;
        }

        private static SastavLozinke AnalizirajZnakove(string lozinka)
        {
            var sastav = new SastavLozinke();

            for (int i = 0; i < lozinka.Length; i++)
            {
                var znak = lozinka[i];

                if (char.IsLower(znak)) sastav.Mala++;
                else if (char.IsUpper(znak)) sastav.Velika++;
                else if (char.IsDigit(znak)) sastav.Cifre++;
                else sastav.Specijalni++;

                if (i >= DuzinaObrasca - 1 && JeSlabObrazac(lozinka[i - 2], lozinka[i - 1], znak))
                    sastav.ImaSlabObrazac = true;
            }

            return sastav;
        }

        // Tri ista znaka zaredom (aaa) ili rastući niz (abc, 123)
        private static bool JeSlabObrazac(char prvi, char drugi, char treci) =>
            (prvi == drugi && drugi == treci) || (drugi == prvi + 1 && treci == drugi + 1);

        private struct SastavLozinke
        {
            public int Cifre, Velika, Mala, Specijalni;
            public bool ImaSlabObrazac;
        }

        private static bool SadrziRazmak(string lozinka)
        {
            foreach (var znak in lozinka)
                if (char.IsWhiteSpace(znak)) return true;
            return false;
        }

        private static string UkloniRazmake(string lozinka) =>
            new(lozinka.Where(znak => !char.IsWhiteSpace(znak)).ToArray());

        private static bool SadrziDioEmaila(string lozinka, string? email)
        {
            if (string.IsNullOrEmpty(email)) return false;

            var dioEmaila = email.Split('@')[0];
            return dioEmaila.Length >= MinimalnaDuzinaDijelaEmaila
                && lozinka.Contains(dioEmaila, StringComparison.OrdinalIgnoreCase);
        }

        private static bool JeCestaLozinka(string lozinka) =>
            CesteLozinke.Any(cesta => lozinka.Contains(cesta, StringComparison.OrdinalIgnoreCase));

        private static bool SadrziDatum(string lozinka) =>
            DatumSaRazdvajacem.Matches(lozinka).Any(kandidat => JeDatum(kandidat.Value, FormatiSaRazdvajacem))
            || OsamCifara.Matches(lozinka).Any(kandidat => JeDatum(kandidat.Groups[1].Value, FormatiBezRazdvajaca));

        private static bool JeDatum(string tekst, string[] formati) =>
            DateTime.TryParseExact(tekst, formati, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}
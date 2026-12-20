using System.Diagnostics;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Shared;

namespace PopravkaBa.Tests.Nalog;

internal static class JacinaLozinkeTestHelper
{
    public const string Email = "korisnik@popravka.ba";

    public const int BrojPoziva = 100_000;
    public const int BrojSerija = 5;
    private const int BrojZagrijavanja = 1_000;

    // Poziva verziju metode po rednom broju: 1 = original, 2-4 = verzije nakon code tuninga
    public static Jacina Pozovi(int verzija, string lozinka, string? email) => verzija switch
    {
        1 => JacinaLozinke.Procijeni(lozinka, email),
        2 => JacinaLozinke.Procijeni2(lozinka, email),
        3 => JacinaLozinke.Procijeni3(lozinka, email),
        _ => JacinaLozinke.Procijeni4(lozinka, email)
    };

    // Mjeri prosječno vrijeme i alociranu memoriju po pozivu, medijan od BrojSerija serija
    public static void Izmjeri(string naziv, Action poziv)
    {
        for (int i = 0; i < BrojZagrijavanja; i++) poziv(); // warm-up (JIT)

        var vremena = new List<double>();
        long memorija = 0;

        for (int s = 0; s < BrojSerija; s++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long prije = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < BrojPoziva; i++) poziv();
            sw.Stop();

            memorija = GC.GetTotalAllocatedBytes(precise: true) - prije;
            vremena.Add(sw.Elapsed.TotalMilliseconds * 1000 / BrojPoziva); // µs po pozivu
        }

        vremena.Sort();
        Console.WriteLine($"{naziv}: {vremena[BrojSerija / 2]:F3} µs po pozivu " +
                          $"(medijan od {BrojSerija} serija), {memorija / BrojPoziva} B po pozivu");
    }
}

using System.Diagnostics;
using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Tests.PrijaveOglasRadnoMjesto;

internal static class PrijavaOglasServiceTestHelper
{
    internal const int OglasId = 10;
    internal const string MajstorId = "m1";

    internal static OglasRadnoMjesto PostaviOglas(Mock<IOglasRadnoMjestoRepository> oglasi,
        int brojIzvrsilaca, Status status = Status.Aktivan)
    {
        var oglas = new OglasRadnoMjesto
        {
            OglasID = OglasId,
            BrojIzvrsilaca = brojIzvrsilaca,
            StatusOglasa = status
        };

        oglasi.Setup(r => r.DajPoIdAsync(OglasId)).ReturnsAsync(oglas);
        return oglas;
    }

    internal static readonly DateTime PocetnoVrijeme = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    internal static PrijavaRadnoMjesto NovaPrijava(
        int id, string majstorId = MajstorId, Status status = Status.NaCekanju,
        int minutaNakonPocetka = 0) => new()
    {
        ID = id,
        OglasID = OglasId,
        MajstorID = majstorId,
        StatusPrijave = status,
        VrijemePrijave = PocetnoVrijeme.AddMinutes(minutaNakonPocetka)
    };

    // Prijave koje repozitorij vraća za oglas (DajSvePrijaveOglasaAsync)
    internal static void PostaviPrijaveOglasa(Mock<IPrijavaRadnoMjestoRepository> prijave,
        params PrijavaRadnoMjesto[] prijaveOglasa) =>
        prijave.Setup(r => r.DajSvePrijaveOglasaAsync(OglasId)).ReturnsAsync(prijaveOglasa);

    // Prijava koja se prihvata, sa podešenim DajPoIdAsync
    internal static PrijavaRadnoMjesto PostaviOdabranu(Mock<IPrijavaRadnoMjestoRepository> prijave,
        int id, Status status = Status.NaCekanju)
    {
        var odabrana = NovaPrijava(id, status: status);
        prijave.Setup(r => r.DajPoIdAsync(id)).ReturnsAsync(odabrana);
        return odabrana;
    }

    internal static KreirajPrijavaRadnoMjestoDto NoviZahtjev() => new()
    {
        OglasID = OglasId,
        MajstorID = MajstorId
    };

    // ---------- Code tuning: poziv verzije i mjerenje ----------

    internal const int BrojPoziva = 100_000;
    internal const int BrojSerija = 5;
    private const int BrojZagrijavanja = 1_000;

    // Poziva verziju metode po rednom broju: 1 = original, 2-4 = verzije nakon code tuninga
    internal static Task<bool> Pozovi(PrijavaOglasService servis, int verzija, int prijavaId) => verzija switch
    {
        1 => servis.PrihvatiPonudu(prijavaId),
        2 => servis.PrihvatiPonudu2(prijavaId),
        3 => servis.PrihvatiPonudu3(prijavaId),
        _ => servis.PrihvatiPonudu4(prijavaId)
    };

    // Mjeri prosječno vrijeme i alociranu memoriju po pozivu, medijan od BrojSerija serija
    internal static async Task Izmjeri(string naziv, Func<Task> poziv)
    {
        for (int i = 0; i < BrojZagrijavanja; i++) await poziv(); // warm-up (JIT)

        var vremena = new List<double>();
        long memorija = 0;

        for (int s = 0; s < BrojSerija; s++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long prije = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < BrojPoziva; i++) await poziv();
            sw.Stop();

            memorija = GC.GetTotalAllocatedBytes(precise: true) - prije;
            vremena.Add(sw.Elapsed.TotalMilliseconds * 1000 / BrojPoziva); // µs po pozivu
        }

        vremena.Sort();
        Console.WriteLine($"{naziv}: {vremena[BrojSerija / 2]:F3} µs po pozivu " +
                          $"(medijan od {BrojSerija} serija), {memorija / BrojPoziva} B po pozivu");
    }
}

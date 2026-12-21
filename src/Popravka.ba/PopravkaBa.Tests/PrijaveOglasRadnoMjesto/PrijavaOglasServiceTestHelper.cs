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
}

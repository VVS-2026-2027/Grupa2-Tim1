using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Popravka.ba.Data;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Models;
using PopravkaBa.Infrastructure.BackgroundServices;

namespace PopravkaBa.Tests.Statistika;

// Pomoćne metode za testove posla koji računa mjesečnu rang listu izvršilaca
internal static class MjesecnaStatistikaJobTestHelper
{
    // Pokrene job, sačeka prvi log (uspjeh ili greška), zaustavi job i vrati nivo tog loga
    internal static async Task<LogLevel> PokreniJedanKrug(this MjesecnaStatistikaJob job, TaskCompletionSource<LogLevel> log)
    {
        await job.StartAsync(CancellationToken.None);
        var nivo = await log.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await job.StopAsync(CancellationToken.None);
        return nivo;
    }

    // Majstor sa mjestom i kategorijom, sa zadanim brojem završenih poslova i ocjenama u ovom mjesecu
    internal static void DodajIzvrsioca(ApplicationDbContext db, DateTime sada, IzvrsilacUsluge izvrsilac, int poslova, params int[] ocjene)
    {
        izvrsilac.Kategorije = new List<IzvrsilacKategorija> { new() { KategorijaID = 1 } };
        izvrsilac.Mjesta ??= new List<KorisnikMjesto> { new() { MjestoID = 1 } };
        db.Add(izvrsilac);
        for (int i = 0; i < poslova; i++)
            db.Add(new PonudaUsluge
            {
                IzvrsilacID = izvrsilac.Id, StatusPonude = Status.Isporuceno,
                DatumPocetkaUsluge = sada, DatumIzvrsavanjaUsluge = sada
            });
        foreach (var ocjena in ocjene)
            db.Add(new Recenzija { IzvrsilacID = izvrsilac.Id, KlijentID = "k1", Ocjena = ocjena, Komentar = "Dobro", DatumRecenzije = sada });
    }

    internal static Majstor Majstor(string id, string? ime = null) =>
        new() { Id = id, UserName = id, Ime = ime ?? $"Majstor {id}", Prezime = "", Adresa = "Adresa" };

    // Pripremi podatke u posebnom kontekstu i snimi ih, pa job čita bazu kao da su već bili tu
    internal static async Task Sacuvaj(DbContextOptions<ApplicationDbContext> opcije, Action<ApplicationDbContext> priprema)
    {
        await using var db = new ApplicationDbContext(opcije);
        priprema(db);
        await db.SaveChangesAsync();
    }
}

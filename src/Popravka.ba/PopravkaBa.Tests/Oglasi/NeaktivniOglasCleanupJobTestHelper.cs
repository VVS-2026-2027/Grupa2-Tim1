using Microsoft.EntityFrameworkCore;
using Popravka.ba.Data;
using PopravkaBa.Domain.Models;
using PopravkaBa.Infrastructure.BackgroundServices;
using static PopravkaBa.Tests.Oglasi.OglasiTestHelper;

namespace PopravkaBa.Tests.Oglasi;

// Pomoćne metode za testove posla koji briše zastarjele i neaktivne oglase
internal static class NeaktivniOglasCleanupJobTestHelper
{
    // Uz zadane entitete uvijek doda i klijenta koji je vlasnik testnih oglasa
    internal static async Task Ubaci(DbContextOptions<ApplicationDbContext> opcije, params object[] entiteti)
    {
        await using var db = new ApplicationDbContext(opcije);
        db.AddRange(new Klijent { Id = VlasnikId, UserName = "klijent1", Email = "klijent@popravka.ba", Ime = "Haso" });
        db.AddRange(entiteti);
        await db.SaveChangesAsync();
    }

    // Pokrene job, sačeka signal da je prvi krug gotov (log ili zatvaranje konteksta), pa ga zaustavi
    internal static async Task PokreniJedanKrug(this NeaktivniOglasCleanupJob job, Task signal)
    {
        await job.StartAsync(CancellationToken.None);
        await signal.WaitAsync(TimeSpan.FromSeconds(10));
        await job.StopAsync(CancellationToken.None);
    }

    // Id-evi oglasa usluga i radnih mjesta koji su ostali u bazi, sortirani
    internal static int[] PreostaliOglasi(DbContextOptions<ApplicationDbContext> opcije)
    {
        using var db = new ApplicationDbContext(opcije);
        return db.OglasiUsluga.Select(o => o.OglasID)
            .Concat(db.OglasiRadnogMjesta.Select(o => o.OglasID))
            .OrderBy(id => id).ToArray();
    }

    internal static T StarDanaUnazad<T>(T oglas, int dana) where T : Oglas
    {
        oglas.DatumObjave = DateTime.UtcNow.AddDays(-dana);
        return oglas;
    }
}

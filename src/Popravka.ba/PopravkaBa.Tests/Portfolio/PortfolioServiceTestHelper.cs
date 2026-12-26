using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Tests.Portfolio;

// Pomoćne metode za PortfolioServiceTests
internal static class PortfolioServiceTestHelper
{
    // Stub: majstor sa datim id-em ima slike sa ovim id-evima, u ovom redoslijedu
    internal static void StubMajstorSaSlikama(this Mock<IIzvrsilacUslugeRepository> repo, string majstorId, params int[] ids) =>
        repo.Setup(r => r.DajProfilPoIdAsync(majstorId)).ReturnsAsync(new Majstor
        {
            Id = majstorId,
            SlikePortfolija = ids.Select(id => new PortfolioSlika
            { PortfolioSlikaID = id, IzvrsilacID = majstorId, URL = $"slika{id}.png" }).ToList()
        });

    // Kraći oblik za većinu testova, gdje je majstor uvijek "m1"
    internal static void StubMajstorSaSlikama(this Mock<IIzvrsilacUslugeRepository> repo, params int[] ids) =>
        repo.StubMajstorSaSlikama("m1", ids);

    // ---------- White-box testovi i mjerenje (projektni zadatak 2) ----------

    internal const string Id = "majstor-1";

    // Verzije metode: 1 = original, 2-4 = code tuning, 5 = refaktoring
    public static IEnumerable<object[]> Verzije =>
        Enumerable.Range(1, 5).Select(verzija => new object[] { verzija });

    // Poziva verziju metode po rednom broju
    internal static Task<PrikazPortfolioSlikeDto> Pozovi(PortfolioService servis, int verzija, string id, int slikaID) =>
        verzija switch
        {
            1 => servis.DajPrikazSlike(id, slikaID),
            2 => servis.DajPrikazSlike2(id, slikaID),
            3 => servis.DajPrikazSlike3(id, slikaID),
            4 => servis.DajPrikazSlike4(id, slikaID),
            5 => servis.DajPrikazSlike5(id, slikaID),
            _ => throw new ArgumentOutOfRangeException(nameof(verzija))
        };

    internal static PortfolioSlika Slika(int id, bool url = true, string? opis = null) =>
        new() { PortfolioSlikaID = id, URL = url ? $"/slike/{id}.jpg" : "", Opis = opis };

    // Servis nad majstorom sa datim slikama; za postojiMajstor = false repozitorij vraća null
    internal static PortfolioService Servis(List<PortfolioSlika>? slike, bool postojiMajstor = true)
    {
        var repo = new Mock<IIzvrsilacUslugeRepository>();
        var majstor = postojiMajstor ? new Majstor { SlikePortfolija = slike! } : null;
        repo.Setup(r => r.DajProfilPoIdAsync(It.IsAny<string>())).ReturnsAsync(majstor!);
        return new PortfolioService(repo.Object);
    }
}

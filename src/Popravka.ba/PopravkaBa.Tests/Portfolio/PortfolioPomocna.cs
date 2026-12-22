using Moq;
using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Tests
{
    public static class PortfolioPomocna
    {
        public const string Id = "majstor-1";

        // Nakon svake nove verzije dodati njen broj ovdje i granu u Pozovi.
        public static IEnumerable<object[]> Verzije => new[] { new object[] { 1 }, new object[] { 2 }, new object[] { 3 }, new object[] { 4 }, new object[] { 5 } };
        public static Task<PrikazPortfolioSlikeDto> Pozovi(PortfolioService s, int verzija, string id, int slikaID)
     => verzija switch
     {
         1 => s.DajPrikazSlike(id, slikaID),
         2 => s.DajPrikazSlike2(id, slikaID),
         3 => s.DajPrikazSlike3(id, slikaID),
         4 => s.DajPrikazSlike4(id, slikaID),
         5 => s.DajPrikazSlike5(id, slikaID),
         _ => throw new ArgumentOutOfRangeException(nameof(verzija))
     };
        public static PortfolioSlika Slika(int id, bool url = true, string? opis = null) =>
            new PortfolioSlika { PortfolioSlikaID = id, URL = url ? $"/slike/{id}.jpg" : "", Opis = opis };

        public static PortfolioService Servis(List<PortfolioSlika>? slike, bool postojiMajstor = true)
        {
            var repo = new Mock<IIzvrsilacUslugeRepository>();
            // Ako se model majstora zove drugačije ili ima obavezna polja, prilagoditi ovu liniju.
            var majstor = postojiMajstor ? new Majstor { SlikePortfolija = slike! } : null;
            repo.Setup(r => r.DajProfilPoIdAsync(It.IsAny<string>())).ReturnsAsync(majstor!);
            return new PortfolioService(repo.Object);
        }
    }
}

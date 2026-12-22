using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Application.Services.Implementation
{
    public class PortfolioService : IPortfolioService
    {
        private readonly IIzvrsilacUslugeRepository _izvrsilacRepository;

        public PortfolioService(IIzvrsilacUslugeRepository repo)
        {
            _izvrsilacRepository = repo;
        }

        public async Task<PrikazPortfolioSlikeDto> DajPrikazSlike(string izvrsilacID, int slikaID)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(izvrsilacID);

            if (slikaID <= 0)
                throw new ArgumentOutOfRangeException(nameof(slikaID), "slikaID mora biti veći od 0.");

            var izvrsilac = await _izvrsilacRepository.DajProfilPoIdAsync(izvrsilacID)
                ?? throw new KeyNotFoundException($"Majstor {izvrsilacID} ne postoji.");
            var slike = (izvrsilac.SlikePortfolija ?? new List<PortfolioSlika>())
                .OrderBy(s => s.PortfolioSlikaID).ToList();

            if (slike.Count == 0)
                throw new KeyNotFoundException($"Portfolio majstora {izvrsilacID} je prazan.");

            var i = -1;
            for (int j = 0; j < slike.Count; j++)
                if (slike[j].PortfolioSlikaID == slikaID)
                    i = j;

            if (i < 0) throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
            var slika = slike[i];

            int? prethodna = null, naredna = null;

            for (int k = 1; k < slike.Count; k++)
            {
                var kandidat = slike[(i - k + slike.Count) % slike.Count];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                prethodna = kandidat.PortfolioSlikaID;
                break;
            }

            for (int k = 1; k < slike.Count; k++)
            {
                var kandidat = slike[(i + k) % slike.Count];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                naredna = kandidat.PortfolioSlikaID;
                break;
            }

            var brojSaOpisom = 0;
            foreach (var s in slike)
                if (!string.IsNullOrWhiteSpace(s.Opis)) brojSaOpisom++;

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = naredna,
                PrethodnaSlikaID = prethodna,
                TrenutnaPozicija = i + 1,
                UkupanPortfolio = slike.Count,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }
    }
}
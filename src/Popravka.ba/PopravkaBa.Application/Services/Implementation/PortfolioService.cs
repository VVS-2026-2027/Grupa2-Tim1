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
            {
                if (slike[j].PortfolioSlikaID == slikaID)
                    i = j;
            }

            if (i < 0)
                throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
            var slika = slike[i];

            if (string.IsNullOrEmpty(slika.URL))
                throw new KeyNotFoundException($"Slika {slikaID} nema URL.");

            var ukupno = 0;
            var pozicija = 0;
            var brojSaOpisom = 0;
            for (int j = 0; j < slike.Count; j++)
            {
                if (string.IsNullOrEmpty(slike[j].URL)) continue;
                ukupno++;
                if (slike[j].PortfolioSlikaID <= slikaID) pozicija++;
                if (!string.IsNullOrWhiteSpace(slike[j].Opis)) brojSaOpisom++;
            }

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

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = naredna,
                PrethodnaSlikaID = prethodna,
                TrenutnaPozicija = pozicija,
                UkupanPortfolio = ukupno,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }

        // Code tuning 1: prekid petlje pretrage čim je slika nađena (break).
        public async Task<PrikazPortfolioSlikeDto> DajPrikazSlike2(string izvrsilacID, int slikaID)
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
            {
                if (slike[j].PortfolioSlikaID == slikaID)
                {
                    i = j;
                    break;
                }
            }

            if (i < 0)
                throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
            var slika = slike[i];

            if (string.IsNullOrEmpty(slika.URL))
                throw new KeyNotFoundException($"Slika {slikaID} nema URL.");

            var ukupno = 0;
            var pozicija = 0;
            var brojSaOpisom = 0;
            for (int j = 0; j < slike.Count; j++)
            {
                if (string.IsNullOrEmpty(slike[j].URL)) continue;
                ukupno++;
                if (slike[j].PortfolioSlikaID <= slikaID) pozicija++;
                if (!string.IsNullOrWhiteSpace(slike[j].Opis)) brojSaOpisom++;
            }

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

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = naredna,
                PrethodnaSlikaID = prethodna,
                TrenutnaPozicija = pozicija,
                UkupanPortfolio = ukupno,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }

        // Code tuning 2: slike.Count se čita jednom, prije petlji.
        public async Task<PrikazPortfolioSlikeDto> DajPrikazSlike3(string izvrsilacID, int slikaID)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(izvrsilacID);

            if (slikaID <= 0)
                throw new ArgumentOutOfRangeException(nameof(slikaID), "slikaID mora biti veći od 0.");

            var izvrsilac = await _izvrsilacRepository.DajProfilPoIdAsync(izvrsilacID)
                ?? throw new KeyNotFoundException($"Majstor {izvrsilacID} ne postoji.");
            var slike = (izvrsilac.SlikePortfolija ?? new List<PortfolioSlika>())
                .OrderBy(s => s.PortfolioSlikaID).ToList();

            var brojSlika = slike.Count;

            if (brojSlika == 0)
                throw new KeyNotFoundException($"Portfolio majstora {izvrsilacID} je prazan.");

            var i = -1;
            for (int j = 0; j < brojSlika; j++)
            {
                if (slike[j].PortfolioSlikaID == slikaID)
                {
                    i = j;
                    break;
                }
            }

            if (i < 0)
                throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
            var slika = slike[i];

            if (string.IsNullOrEmpty(slika.URL))
                throw new KeyNotFoundException($"Slika {slikaID} nema URL.");

            var ukupno = 0;
            var pozicija = 0;
            var brojSaOpisom = 0;
            for (int j = 0; j < brojSlika; j++)
            {
                if (string.IsNullOrEmpty(slike[j].URL)) continue;
                ukupno++;
                if (slike[j].PortfolioSlikaID <= slikaID) pozicija++;
                if (!string.IsNullOrWhiteSpace(slike[j].Opis)) brojSaOpisom++;
            }

            int? prethodna = null, naredna = null;

            for (int k = 1; k < brojSlika; k++)
            {
                var kandidat = slike[(i - k + brojSlika) % brojSlika];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                prethodna = kandidat.PortfolioSlikaID;
                break;
            }

            for (int k = 1; k < brojSlika; k++)
            {
                var kandidat = slike[(i + k) % brojSlika];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                naredna = kandidat.PortfolioSlikaID;
                break;
            }

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = naredna,
                PrethodnaSlikaID = prethodna,
                TrenutnaPozicija = pozicija,
                UkupanPortfolio = ukupno,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }

        // Code tuning 3: slike[j] se u petlji brojanja čuva u lokalnoj varijabli.
        public async Task<PrikazPortfolioSlikeDto> DajPrikazSlike4(string izvrsilacID, int slikaID)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(izvrsilacID);

            if (slikaID <= 0)
                throw new ArgumentOutOfRangeException(nameof(slikaID), "slikaID mora biti veći od 0.");

            var izvrsilac = await _izvrsilacRepository.DajProfilPoIdAsync(izvrsilacID)
                ?? throw new KeyNotFoundException($"Majstor {izvrsilacID} ne postoji.");
            var slike = (izvrsilac.SlikePortfolija ?? new List<PortfolioSlika>())
                .OrderBy(s => s.PortfolioSlikaID).ToList();

            var brojSlika = slike.Count;

            if (brojSlika == 0)
                throw new KeyNotFoundException($"Portfolio majstora {izvrsilacID} je prazan.");

            var i = -1;
            for (int j = 0; j < brojSlika; j++)
            {
                if (slike[j].PortfolioSlikaID == slikaID)
                {
                    i = j;
                    break;
                }
            }

            if (i < 0)
                throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
            var slika = slike[i];

            if (string.IsNullOrEmpty(slika.URL))
                throw new KeyNotFoundException($"Slika {slikaID} nema URL.");

            var ukupno = 0;
            var pozicija = 0;
            var brojSaOpisom = 0;
            for (int j = 0; j < brojSlika; j++)
            {
                var trenutna = slike[j];
                if (string.IsNullOrEmpty(trenutna.URL)) continue;
                ukupno++;
                if (trenutna.PortfolioSlikaID <= slikaID) pozicija++;
                if (!string.IsNullOrWhiteSpace(trenutna.Opis)) brojSaOpisom++;
            }

            int? prethodna = null, naredna = null;

            for (int k = 1; k < brojSlika; k++)
            {
                var kandidat = slike[(i - k + brojSlika) % brojSlika];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                prethodna = kandidat.PortfolioSlikaID;
                break;
            }

            for (int k = 1; k < brojSlika; k++)
            {
                var kandidat = slike[(i + k) % brojSlika];
                if (string.IsNullOrEmpty(kandidat.URL)) continue;
                naredna = kandidat.PortfolioSlikaID;
                break;
            }

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = naredna,
                PrethodnaSlikaID = prethodna,
                TrenutnaPozicija = pozicija,
                UkupanPortfolio = ukupno,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }

        // Refaktorisana verzija (polazi od DajPrikazSlike4)
        public async Task<PrikazPortfolioSlikeDto> DajPrikazSlike5(string izvrsilacID, int slikaID)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(izvrsilacID);

            if (slikaID <= 0)
                throw new ArgumentOutOfRangeException(nameof(slikaID), "slikaID mora biti veći od 0.");

            var slike = await DajSortiraneSlike(izvrsilacID);
            var indeks = NadjiIndeks(slike, slikaID);
            var slika = slike[indeks];

            if (string.IsNullOrEmpty(slika.URL))
                throw new KeyNotFoundException($"Slika {slikaID} nema URL.");

            var (ukupno, pozicija, brojSaOpisom) = Prebroji(slike, slikaID);

            return new PrikazPortfolioSlikeDto
            {
                SlikaID = slika.PortfolioSlikaID,
                NarednaSlikaID = NadjiSusjednu(slike, indeks, 1),
                PrethodnaSlikaID = NadjiSusjednu(slike, indeks, -1),
                TrenutnaPozicija = pozicija,
                UkupanPortfolio = ukupno,
                BrojSlikaSaOpisom = brojSaOpisom,
                Opis = slika.Opis,
                URL = slika.URL
            };
        }

        private async Task<List<PortfolioSlika>> DajSortiraneSlike(string izvrsilacID)
        {
            var izvrsilac = await _izvrsilacRepository.DajProfilPoIdAsync(izvrsilacID)
                ?? throw new KeyNotFoundException($"Majstor {izvrsilacID} ne postoji.");
            var slike = (izvrsilac.SlikePortfolija ?? new List<PortfolioSlika>())
                .OrderBy(s => s.PortfolioSlikaID).ToList();

            if (slike.Count == 0)
                throw new KeyNotFoundException($"Portfolio majstora {izvrsilacID} je prazan.");

            return slike;
        }

        private static int NadjiIndeks(List<PortfolioSlika> slike, int slikaID)
        {
            var brojSlika = slike.Count;
            for (int j = 0; j < brojSlika; j++)
            {
                if (slike[j].PortfolioSlikaID == slikaID)
                    return j;
            }

            throw new KeyNotFoundException($"Slika {slikaID} nije u portfoliju traženog majstora.");
        }

        private static (int Ukupno, int Pozicija, int SaOpisom) Prebroji(List<PortfolioSlika> slike, int slikaID)
        {
            int ukupno = 0, pozicija = 0, saOpisom = 0;
            var brojSlika = slike.Count;
            for (int j = 0; j < brojSlika; j++)
            {
                var trenutna = slike[j];
                if (string.IsNullOrEmpty(trenutna.URL)) continue;
                ukupno++;
                if (trenutna.PortfolioSlikaID <= slikaID) pozicija++;
                if (!string.IsNullOrWhiteSpace(trenutna.Opis)) saOpisom++;
            }

            return (ukupno, pozicija, saOpisom);
        }

        private static int? NadjiSusjednu(List<PortfolioSlika> slike, int indeks, int smjer)
        {
            var brojSlika = slike.Count;
            for (int k = 1; k < brojSlika; k++)
            {
                var kandidat = slike[(indeks + smjer * k + brojSlika) % brojSlika];
                if (!string.IsNullOrEmpty(kandidat.URL))
                    return kandidat.PortfolioSlikaID;
            }

            return null;
        }
    }
}

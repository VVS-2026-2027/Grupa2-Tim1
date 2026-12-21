using PopravkaBa.Application.DTOs;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Application.Services.Implementation
{
    public class PrijavaOglasService : IPrijavaOglasService
    {
        private readonly IPrijavaRadnoMjestoRepository _prijavaRepo;
        private readonly IOglasRadnoMjestoRepository _oglasRepo;

        public PrijavaOglasService(IPrijavaRadnoMjestoRepository prijavaRepo, IOglasRadnoMjestoRepository oglasRepo)
        {
            _prijavaRepo = prijavaRepo;
            _oglasRepo = oglasRepo;
        }

        public async Task<PrijavaRadnoMjesto?> DajPrijavuPoId(int prijavaId) =>
            await _prijavaRepo.DajPoIdAsync(prijavaId);

        public async Task<IEnumerable<PrijavaRadnoMjesto>> DajSvePrijave(int oglasId) =>
            await _prijavaRepo.DajSvePrijaveOglasaAsync(oglasId);

        public async Task KreirajPrijavu(KreirajPrijavaRadnoMjestoDto dto)
        {
            var oglas = await _oglasRepo.DajPoIdAsync(dto.OglasID)
                ?? throw new KeyNotFoundException($"Oglas {dto.OglasID} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.Prijave?.Any(p => p.MajstorID == dto.MajstorID) ?? false)
                throw new InvalidOperationException("Već ste se prijavili na ovaj oglas.");

            var prijava = new PrijavaRadnoMjesto
            {
                OglasID = dto.OglasID,
                MajstorID = dto.MajstorID,
                VrijemePrijave = DateTime.UtcNow,
                StatusPrijave = Status.NaCekanju
            };

            await _prijavaRepo.DodajAsync(prijava);
        }

        public async Task<bool> PrihvatiPonudu(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            // Prijava koja je već prihvaćena ili odbijena ne može se ponovo prihvatiti
            if (prijava.StatusPrijave != Status.NaCekanju)
                throw new InvalidOperationException("Prijava je već obrađena.");

            var oglas = await _oglasRepo.DajPoIdAsync(prijava.OglasID)
                ?? throw new KeyNotFoundException($"Oglas {prijava.OglasID} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.BrojIzvrsilaca <= 0)
                throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.");

            // Prihvati ovu prijavu
            prijava.StatusPrijave = Status.Prihvaceno;
            await _prijavaRepo.UrediAsync(prijava);

            // Dohvati sve prijave na oglasu i prebroj ih po statusu
            var svePrijave = await _prijavaRepo.DajSvePrijaveOglasaAsync(prijava.OglasID);

            int prihvacene = 0;
            int brojNaCekanju = 0;
            foreach (var p in svePrijave)
            {
                if (p.StatusPrijave == Status.Prihvaceno)
                    prihvacene++;
                else if (p.StatusPrijave == Status.NaCekanju)
                    brojNaCekanju++;
            }

            // Preostala mjesta ne mogu biti negativna
            int preostalaMjesta = oglas.BrojIzvrsilaca - prihvacene;
            if (preostalaMjesta < 0)
                preostalaMjesta = 0;

            // Ako na čekanju ima više prijava nego slobodnih mjesta, odbij višak (najkasnije prijave)
            int visak = brojNaCekanju - preostalaMjesta;
            if (visak > 0)
            {
                var zaOdbijanje = svePrijave
                    .Where(p => p.StatusPrijave == Status.NaCekanju)
                    .OrderByDescending(p => p.VrijemePrijave)
                    .Take(visak)
                    .ToList();

                foreach (var p in zaOdbijanje)
                {
                    p.StatusPrijave = Status.Odbijeno;
                    await _prijavaRepo.UrediAsync(p);
                }
            }

            // Nema slobodnih mjesta: oglas je popunjen i postaje neaktivan
            if (preostalaMjesta == 0)
            {
                oglas.StatusOglasa = Status.Neaktivan;
                await _oglasRepo.UrediAsync(oglas);
                return true;
            }

            return false;
        }

        // Code tuning, tehnika 1: jamming (spajanje petlji).
        // Prijave na čekanju se skupljaju u istoj petlji u kojoj se broje prihvaćene,
        // pa nestaje drugi prolaz kroz sve prijave (Where) prije sortiranja.
        public async Task<bool> PrihvatiPonudu2(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            // Prijava koja je već prihvaćena ili odbijena ne može se ponovo prihvatiti
            if (prijava.StatusPrijave != Status.NaCekanju)
                throw new InvalidOperationException("Prijava je već obrađena.");

            var oglas = await _oglasRepo.DajPoIdAsync(prijava.OglasID)
                ?? throw new KeyNotFoundException($"Oglas {prijava.OglasID} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.BrojIzvrsilaca <= 0)
                throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.");

            // Prihvati ovu prijavu
            prijava.StatusPrijave = Status.Prihvaceno;
            await _prijavaRepo.UrediAsync(prijava);

            // Dohvati sve prijave na oglasu i prebroj ih po statusu
            var svePrijave = await _prijavaRepo.DajSvePrijaveOglasaAsync(prijava.OglasID);

            int prihvacene = 0;
            var naCekanju = new List<PrijavaRadnoMjesto>();
            foreach (var p in svePrijave)
            {
                if (p.StatusPrijave == Status.Prihvaceno)
                    prihvacene++;
                else if (p.StatusPrijave == Status.NaCekanju)
                    naCekanju.Add(p);
            }

            // Preostala mjesta ne mogu biti negativna
            int preostalaMjesta = oglas.BrojIzvrsilaca - prihvacene;
            if (preostalaMjesta < 0)
                preostalaMjesta = 0;

            // Ako na čekanju ima više prijava nego slobodnih mjesta, odbij višak (najkasnije prijave)
            int visak = naCekanju.Count - preostalaMjesta;
            if (visak > 0)
            {
                var zaOdbijanje = naCekanju
                    .OrderByDescending(p => p.VrijemePrijave)
                    .Take(visak)
                    .ToList();

                foreach (var p in zaOdbijanje)
                {
                    p.StatusPrijave = Status.Odbijeno;
                    await _prijavaRepo.UrediAsync(p);
                }
            }

            // Nema slobodnih mjesta: oglas je popunjen i postaje neaktivan
            if (preostalaMjesta == 0)
            {
                oglas.StatusOglasa = Status.Neaktivan;
                await _oglasRepo.UrediAsync(oglas);
                return true;
            }

            return false;
        }


        // Code tuning, tehnika 2: uređivanje testova po frekvenciji.
        // Na otvorenom oglasu je većina prijava na čekanju (prihvaćenih je najviše BrojIzvrsilaca),
        // pa se status NaCekanju provjerava prvi i većina prijava prolazi sa jednim poređenjem.
        public async Task<bool> PrihvatiPonudu3(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            // Prijava koja je već prihvaćena ili odbijena ne može se ponovo prihvatiti
            if (prijava.StatusPrijave != Status.NaCekanju)
                throw new InvalidOperationException("Prijava je već obrađena.");

            var oglas = await _oglasRepo.DajPoIdAsync(prijava.OglasID)
                ?? throw new KeyNotFoundException($"Oglas {prijava.OglasID} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.BrojIzvrsilaca <= 0)
                throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.");

            // Prihvati ovu prijavu
            prijava.StatusPrijave = Status.Prihvaceno;
            await _prijavaRepo.UrediAsync(prijava);

            // Dohvati sve prijave na oglasu i prebroj ih po statusu
            var svePrijave = await _prijavaRepo.DajSvePrijaveOglasaAsync(prijava.OglasID);

            int prihvacene = 0;
            var naCekanju = new List<PrijavaRadnoMjesto>();
            foreach (var p in svePrijave)
            {
                if (p.StatusPrijave == Status.NaCekanju)
                    naCekanju.Add(p);
                else if (p.StatusPrijave == Status.Prihvaceno)
                    prihvacene++;
            }

            // Preostala mjesta ne mogu biti negativna
            int preostalaMjesta = oglas.BrojIzvrsilaca - prihvacene;
            if (preostalaMjesta < 0)
                preostalaMjesta = 0;

            // Ako na čekanju ima više prijava nego slobodnih mjesta, odbij višak (najkasnije prijave)
            int visak = naCekanju.Count - preostalaMjesta;
            if (visak > 0)
            {
                var zaOdbijanje = naCekanju
                    .OrderByDescending(p => p.VrijemePrijave)
                    .Take(visak)
                    .ToList();

                foreach (var p in zaOdbijanje)
                {
                    p.StatusPrijave = Status.Odbijeno;
                    await _prijavaRepo.UrediAsync(p);
                }
            }

            // Nema slobodnih mjesta: oglas je popunjen i postaje neaktivan
            if (preostalaMjesta == 0)
            {
                oglas.StatusOglasa = Status.Neaktivan;
                await _oglasRepo.UrediAsync(oglas);
                return true;
            }

            return false;
        }


        // Code tuning, tehnika 3: eliminacija zajedničkih podizraza.
        // Status prijave se u petlji čita jednom i čuva u lokalnoj varijabli,
        // umjesto da se svojstvo p.StatusPrijave čita u svakom poređenju.
        public async Task<bool> PrihvatiPonudu4(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            // Prijava koja je već prihvaćena ili odbijena ne može se ponovo prihvatiti
            if (prijava.StatusPrijave != Status.NaCekanju)
                throw new InvalidOperationException("Prijava je već obrađena.");

            var oglas = await _oglasRepo.DajPoIdAsync(prijava.OglasID)
                ?? throw new KeyNotFoundException($"Oglas {prijava.OglasID} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.BrojIzvrsilaca <= 0)
                throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.");

            // Prihvati ovu prijavu
            prijava.StatusPrijave = Status.Prihvaceno;
            await _prijavaRepo.UrediAsync(prijava);

            // Dohvati sve prijave na oglasu i prebroj ih po statusu
            var svePrijave = await _prijavaRepo.DajSvePrijaveOglasaAsync(prijava.OglasID);

            int prihvacene = 0;
            var naCekanju = new List<PrijavaRadnoMjesto>();
            foreach (var p in svePrijave)
            {
                var status = p.StatusPrijave;
                if (status == Status.NaCekanju)
                    naCekanju.Add(p);
                else if (status == Status.Prihvaceno)
                    prihvacene++;
            }

            // Preostala mjesta ne mogu biti negativna
            int preostalaMjesta = oglas.BrojIzvrsilaca - prihvacene;
            if (preostalaMjesta < 0)
                preostalaMjesta = 0;

            // Ako na čekanju ima više prijava nego slobodnih mjesta, odbij višak (najkasnije prijave)
            int visak = naCekanju.Count - preostalaMjesta;
            if (visak > 0)
            {
                var zaOdbijanje = naCekanju
                    .OrderByDescending(p => p.VrijemePrijave)
                    .Take(visak)
                    .ToList();

                foreach (var p in zaOdbijanje)
                {
                    p.StatusPrijave = Status.Odbijeno;
                    await _prijavaRepo.UrediAsync(p);
                }
            }

            // Nema slobodnih mjesta: oglas je popunjen i postaje neaktivan
            if (preostalaMjesta == 0)
            {
                oglas.StatusOglasa = Status.Neaktivan;
                await _oglasRepo.UrediAsync(oglas);
                return true;
            }

            return false;
        }


        public async Task OdbijPrijavu(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            prijava.StatusPrijave = Status.Odbijeno;
            await _prijavaRepo.UrediAsync(prijava);
        }

        public async Task ObrisiPrijavu(int prijavaId) =>
            await _prijavaRepo.ObrisiAsync(prijavaId);
    }
}

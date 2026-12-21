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
        // Refaktoring: provjere, razvrstavanje i odbijanje viška izdvojeni su u pomoćne metode ispod.
        public async Task<bool> PrihvatiPonudu4(int prijavaId)
        {
            var prijava = await DajPrijavuNaCekanju(prijavaId);
            var oglas = await DajOglasZaPrihvatanje(prijava.OglasID);

            prijava.StatusPrijave = Status.Prihvaceno;
            await _prijavaRepo.UrediAsync(prijava);

            var svePrijave = await _prijavaRepo.DajSvePrijaveOglasaAsync(prijava.OglasID);
            var (prihvacene, naCekanju) = RazvrstajPrijave(svePrijave);

            int preostalaMjesta = Math.Max(0, oglas.BrojIzvrsilaca - prihvacene);
            int visak = naCekanju.Count - preostalaMjesta;
            await OdbijNajkasnijePrijave(naCekanju, visak);

            bool oglasPopunjen = preostalaMjesta == 0;
            if (oglasPopunjen)
            {
                oglas.StatusOglasa = Status.Neaktivan;
                await _oglasRepo.UrediAsync(oglas);
            }

            return oglasPopunjen;
        }

        // Vraća prijavu koja se može prihvatiti: mora postojati i biti na čekanju
        private async Task<PrijavaRadnoMjesto> DajPrijavuNaCekanju(int prijavaId)
        {
            var prijava = await _prijavaRepo.DajPoIdAsync(prijavaId)
                ?? throw new KeyNotFoundException($"Prijava {prijavaId} nije pronađena.");

            if (prijava.StatusPrijave != Status.NaCekanju)
                throw new InvalidOperationException("Prijava je već obrađena.");

            return prijava;
        }

        // Vraća oglas na koji se prijava može prihvatiti: mora postojati, biti aktivan i imati ispravan broj izvršilaca
        private async Task<OglasRadnoMjesto> DajOglasZaPrihvatanje(int oglasId)
        {
            var oglas = await _oglasRepo.DajPoIdAsync(oglasId)
                ?? throw new KeyNotFoundException($"Oglas {oglasId} nije pronađen.");

            if (oglas.StatusOglasa != Status.Aktivan)
                throw new InvalidOperationException("Oglas više nije aktivan.");

            if (oglas.BrojIzvrsilaca <= 0)
                throw new InvalidOperationException("Oglas nema ispravan broj izvršilaca.");

            return oglas;
        }

        // Jedan prolaz kroz prijave: broji prihvaćene i skuplja prijave na čekanju (tuning tehnike 1–3 zadržane)
        private static (int Prihvacene, List<PrijavaRadnoMjesto> NaCekanju) RazvrstajPrijave(
            IEnumerable<PrijavaRadnoMjesto> prijave)
        {
            int prihvacene = 0;
            var naCekanju = new List<PrijavaRadnoMjesto>();
            foreach (var p in prijave)
            {
                var status = p.StatusPrijave;
                if (status == Status.NaCekanju)
                    naCekanju.Add(p);
                else if (status == Status.Prihvaceno)
                    prihvacene++;
            }

            return (prihvacene, naCekanju);
        }

        // Odbija zadani broj najkasnijih prijava na čekanju; bez viška ne radi ništa
        private async Task OdbijNajkasnijePrijave(List<PrijavaRadnoMjesto> naCekanju, int brojZaOdbijanje)
        {
            if (brojZaOdbijanje <= 0)
                return;

            var zaOdbijanje = naCekanju
                .OrderByDescending(p => p.VrijemePrijave)
                .Take(brojZaOdbijanje)
                .ToList();

            foreach (var p in zaOdbijanje)
            {
                p.StatusPrijave = Status.Odbijeno;
                await _prijavaRepo.UrediAsync(p);
            }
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

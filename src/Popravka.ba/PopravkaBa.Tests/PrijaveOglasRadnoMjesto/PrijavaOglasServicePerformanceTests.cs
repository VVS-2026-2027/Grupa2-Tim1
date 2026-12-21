using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using PopravkaBa.Domain.Specifications.Interface;
using PopravkaBa.Infrastructure.Wrappers;
using static PopravkaBa.Tests.PrijaveOglasRadnoMjesto.PrijavaOglasServiceTestHelper;

namespace PopravkaBa.Tests.PrijaveOglasRadnoMjesto;

[TestClass]
public class PrijavaOglasServicePerformanceTests
{
    // Oglas sa 80 mjesta i 100 prijava: odabrana, 9 ranije prihvaćenih i 90 na čekanju.
    // Nakon prihvatanja ostaje 70 mjesta za 90 prijava, pa metoda odbija 20 najkasnijih.
    private const int BrojMjesta = 80;
    private const int BrojPrihvacenih = 9;
    private const int BrojNaCekanju = 90;

    [TestMethod]
    [TestCategory("Performance")]
    public async Task PrihvatiPonudu_SveVerzije_Mjerenje()
    {
        var oglas = new OglasRadnoMjesto { OglasID = OglasId, BrojIzvrsilaca = BrojMjesta, StatusOglasa = Status.Aktivan };
        var odabrana = NovaPrijava(1);
        var prihvacene = Enumerable.Range(0, BrojPrihvacenih)
            .Select(i => NovaPrijava(100 + i, $"p{i}", Status.Prihvaceno, i))
            .ToArray();
        var naCekanju = Enumerable.Range(0, BrojNaCekanju)
            .Select(i => NovaPrijava(200 + i, $"c{i}", Status.NaCekanju, 10 + i))
            .ToArray();
        var svePrijave = prihvacene.Concat(naCekanju).Prepend(odabrana).ToArray();

        var servis = new PrijavaOglasService(new FakePrijavaRepository(odabrana, svePrijave), new FakeOglasRepository(oglas));

        // Metoda mijenja statuse, pa se prije svakog poziva vraća početno stanje (isti trošak za sve verzije)
        void Resetuj()
        {
            odabrana.StatusPrijave = Status.NaCekanju;
            foreach (var p in naCekanju) p.StatusPrijave = Status.NaCekanju;
            oglas.StatusOglasa = Status.Aktivan;
        }

        await Izmjeri("PrihvatiPonudu", () => { Resetuj(); return servis.PrihvatiPonudu(odabrana.ID); });
        await Izmjeri("PrihvatiPonudu2", () => { Resetuj(); return servis.PrihvatiPonudu2(odabrana.ID); });
        await Izmjeri("PrihvatiPonudu3", () => { Resetuj(); return servis.PrihvatiPonudu3(odabrana.ID); });
        await Izmjeri("PrihvatiPonudu4", () => { Resetuj(); return servis.PrihvatiPonudu4(odabrana.ID); });
    }

    // Ručne lažne klase umjesto Moq-a: vraćaju unaprijed pripremljene podatke i ne pamte pozive,
    // pa se mjeri kod metode, a ne trošak mock biblioteke.
    private sealed class FakePrijavaRepository : IPrijavaRadnoMjestoRepository
    {
        private readonly Task<PrijavaRadnoMjesto?> _odabrana;
        private readonly Task<IEnumerable<PrijavaRadnoMjesto>> _svePrijave;

        public FakePrijavaRepository(PrijavaRadnoMjesto odabrana, PrijavaRadnoMjesto[] svePrijave)
        {
            _odabrana = Task.FromResult<PrijavaRadnoMjesto?>(odabrana);
            _svePrijave = Task.FromResult<IEnumerable<PrijavaRadnoMjesto>>(svePrijave);
        }

        public Task<PrijavaRadnoMjesto?> DajPoIdAsync(int id) => _odabrana;
        public Task<IEnumerable<PrijavaRadnoMjesto>> DajSvePrijaveOglasaAsync(int oglasId) => _svePrijave;
        public Task UrediAsync(PrijavaRadnoMjesto prijava) => Task.CompletedTask;
        public Task DodajAsync(PrijavaRadnoMjesto prijava) => throw new NotImplementedException();
        public Task ObrisiAsync(int id) => throw new NotImplementedException();
    }

    private sealed class FakeOglasRepository : IOglasRadnoMjestoRepository
    {
        private readonly Task<OglasRadnoMjesto?> _oglas;

        public FakeOglasRepository(OglasRadnoMjesto oglas) => _oglas = Task.FromResult<OglasRadnoMjesto?>(oglas);

        public Task<OglasRadnoMjesto?> DajPoIdAsync(int id) => _oglas;
        public Task UrediAsync(OglasRadnoMjesto oglas) => Task.CompletedTask;
        public Task<IEnumerable<OglasRadnoMjesto>> DajSveAsync() => throw new NotImplementedException();
        public Task<StraniceniRezultat<OglasRadnoMjesto>> PronadjiAsync(
            ISpecification<OglasRadnoMjesto> spec, int stranica, int stavkiPoStranici) => throw new NotImplementedException();
        public Task DodajAsync(OglasRadnoMjesto oglas) => throw new NotImplementedException();
        public Task ObrisiAsync(int id) => throw new NotImplementedException();
        public Task<IEnumerable<OglasRadnoMjesto>> IzvrsiPretraguTekstaAsync(string pretraga) => throw new NotImplementedException();
        public Task<IEnumerable<OglasRadnoMjesto>> DajNedavneAsync(int topN) => throw new NotImplementedException();
    }
}

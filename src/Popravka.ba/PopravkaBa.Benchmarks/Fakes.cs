using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Models;

namespace PopravkaBa.Benchmarks
{
    // Fake zavisnosti za benchmark: vraćaju fiksne vrijednosti i ne pamte pozive.
    // Moq pamti svaki poziv (Invocations), pa bi memorija rasla sa svakim pokretanjem i iskrivila mjerenje.

    internal sealed class FakeOglasUslugeFacade : IOglasUslugeFacade
    {
        private readonly Task<OglasUsluge?> _oglas;

        public FakeOglasUslugeFacade(OglasUsluge oglas) => _oglas = Task.FromResult<OglasUsluge?>(oglas);

        public Task<OglasUsluge?> DajOglasPoId(int id) => _oglas;

        public Task<IEnumerable<OglasUsluge>> DajSveOglase() => throw new NotImplementedException();
        public Task<IEnumerable<OglasUsluge>> PronadjiOglase(string pretraga, int? lokacija) => throw new NotImplementedException();
        public Task<IEnumerable<Kategorija>> DajSveKategorije() => throw new NotImplementedException();
        public Task<int> ObjaviOglas(ObjaviOglasUslugeDto dto, string vlasnikId) => throw new NotImplementedException();
        public Task UrediOglas(UrediOglasUslugeDto dto) => throw new NotImplementedException();
        public Task ObrisiOglas(int oglasId) => throw new NotImplementedException();
        public Task<int> DajBrojZavrsenihAsync() => throw new NotImplementedException();
    }

    internal sealed class FakePonudaUslugeService : IPonudaUslugeService
    {
        private readonly Task<decimal?> _prosjek;

        public FakePonudaUslugeService(decimal? prosjek) => _prosjek = Task.FromResult(prosjek);

        public Task<decimal?> DajProsjekCijenePoKategorijama(IEnumerable<int> kategorijeIds) => _prosjek;

        public Task<IEnumerable<PonudaUsluge>> DajSvePonude() => throw new NotImplementedException();
        public Task<IEnumerable<PonudaUsluge>> DajSvePonudeOglasa(int oglasId) => throw new NotImplementedException();
        public Task<IEnumerable<PonudaUsluge>> DajSvePonudeIzvrsioca(string izvrsilacId) => throw new NotImplementedException();
        public Task<PonudaUsluge?> DajPonuduPoId(int id) => throw new NotImplementedException();
        public Task PosaljiPonudu(KreirajPonudaUslugeDto dto, string izvrsilacId) => throw new NotImplementedException();
        public Task PrihvatiPonudu(int ponudaId) => throw new NotImplementedException();
        public Task OdbijPonudu(int ponudaId) => throw new NotImplementedException();
        public Task ZavrsiPosao(int oglasId, string klijentId) => throw new NotImplementedException();
        public Task ObrisiPonudu(int ponudaId) => throw new NotImplementedException();
    }

    internal sealed class FakeRecenzijaService : IRecenzijaService
    {
        private static readonly Task<bool> Moze = Task.FromResult(true);

        public Task<bool> MozeOstavitiRecenziju(string klijentId, string izvrsilacId) => Moze;

        public Task<IEnumerable<Recenzija>> DajSveRecenzije() => throw new NotImplementedException();
        public Task<IEnumerable<Recenzija>> DajRecenzijePoId(string izvrsilacId) => throw new NotImplementedException();
        public Task<IEnumerable<Recenzija>> DajRecenzijeKlijenta(string klijentId) => throw new NotImplementedException();
        public Task<IEnumerable<Recenzija>> DajPrijavljeneRecenzije() => throw new NotImplementedException();
        public Task<Recenzija?> DajRecenzijuPoId(int id) => throw new NotImplementedException();
        public Task ObjaviRecenziju(KreirajRecenzijuDto dto, string klijentId) => throw new NotImplementedException();
        public Task PrijaviRecenziju(PrijaviRecenzijuDto dto) => throw new NotImplementedException();
        public Task ObrisiRecenziju(int recenzijaId) => throw new NotImplementedException();
        public Task OdbaciPrijavu(int recenzijaId) => throw new NotImplementedException();
    }

    // Prijavljeni korisnik je uvijek isti; FindByIdAsync vraća novog korisnika kao što bi vratila baza
    internal sealed class FakeUserManager : UserManager<ApplicationUser>
    {
        private readonly string _korisnikId;

        public FakeUserManager(IUserStore<ApplicationUser> store, string korisnikId)
            : base(store, null!, null!, null!, null!, null!, null!, null!, null!) => _korisnikId = korisnikId;

        public override string? GetUserId(ClaimsPrincipal principal) => _korisnikId;

        public override Task<ApplicationUser?> FindByIdAsync(string userId) =>
            Task.FromResult<ApplicationUser?>(new ApplicationUser { Id = userId, UserName = userId });
    }
}

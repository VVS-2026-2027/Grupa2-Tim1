using BenchmarkDotNet.Attributes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using System.Security.Claims;



namespace PopravkaBa.Benchmarks
{
    [MemoryDiagnoser]
    public class DetaljiBenchmark
    {
        private const string VlasnikID = "v1";
        private OglasUslugeController _oglasUslugeController = null!;

        [Params(10,100)]
        public int BrojPonuda { get; set; }

        [GlobalSetup]
        public void Setup()
        {
            var ponude = Enumerable.Range(1,BrojPonuda).Select(i => new PonudaUsluge
            {
                ID = i,
                OglasUslugeID = 1,
                IzvrsilacID = $"m{i}",
                Izvrsilac = new Majstor { Id=$"m{i}", Ime = "Mahmut", Prezime = $"{i}.", UserName = $"maki{i}"},

                Cijena = i % 2 == 0 ? 100 + i : null,
                StatusPonude = i == BrojPonuda ? Status.Isporuceno : Status.Odbijeno,
                Poruka = "Mogu sutra"
            }).ToList();

            var oglas = new OglasUsluge
            {
                OglasID = 1,
                Naslov = "Krečenje stana",
                Opis = "Treba okrečiti stan",
                VlasnikOglasaID = VlasnikID,
                StatusOglasa = Status.Isporuceno,
                Ponude = ponude,
                Kategorije = Enumerable.Range(1, 3).Select(k => new OglasKategorija
                {
                    KategorijaID = k,
                    Kategorija = new Kategorija { ID = k, Naziv = $"Kategorija {k}" }
                }).ToList()
            };
            // Fake zavisnosti (Fakes.cs) umjesto Moq-a: ne pamte pozive, pa memorija ne raste tokom mjerenja
            _oglasUslugeController = new OglasUslugeController(new FakeOglasUslugeFacade(oglas), Mock.Of<IMjestoService>(),
                new FakeUserManager(Mock.Of<IUserStore<ApplicationUser>>(), VlasnikID), new FakePonudaUslugeService(120m),
                new FakeRecenzijaService(), NullLogger<OglasUslugeController>.Instance, Mock.Of<IFileStorage>());

            var korisnik = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
            new Claim(ClaimTypes.NameIdentifier, VlasnikID),
            new Claim(ClaimTypes.Role, "Klijent")
        }, "Test"));
            _oglasUslugeController.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = korisnik } };
        }

        [Benchmark(Baseline = true)]
        public Task<IActionResult> Detalji() => _oglasUslugeController.Detalji(1);
        [Benchmark]
        public Task<IActionResult> Detalji2() => _oglasUslugeController.Detalji2(1);
        [Benchmark]
        public Task<IActionResult> Detalji3() => _oglasUslugeController.Detalji3(1);
        [Benchmark]
        public Task<IActionResult> Detalji4() => _oglasUslugeController.Detalji4(1);

    }
}

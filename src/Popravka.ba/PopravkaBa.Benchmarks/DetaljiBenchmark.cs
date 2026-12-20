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
            var fasada = new Mock<IOglasUslugeFacade>();
            fasada.Setup(f => f.DajOglasPoId(1)).ReturnsAsync(oglas);

            var ponudeServis = new Mock<IPonudaUslugeService>();
            ponudeServis.Setup(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>())).ReturnsAsync(120m);

            var recenzije = new Mock<IRecenzijaService>();
            recenzije.Setup(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(true);

            var userManager = new Mock<UserManager<ApplicationUser>>(
                Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
            userManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns(VlasnikID);
            userManager.Setup(m => m.FindByIdAsync(It.IsAny<string>()))
                .ReturnsAsync((string id) => new ApplicationUser { Id = id, UserName = id });

            _oglasUslugeController = new OglasUslugeController(fasada.Object, Mock.Of<IMjestoService>(), userManager.Object,
                ponudeServis.Object, recenzije.Object, NullLogger<OglasUslugeController>.Instance, Mock.Of<IFileStorage>());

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

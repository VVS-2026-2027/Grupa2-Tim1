using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using static PopravkaBa.Tests.Oglasi.OglasiTestHelper;

namespace PopravkaBa.Tests.Oglasi;

[TestClass]
[TestCategory("Performance")]
public class OglasRadnoMjestoPerformanceTests
{
    private const int BrojPrijava = 200;
    private const int BrojKategorija = 32;
    private const int BrojPoziva = 1_000;
    private const int BrojSerija = 5;
    private const int WarmupPoziva = 200;

    [TestMethod]
    public async Task Detalji_SveVerzije_Mjerenje()
    {
        var kontroler = NapraviKontroler();

        await Izmjeri("Detalji",  () => Pozovi(kontroler, 1, 1));
        await Izmjeri("Detalji2", () => Pozovi(kontroler, 2, 1));
        await Izmjeri("Detalji3", () => Pozovi(kontroler, 3, 1));
        await Izmjeri("Detalji4", () => Pozovi(kontroler, 4, 1));
    }

    private static Task<IActionResult> Pozovi(OglasRadnoMjestoController kontroler, int verzija, int id) => verzija switch
    {
        1 => kontroler.Detalji(id),
        2 => kontroler.Detalji2(id),
        3 => kontroler.Detalji3(id),
        _ => kontroler.Detalji4(id)
    };

    private static OglasRadnoMjestoController NapraviKontroler()
    {
        var oglas = OglasRadnoMjesto(1);
        oglas.Mjesto = new Mjesto { Naziv = "Sarajevo" };
        oglas.BrojIzvrsilaca = 10;
        oglas.Kategorije = Enumerable.Range(0, BrojKategorija)
            .Select(i => new OglasKategorija
            {
                Kategorija = i % 4 == 3 ? null! : new Kategorija { Naziv = $"Kategorija {i}" }
            })
            .ToList();

        var korisnici = new Dictionary<string, Task<ApplicationUser?>>
        {
            [VlasnikId] = Task.FromResult<ApplicationUser?>(new ApplicationUser
            {
                Id = VlasnikId,
                UserName = "firma",
                Ime = "Firma",
                Prezime = "Test",
                Slika = "/firma.png"
            })
        };

        var prijave = new List<PrijavaRadnoMjesto>(BrojPrijava);
        for (int i = 0; i < BrojPrijava; i++)
        {
            var majstor = new Majstor
            {
                Id = $"m{i}",
                UserName = $"majstor{i}",
                Ime = "Majstor",
                Prezime = $"Broj {i}",
                Slika = $"/m{i}.png",
                ProsjecnaOcjena = 1 + (i % 5),
                BrojRecenzija = i,
                Kategorije = new List<IzvrsilacKategorija>
                {
                    new() { Kategorija = new Kategorija { Naziv = "Vodoinstalater" } }
                }
            };
            korisnici[majstor.Id] = Task.FromResult<ApplicationUser?>(majstor);
            prijave.Add(new PrijavaRadnoMjesto
            {
                ID = i + 1,
                OglasID = 1,
                MajstorID = majstor.Id,
                Majstor = majstor,
                StatusPrijave = (i % 4) switch
                {
                    0 => Status.Prihvaceno,
                    1 => Status.NaCekanju,
                    2 => Status.Odbijeno,
                    _ => Status.Aktivan
                },
                VrijemePrijave = new DateTime(2026, 11, 10, 0, 0, 0, DateTimeKind.Utc)
            });
        }
        oglas.Prijave = prijave;

        var userManager = new BrziUserManager(korisnici);
        var fasada = new Mock<IOglasRadnoMjestoFacade>();
        fasada.Setup(f => f.DajOglasPoId(1)).ReturnsAsync(oglas);

        var kontroler = new OglasRadnoMjestoController(
            fasada.Object,
            Mock.Of<IMjestoService>(),
            Mock.Of<IFileStorage>(),
            userManager,
            NullLogger<OglasRadnoMjestoController>.Instance,
            Mock.Of<IPrijavaOglasService>());

        // Trenutni korisnik je posljednji prijavljeni majstor, pa baseline Any prolazi kroz cijelu listu.
        PostaviKorisnika(kontroler, $"m{BrojPrijava - 1}", "Majstor");
        return kontroler;
    }

    private static void PostaviKorisnika(Controller kontroler, string id, params string[] uloge)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, id),
            new(ClaimTypes.Name, id)
        };
        claims.AddRange(uloge.Select(u => new Claim(ClaimTypes.Role, u)));
        var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) };
        kontroler.ControllerContext = new ControllerContext { HttpContext = http };
        kontroler.TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>());
        kontroler.Url = Mock.Of<IUrlHelper>();
    }

    private static async Task Izmjeri(string naziv, Func<Task> poziv)
    {
        for (int i = 0; i < WarmupPoziva; i++) await poziv();

        var vremena = new List<double>(BrojSerija);
        var alokacije = new List<long>(BrojSerija);
        for (int s = 0; s < BrojSerija; s++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long prije = GC.GetTotalAllocatedBytes(precise: true);
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < BrojPoziva; i++) await poziv();
            sw.Stop();
            long ukupnoAlocirano = GC.GetTotalAllocatedBytes(precise: true) - prije;

            vremena.Add(sw.Elapsed.TotalMilliseconds * 1000 / BrojPoziva);
            alokacije.Add(ukupnoAlocirano / BrojPoziva);
        }

        vremena.Sort();
        alokacije.Sort();
        Console.WriteLine(
            $"{naziv}: {vremena[BrojSerija / 2]:F3} us/poziv, {alokacije[BrojSerija / 2]} B/poziv " +
            $"(medijan od {BrojSerija} serija, {BrojPoziva} poziva po seriji, {BrojPrijava} prijava)");
    }

    // Brzi UserManager bez Moq dispačera u petlji; FindByIdAsync vraća unaprijed spremljen Task.
    private sealed class BrziUserManager : UserManager<ApplicationUser>
    {
        private readonly Dictionary<string, Task<ApplicationUser?>> _korisnici;

        public BrziUserManager(Dictionary<string, Task<ApplicationUser?>> korisnici)
            : base(
                Mock.Of<IUserStore<ApplicationUser>>(),
                Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
                new PasswordHasher<ApplicationUser>(),
                Array.Empty<IUserValidator<ApplicationUser>>(),
                Array.Empty<IPasswordValidator<ApplicationUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                null!,
                NullLogger<UserManager<ApplicationUser>>.Instance)
        {
            _korisnici = korisnici;
        }

        public override Task<ApplicationUser?> FindByIdAsync(string userId) =>
            _korisnici.TryGetValue(userId, out var korisnik) ? korisnik : Task.FromResult<ApplicationUser?>(null);
    }
}

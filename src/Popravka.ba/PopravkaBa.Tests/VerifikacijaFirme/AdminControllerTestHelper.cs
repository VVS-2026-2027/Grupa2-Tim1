using Microsoft.AspNetCore.Mvc;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using PopravkaBa.Web.Models.ViewModels;

namespace PopravkaBa.Tests.VerifikacijaFirme;

// Pomoćne metode za testove administratorskog kontrolera
internal static class AdminControllerTestHelper
{
    // Firma sa jednom kategorijom bez naziva i jednom stvarnom kategorijom
    internal static Firma FirmaSaKategorijom() => new()
    {
        Id = "f1", UserName = "haso.instalacije", Email = "firma@popravka.ba", NazivFirme = "Haso instalacije d.o.o.",
        Kategorije = new List<IzvrsilacKategorija>
        {
            new() { Kategorija = null! },
            new() { Kategorija = new Kategorija { Naziv = "Vodoinstalacije" } }
        }
    };

    internal static Recenzija PrijavljenaRecenzija(IzvrsilacUsluge? izvrsilac) => new()
    {
        RecenzijaID = 3, Komentar = "Nije došao", Izvrsilac = izvrsilac!, Prijavljena = true,
        RazlogPrijave = "Uvredljiv sadržaj", DatumPrijave = new DateTime(2026, 11, 18, 0, 0, 0, DateTimeKind.Utc)
    };

    // Model pogleda koji vrati akcija Index (ne zove se Index jer bi akcija kontrolera imala prednost)
    internal static async Task<AdminDashboardViewModel> ModelIndexa(this AdminController kontroler) =>
        (AdminDashboardViewModel)((ViewResult)await kontroler.Index()).Model!;
}

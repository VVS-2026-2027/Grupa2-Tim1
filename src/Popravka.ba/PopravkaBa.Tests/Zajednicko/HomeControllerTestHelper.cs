using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using PopravkaBa.Web.Models.ViewModels;

namespace PopravkaBa.Tests.Zajednicko;

// Pomoćne metode za testove početne stranice i stranice greške
internal static class HomeControllerTestHelper
{
    // Model pogleda koji vrati akcija Index (ne zove se Index jer bi akcija kontrolera imala prednost)
    internal static async Task<HomeViewModel> ModelIndexa(this HomeController kontroler) =>
        (HomeViewModel)((ViewResult)await kontroler.Index()).Model!;

    internal static T SaVlasnikom<T>(T oglas, string ime, string prezime) where T : Oglas
    {
        oglas.VlasnikOglasa = new Klijent { Ime = ime, Prezime = prezime, Slika = "vlasnik.png" };
        return oglas;
    }

    // Postavi izuzetak u zahtjev, kao što to uradi middleware za greške prije nego pozove akciju Error
    internal static void IzuzetakUZahtjevu(this HomeController kontroler, Exception izuzetak) =>
        kontroler.HttpContext.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature { Error = izuzetak });
}

using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using PopravkaBa.Web.Models.ViewModels;

namespace PopravkaBa.Tests.Oglasi;

// Zajedničke pomoćne metode za testove OglasMajstora, OglasRadnoMjesto i OglasUsluge kontrolera
internal static class OglasControllerTestHelper
{
    internal const string NovaSlikaUrl = "https://example.test/nova.png";

    // GetUserId(User) vraća id iz claima prijavljenog korisnika, pa test mijenja korisnika preko PrijaviKorisnika
    internal static void KorisnikIzClaimova(this Mock<UserManager<ApplicationUser>> userManager) =>
        userManager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>()))
            .Returns((ClaimsPrincipal korisnik) => korisnik.FindFirst(ClaimTypes.NameIdentifier)?.Value);

    internal static IFormFile Fajl(string ime = "slika.png", long velicina = 100)
    {
        var fajl = new Mock<IFormFile>();
        fajl.Setup(f => f.FileName).Returns(ime);
        fajl.Setup(f => f.Length).Returns(velicina);
        fajl.Setup(f => f.ContentType).Returns("image/png");
        fajl.Setup(f => f.OpenReadStream()).Returns(() => new MemoryStream());
        return fajl.Object;
    }

    internal static void ProvjeriPreusmjerenjeNaDetalje(IActionResult rezultat, int id)
    {
        var preusmjerenje = Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual("Detalji", preusmjerenje.ActionName);
        Assert.AreEqual(id, preusmjerenje.RouteValues!["id"]);
    }

    internal static void ProvjeriPreusmjerenjeNaIndex(IActionResult rezultat)
    {
        var preusmjerenje = Assert.IsInstanceOfType<RedirectToActionResult>(rezultat);
        Assert.AreEqual("Index", preusmjerenje.ActionName);
    }

    // Pogled sa istim modelom koji je poslan (forma se vraća korisniku sa greškama)
    internal static void ProvjeriPogledSaModelom(IActionResult rezultat, object model)
    {
        var pogled = Assert.IsInstanceOfType<ViewResult>(rezultat);
        Assert.AreSame(model, pogled.Model);
    }

    // Fasada vraća zadani oglas kad kontroler traži oglas po njegovom id-u
    internal static void PostojiOglas(this Mock<IOglasMajstoraFacade> fasada, OglasMajstora oglas) =>
        fasada.Setup(f => f.DajOglasPoId(oglas.OglasID)).ReturnsAsync(oglas);

    internal static void PostojiOglas(this Mock<IOglasRadnoMjestoFacade> fasada, OglasRadnoMjesto oglas) =>
        fasada.Setup(f => f.DajOglasPoId(oglas.OglasID)).ReturnsAsync(oglas);

    internal static void PostojiOglas(this Mock<IOglasUslugeFacade> fasada, OglasUsluge oglas) =>
        fasada.Setup(f => f.DajOglasPoId(oglas.OglasID)).ReturnsAsync(oglas);

    // Model pogleda koji vrati akcija Detalji (ne zove se Detalji jer bi akcija kontrolera imala prednost)
    internal static async Task<OglasRadnoMjestoDetaljiViewModel> ModelDetalja(this OglasRadnoMjestoController kontroler, int id) =>
        (OglasRadnoMjestoDetaljiViewModel)((ViewResult)await kontroler.Detalji(id)).Model!;

    // Poziva verziju akcije Detalji: 1 = original, 2-4 = verzije nakon code tuninga
    internal static Task<IActionResult> PozoviDetalji(this OglasUslugeController kontroler, int verzija, int id) => verzija switch
    {
        1 => kontroler.Detalji(id),
        2 => kontroler.Detalji2(id),
        3 => kontroler.Detalji3(id),
        _ => kontroler.Detalji4(id)
    };

    internal static async Task<OglasUslugeDetaljiViewModel> ModelDetalja(this OglasUslugeController kontroler, int verzija, int id) =>
        (OglasUslugeDetaljiViewModel)((ViewResult)await kontroler.PozoviDetalji(verzija, id)).Model!;
}

using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using PopravkaBa.Web.Attributes;
using static PopravkaBa.Tests.Nalog.RedirectIfAuthenticatedAttributeTestHelper;

namespace PopravkaBa.Tests.Nalog;

// Filter na stranicama za prijavu i registraciju: prijavljenog korisnika vraća na početnu
[TestClass]
[TestCategory("Controller")]
public class RedirectIfAuthenticatedAttributeTests
{
    [TestMethod]
    [Owner("Aid Mustafić")]
    public void OnActionExecuting_PrijavljenKorisnik_PreusmjeravaNaPocetnu()
    {
        // Arrange
        var kontekst = Kontekst(new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, "haso") }, "Test")));

        // Act
        new RedirectIfAuthenticatedAttribute().OnActionExecuting(kontekst);

        // Assert
        var preusmjerenje = Assert.IsInstanceOfType<RedirectToActionResult>(kontekst.Result);
        Assert.AreEqual("Index", preusmjerenje.ActionName);
        Assert.AreEqual("Home", preusmjerenje.ControllerName);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void OnActionExecuting_NeprijavljenKorisnik_PustaZahtjevDalje()
    {
        // Arrange
        var kontekst = Kontekst(new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        new RedirectIfAuthenticatedAttribute().OnActionExecuting(kontekst);

        // Assert
        Assert.IsNull(kontekst.Result);
    }
}

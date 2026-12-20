using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NuGet.ContentModel;
using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Interface;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using PopravkaBa.Web.Controllers;
using PopravkaBa.Web.Models.ViewModels;
using static PopravkaBa.Tests.Oglasi.OglasControllerTestHelper;
using static PopravkaBa.Tests.Oglasi.OglasiTestHelper;

namespace PopravkaBa.Tests.Oglasi;

[TestClass]
[TestCategory("Controller")]
public class OglasUslugeControllerTests
{
    private Mock<IOglasUslugeFacade> _fasada = null!;
    private Mock<IMjestoService> _mjesta = null!;
    private Mock<UserManager<ApplicationUser>> _userManager = null!;
    private Mock<IPonudaUslugeService> _ponude = null!;
    private Mock<IRecenzijaService> _recenzije = null!;
    private Mock<IFileStorage> _storage = null!;
    private OglasUslugeController _kontroler = null!;
    private Kategorija[] _kategorije = null!;

    [TestInitialize]
    public void Postavi()
    {
        _fasada = new Mock<IOglasUslugeFacade>();
        _mjesta = new Mock<IMjestoService>();
        _userManager = TestHelpers.MockUserManager();
        _ponude = new Mock<IPonudaUslugeService>();
        _recenzije = new Mock<IRecenzijaService>();
        _storage = new Mock<IFileStorage>();
        _kategorije = new[] { new Kategorija { ID = 1, Naziv = "Soboslikarstvo" } };

        _fasada.Setup(f => f.DajSveKategorije()).ReturnsAsync(_kategorije);
        _userManager.KorisnikIzClaimova();

        _kontroler = new OglasUslugeController(_fasada.Object, _mjesta.Object, _userManager.Object, _ponude.Object,
            _recenzije.Object, NullLogger<OglasUslugeController>.Instance, _storage.Object);
        TestHelpers.PrijaviKorisnika(_kontroler, VlasnikId, "Klijent");
    }

    // ---------- Index ----------

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task Index_BezPretrage_PrikazujeSveOglase()
    {
        // Arrange
        var oglasi = new[] { OglasUsluge(1) };
        _fasada.Setup(f => f.DajSveOglase()).ReturnsAsync(oglasi);

        // Act
        var rezultat = await _kontroler.Index(null, null);

        // Assert
        ProvjeriPogledSaModelom(rezultat, oglasi);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task Index_TekstPretrage_PrikazujeRezultatePretrage()
    {
        // Arrange
        var oglasi = new[] { OglasUsluge(2) };
        _fasada.Setup(f => f.PronadjiOglase("krečenje", null)).ReturnsAsync(oglasi);

        // Act
        var rezultat = await _kontroler.Index("krečenje", null);

        // Assert
        ProvjeriPogledSaModelom(rezultat, oglasi);
        Assert.AreEqual("krečenje", _kontroler.ViewData["Search"]);
    }

    // ---------- Detalji ----------

    // White-box: Path coverage: P1 (1->2->20), Oglas ne postoji
    // White-box: Branch coverage: Odluka 1 (oglas is null) = true
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_NepostojeciOglas_VracaNotFound(int verzija)
    {
        // Act
        var rezultat = await _kontroler.PozoviDetalji(verzija, 99);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    // White-box: Path coverage: P2 (1->3->6->7->9->11->12->16->17->20), nema ponuda ni kategorija
    // White-box: Branch coverage: odluke 1 = false, 3 = false, 6 = null, 9 = false, 17 = false
    // White-box: Data flow – DU par prosjecnaCijenaKategorije (def u čvoru 11 -> c-use u viewmodelu)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_OglasBezKategorija_NeTraziProsjekCijene(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsNull(vm.ProsjecnaCijenaPonude);
        _ponude.Verify(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>()), Times.Never);
    }

    // White-box: Path coverage: P3 (1->3->4->6->7->9->11->12->16->17->20), prazna lista ponuda
    // White-box: Branch coverage: odluka 3 = true
    // White-box: Loop coverage: 0 prolaza kroz obje petlje
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PraznaListaPonuda_VracaPraznePonude(int verzija)
    {
        // Arrange
        var oglas = OglasUsluge(1);
        oglas.Ponude = new List<PonudaUsluge>();
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsFalse(vm.Ponude.Any());
    }

    // White-box: Path coverage: P4 (1->3->4->5->4->6->7->9->11->12->16->17->20), jedna ponuda bez cijene
    // White-box: Loop coverage: 1 prolaz kroz prvu petlju, 0 kroz drugu
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PonudaBezCijene_RazlikaOdProsjekaJeNull(int verzija)
    {
        // Arrange
        var oglas = OglasUsluge(1);
        oglas.Ponude = new List<PonudaUsluge> { Ponuda(5, "m1", cijena: null) };
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsNull(vm.Ponude.Single().RazlikaOdProsjeka);
        Assert.IsNull(vm.ProsjecnaCijenaPonude);
    }

    // White-box: Path coverage – P5: 1->3->4->5->4->6->8->9->11->12->16->17->20 (prazna lista kategorija)
    // White-box: Branch coverage – odluka 6 (Kategorije) = nije null, odluka 9 (Any) = false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PraznaListaKategorija_NeTraziProsjekCijene(int verzija)
    {
        // Arrange
        var oglas = OglasUsluge(1);
        oglas.Ponude = new List<PonudaUsluge> { Ponuda(5, "m1", cijena: null) };
        oglas.Kategorije = Array.Empty<OglasKategorija>();
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsNull(vm.ProsjecnaCijenaPonude);
        _ponude.Verify(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>()), Times.Never);
    }

    // White-box: Path coverage – P6: 1->3->4->5->4->6->8->9->10->12->16->17->20 (kategorija postoji, ponuda bez cijene)
    // White-box: Branch coverage – odluka 9 (Any) = true
    // White-box: Data flow – DU par prosjecnaCijenaKategorije (def u čvoru 10 -> c-use u viewmodelu)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_OglasSaKategorijomIPonudomBezCijene_TraziProsjekCijene(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", cijena: null)));
        _ponude.Setup(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>())).ReturnsAsync(100m);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(100m, vm.ProsjecnaCijenaPonude);
        Assert.IsNull(vm.Ponude.Single().RazlikaOdProsjeka);
    }

    // White-box: Path coverage – P7: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->20 (prosjek nepoznat)
    // White-box: Branch coverage – odluka 12 = ulazi u petlju, odluka 13 (HasValue) = false
    // White-box: Data flow – DU par prosjecnaCijenaKategorije (def u čvoru 10 = null -> p-use 13->15)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_NemaProsjekaKategorije_RazlikaJeNull(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", cijena: 130)));

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsNull(vm.Ponude.Single().RazlikaOdProsjeka);
    }

    // White-box: Path coverage – P8: 1->3->4->5->4->6->8->9->10->12->13->14->12->16->17->20 (prosjek poznat)
    // White-box: Branch coverage – odluka 13 (HasValue) = true
    // White-box: Loop coverage – 1 prolaz kroz obje petlje
    // White-box: Data flow – DU par prosjecnaCijenaKategorije (def u čvoru 10 -> p-use 13->14)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PoznatProsjekKategorije_RacunaRazlikuCijeneOdProsjeka(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", cijena: 130)));
        _ponude.Setup(p => p.DajProsjekCijenePoKategorijama(It.Is<IEnumerable<int>>(k => k.Single() == 1)))
            .ReturnsAsync(100m);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(100m, vm.ProsjecnaCijenaPonude);
        Assert.AreEqual(30m, vm.Ponude.Single().RazlikaOdProsjeka);
    }

    // White-box: Path coverage – P9: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->18->20 (nema prihvaćene ponude)
    // White-box: Branch coverage – odluka 17 = true, odluka 18 (izvrsenaPonuda != null) = false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_ZavrsenOglasBezPrihvacenePonude_NeProvjeravaRecenziju(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom(Ponuda(5, "m1", status: Status.Odbijeno));
        oglas.StatusOglasa = Status.Isporuceno;
        _fasada.PostojiOglas(oglas);

        // Act
        await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        _recenzije.Verify(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // White-box: Path coverage – P10: 1->3->4->5->4->6->8->9->10->12->13->15->12->16->17->18->19->20 (vlasnik, završen posao)
    // White-box: Branch coverage – odluka 18 (izvrsenaPonuda != null) = true
    // White-box: MC/DC – čvor 17, T1: A (JeVlasnik) = T, B (Isporuceno) = T, C (id != null) = T -> true
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1, true, false)] [DataRow(2, true, false)] [DataRow(3, true, false)] [DataRow(4, true, false)]
    [DataRow(1, false, true)] [DataRow(2, false, true)] [DataRow(3, false, true)] [DataRow(4, false, true)]
    public async Task Detalji_ZavrsenPosaoVlasnika_OdredjujeDaLiJeIzvrsilacVecOcijenjen(int verzija, bool mozeOstaviti, bool vecOcijenjen)
    {
        // Arrange
        var oglas = OglasSaKategorijom(Ponuda(5, "m1", status: Status.Isporuceno));
        oglas.StatusOglasa = Status.Isporuceno;
        _fasada.PostojiOglas(oglas);
        _recenzije.Setup(r => r.MozeOstavitiRecenziju(VlasnikId, "m1")).ReturnsAsync(mozeOstaviti);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(vecOcijenjen, vm.VecOcijenjen);
    }

    // White-box: MC/DC – čvor 17, T2: A (JeVlasnik) = F, B = T, C = T -> false (par sa T1: utiče A)
    // White-box: Condition coverage – uslov A = false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_DrugiKorisnikIsporucenOglas_NeProvjeravaRecenziju(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom(Ponuda(5, "m1", status: Status.Isporuceno));
        oglas.StatusOglasa = Status.Isporuceno;
        _fasada.PostojiOglas(oglas);
        TestHelpers.PrijaviKorisnika(_kontroler, DrugiKorisnikId, "Klijent");

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsFalse(vm.VecOcijenjen);
        _recenzije.Verify(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // White-box: MC/DC – čvor 17, T3: A = T, B (Isporuceno) = F, C = T -> false (par sa T1: utiče B)
    // White-box: Condition coverage – uslov B = false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_AktivanOglas_NeProvjeravaRecenziju(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", status: Status.Prihvaceno)));

        // Act
        await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        _recenzije.Verify(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // White-box: MC/DC – čvor 17, T4: A = T (administrator), B = T, C (id != null) = F -> false (par sa T1: utiče C)
    // White-box: Condition coverage – uslov C = false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_AdministratorBezIdKorisnika_NeProvjeravaRecenziju(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom(Ponuda(5, "m1", status: Status.Isporuceno));
        oglas.StatusOglasa = Status.Isporuceno;
        _fasada.PostojiOglas(oglas);
        var admin = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, "Administrator") }, "Test"));
        _kontroler.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = admin } };

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsTrue(vm.JeVlasnik);
        Assert.IsFalse(vm.VecOcijenjen);
        _recenzije.Verify(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // White-box: MC/DC – MozeApplicirati = (A: Majstor || B: Firma) && !C (vlasnik)
    //   (m1, Majstor):  A=T, B=F, C=F -> true
    //   (f1, Firma):    A=F, B=T, C=F -> true  (par sa v2: utiče B)
    //   (v2, Klijent):  A=F, B=F, C=F -> false (par sa m1: utiče A)
    //   (v1, Majstor):  A=T, B=F, C=T -> false (par sa m1: utiče C)
    // White-box: Condition coverage – svaki uslov je bio i true i false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1, "m1", "Majstor", true)] [DataRow(2, "m1", "Majstor", true)] [DataRow(3, "m1", "Majstor", true)] [DataRow(4, "m1", "Majstor", true)]
    [DataRow(1, "f1", "Firma", true)] [DataRow(2, "f1", "Firma", true)] [DataRow(3, "f1", "Firma", true)] [DataRow(4, "f1", "Firma", true)]
    [DataRow(1, DrugiKorisnikId, "Klijent", false)] [DataRow(2, DrugiKorisnikId, "Klijent", false)] [DataRow(3, DrugiKorisnikId, "Klijent", false)] [DataRow(4, DrugiKorisnikId, "Klijent", false)]
    [DataRow(1, VlasnikId, "Majstor", false)] [DataRow(2, VlasnikId, "Majstor", false)] [DataRow(3, VlasnikId, "Majstor", false)] [DataRow(4, VlasnikId, "Majstor", false)]
    public async Task Detalji_UlogaKorisnika_OdredjujeMozeLiPoslatiPonudu(int verzija, string korisnikId, string uloga, bool moze)
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        TestHelpers.PrijaviKorisnika(_kontroler, korisnikId, uloga);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(moze, vm.MozeApplicirati);
    }

    // White-box: MC/DC – JeVlasnik = A (id == vlasnik) || B (Administrator)
    //   (v1, Klijent):       A=T, B=F -> true
    //   (v2, Administrator): A=F, B=T -> true  (par sa v2/Klijent: utiče B)
    //   (v2, Klijent):       A=F, B=F -> false (par sa v1/Klijent: utiče A)
    // White-box: Condition coverage – svaki uslov je bio i true i false
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1, VlasnikId, "Klijent", true)] [DataRow(2, VlasnikId, "Klijent", true)] [DataRow(3, VlasnikId, "Klijent", true)] [DataRow(4, VlasnikId, "Klijent", true)]
    [DataRow(1, DrugiKorisnikId, "Administrator", true)] [DataRow(2, DrugiKorisnikId, "Administrator", true)] [DataRow(3, DrugiKorisnikId, "Administrator", true)] [DataRow(4, DrugiKorisnikId, "Administrator", true)]
    [DataRow(1, DrugiKorisnikId, "Klijent", false)] [DataRow(2, DrugiKorisnikId, "Klijent", false)] [DataRow(3, DrugiKorisnikId, "Klijent", false)] [DataRow(4, DrugiKorisnikId, "Klijent", false)]
    public async Task Detalji_VlasnistvoIliUlogaAdministratora_OdredjujeJeVlasnik(int verzija, string korisnikId, string uloga, bool jeVlasnik)
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        TestHelpers.PrijaviKorisnika(_kontroler, korisnikId, uloga);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(jeVlasnik, vm.JeVlasnik);
    }

    // White-box: Loop coverage – 2 prolaza kroz prvu petlju (mapiranje ponuda) i 2 kroz drugu (razlika od prosjeka)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_DvijePonudeSaCijenom_RacunaRazlikuZaSvaku(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", cijena: 130), Ponuda(6, "m2", cijena: 80)));
        _ponude.Setup(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>())).ReturnsAsync(100m);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        CollectionAssert.AreEqual(new decimal?[] { 30m, -20m }, vm.Ponude.Select(p => p.RazlikaOdProsjeka).ToList());
    }

    // White-box: Loop coverage – m prolaza: 5 kroz prvu petlju, 3 kroz drugu (filtrira ponude bez cijene)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_VisePonudaDijelomBezCijene_RacunaRazlikuSamoZaPonudeSaCijenom(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(
            Ponuda(1, "m1", cijena: 130),
            Ponuda(2, "m2", cijena: null),
            Ponuda(3, "m3", cijena: 90),
            Ponuda(4, "m4", cijena: null),
            Ponuda(5, "m5", cijena: 100)));
        _ponude.Setup(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>())).ReturnsAsync(100m);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        CollectionAssert.AreEqual(new decimal?[] { 30m, null, -10m, null, 0m },
            vm.Ponude.Select(p => p.RazlikaOdProsjeka).ToList());
    }

    // White-box: Data flow – DU par prosjecnaCijenaKategorije (def u čvoru 11 = null, bez kategorija -> p-use 13->15)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_OglasBezKategorijaSaPonudomSaCijenom_RazlikaJeNull(int verzija)
    {
        // Arrange
        var oglas = OglasUsluge(1);
        oglas.Ponude = new List<PonudaUsluge> { Ponuda(5, "m1", cijena: 130) };
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsNull(vm.ProsjecnaCijenaPonude);
        Assert.IsNull(vm.Ponude.Single().RazlikaOdProsjeka);
        _ponude.Verify(p => p.DajProsjekCijenePoKategorijama(It.IsAny<IEnumerable<int>>()), Times.Never);
    }

    // White-box: Statement coverage – mapiranje osnovnih podataka oglasa u ViewModel (čvor 16)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PostojeciOglas_MapiraPodatkeOglasa(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom();
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(oglas.Naslov, vm.Naslov);
        Assert.AreEqual(oglas.MinBudzet, vm.MinBudzet);
        Assert.AreEqual(oglas.MaxBudzet, vm.MaxBudzet);
        CollectionAssert.AreEqual(new[] { "Soboslikarstvo" }, vm.Kategorije);
    }

    // White-box: Statement coverage – mapiranje ponude sa izvršiocem u DTO (čvor 5)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_OglasSaPonudom_MapiraPodatkeIzvrsioca(int verzija)
    {
        // Arrange
        var izvrsilac = new Majstor { Id = "m1", Ime = "Mujo", Prezime = "Mujić", ProsjecnaOcjena = 4.2m, BrojRecenzija = 6 };
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", izvrsilac: izvrsilac)));
        _userManager.Setup(m => m.FindByIdAsync("m1")).ReturnsAsync(new Majstor { UserName = "mujo" });

        // Act
        var ponuda = (await _kontroler.ModelDetalja(verzija, 1)).Ponude.Single();

        // Assert
        Assert.AreEqual(5, ponuda.PonudaId);
        Assert.AreEqual("mujo", ponuda.IzvrsilacUsername);
        Assert.AreEqual("Mujo Mujić", ponuda.IzvrsilacIme);
        Assert.AreEqual(4.2m, ponuda.ProsjecnaOcjena);
        Assert.AreEqual("Mogu sutra", ponuda.Poruka);
    }

    // White-box: Statement coverage – zamjenske vrijednosti (??) pri mapiranju ponude bez izvršioca (čvor 5)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_PonudaBezIzvrsioca_KoristiZamjenskeVrijednosti(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1")));

        // Act
        var ponuda = (await _kontroler.ModelDetalja(verzija, 1)).Ponude.Single();

        // Assert
        Assert.AreEqual("m1", ponuda.IzvrsilacUsername);
        Assert.AreEqual("—", ponuda.IzvrsilacIme);
    }

    // White-box: Statement coverage – VecApplicirao = true kad je prijavljeni korisnik poslao ponudu (čvor 16)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_IzvrsilacPoslaoPonudu_OznacavaDaJeVecPoslao(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1")));
        TestHelpers.PrijaviKorisnika(_kontroler, "m1", "Majstor");

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsTrue(vm.VecApplicirao);
    }

    // White-box: Branch coverage (IL) – lanac ?. za kategoriju izvršioca (čvor 5): prazna lista, stavka bez kategorije, kategorija sa nazivom
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1, false, false, null)] [DataRow(2, false, false, null)] [DataRow(3, false, false, null)] [DataRow(4, false, false, null)]
    [DataRow(1, true, false, null)] [DataRow(2, true, false, null)] [DataRow(3, true, false, null)] [DataRow(4, true, false, null)]
    [DataRow(1, true, true, "Vodoinstalacije")] [DataRow(2, true, true, "Vodoinstalacije")] [DataRow(3, true, true, "Vodoinstalacije")] [DataRow(4, true, true, "Vodoinstalacije")]
    public async Task Detalji_KategorijeIzvrsioca_OdredjujuKategorijuUPonudi(int verzija, bool imaStavku, bool imaKategoriju, string? ocekivanaKategorija)
    {
        // Arrange
        var kategorije = new List<IzvrsilacKategorija>();
        if (imaStavku)
            kategorije.Add(new IzvrsilacKategorija { Kategorija = imaKategoriju ? new Kategorija { Naziv = "Vodoinstalacije" } : null! });
        var izvrsilac = new Majstor { Id = "m1", Kategorije = kategorije };
        _fasada.PostojiOglas(OglasSaKategorijom(Ponuda(5, "m1", izvrsilac: izvrsilac)));

        // Act
        var ponuda = (await _kontroler.ModelDetalja(verzija, 1)).Ponude.Single();

        // Assert
        Assert.AreEqual(ocekivanaKategorija, ponuda.IzvrsilacKategorija);
    }

    // White-box: Branch coverage (IL) – ?. grane za mjesto i vlasnika oglasa kad nisu null (čvor 16)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_OglasSaMjestomIVlasnikom_MapiraPodatkeVlasnika(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom();
        oglas.Mjesto = new Mjesto { Naziv = "Sarajevo" };
        oglas.VlasnikOglasa = new ApplicationUser { Id = VlasnikId, Ime = "Vedad", Prezime = "Vlasnić", Slika = "vlasnik.png" };
        _fasada.PostojiOglas(oglas);
        _userManager.Setup(m => m.FindByIdAsync(VlasnikId)).ReturnsAsync(new ApplicationUser { UserName = "vedad" });

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual("Sarajevo", vm.Lokacija);
        Assert.AreEqual("vedad", vm.VlasnikUsername);
        Assert.AreEqual("Vedad Vlasnić", vm.VlasnikDisplayName);
        Assert.AreEqual("vlasnik.png", vm.VlasnikSlika);
    }

    // White-box: Branch coverage (IL) – lambda k.Kategorija?.Naziv ?? "" za kategoriju bez objekta i kategoriju bez naziva (čvor 16)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_KategorijeOglasaBezNaziva_NePrikazujuSe(int verzija)
    {
        // Arrange
        var oglas = OglasSaKategorijom();
        oglas.Kategorije = new[]
        {
            new OglasKategorija { KategorijaID = 1, Kategorija = null! },
            new OglasKategorija { KategorijaID = 2, Kategorija = new Kategorija { Naziv = null! } }
        };
        _fasada.PostojiOglas(oglas);

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.AreEqual(0, vm.Kategorije.Count);
    }

    // White-box: Branch coverage (IL) – oglas.Ponude?. u čvoru 18 kad je Ponude = null (vlasnik, isporučen oglas)
    [TestMethod]
    [Owner("Aid Mustafić")]
    [DataRow(1)] [DataRow(2)] [DataRow(3)] [DataRow(4)]
    public async Task Detalji_IsporucenOglasBezPonuda_NeProvjeravaRecenziju(int verzija)
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1, status: Status.Isporuceno));

        // Act
        var vm = await _kontroler.ModelDetalja(verzija, 1);

        // Assert
        Assert.IsFalse(vm.VecOcijenjen);
        _recenzije.Verify(r => r.MozeOstavitiRecenziju(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    // ---------- ObjaviOglas ----------

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObjaviOglas_Get_PrikazujeFormuSaKategorijama()
    {
        // Act
        await _kontroler.ObjaviOglas();

        // Assert
        Assert.AreSame(_kategorije, _kontroler.ViewData["Kategorije"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObjaviOglas_Post_NevalidanModel_VracaFormuBezObjave()
    {
        // Arrange
        var dto = ObjaviUslugeDto();
        _kontroler.ModelState.AddModelError("Naslov", "Naslov je obavezan.");

        // Act
        var rezultat = await _kontroler.ObjaviOglas(dto);

        // Assert
        ProvjeriPogledSaModelom(rezultat, dto);
        _fasada.Verify(f => f.ObjaviOglas(It.IsAny<ObjaviOglasUslugeDto>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObjaviOglas_Post_IspravanModel_ObjavljujeIPreusmjeravaNaListu()
    {
        // Arrange
        var dto = ObjaviUslugeDto();

        // Act
        var rezultat = await _kontroler.ObjaviOglas(dto);

        // Assert
        _fasada.Verify(f => f.ObjaviOglas(dto, VlasnikId), Times.Once);
        ProvjeriPreusmjerenjeNaIndex(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObjaviOglas_Post_ServisBaciIzuzetak_VracaFormuSaGreskom()
    {
        // Arrange
        var dto = ObjaviUslugeDto();
        _fasada.Setup(f => f.ObjaviOglas(dto, VlasnikId)).ThrowsAsync(new Exception("Baza nije dostupna."));

        // Act
        var rezultat = await _kontroler.ObjaviOglas(dto);

        // Assert
        ProvjeriPogledSaModelom(rezultat, dto);
        Assert.IsFalse(_kontroler.ModelState.IsValid);
    }

    // ---------- UrediOglas ----------

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Get_NepostojeciOglas_VracaNotFound()
    {
        // Act
        var rezultat = await _kontroler.UrediOglas(99);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Get_TudjiOglas_VracaNaDetaljeSaGreskom()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1, vlasnikId: DrugiKorisnikId));

        // Act
        var rezultat = await _kontroler.UrediOglas(1);

        // Assert
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
        Assert.AreEqual("Nemate dozvolu za uređivanje ovog oglasa.", _kontroler.TempData["Error"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Get_NeaktivanOglas_VracaNaDetaljeSaGreskom()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1, status: Status.Neaktivan));

        // Act
        var rezultat = await _kontroler.UrediOglas(1);

        // Assert
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
        Assert.AreEqual("Samo aktivni oglasi se mogu uređivati.", _kontroler.TempData["Error"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Get_VlastitiOglas_PopunjavaFormuPodacimaOglasa()
    {
        // Arrange
        var oglas = OglasSaKategorijom();
        _fasada.PostojiOglas(oglas);

        // Act
        var dto = (UrediOglasUslugeDto)((ViewResult)await _kontroler.UrediOglas(1)).Model!;

        // Assert
        Assert.AreEqual(oglas.Naslov, dto.Naslov);
        Assert.AreEqual(oglas.MaxBudzet, dto.MaxBudzet);
        CollectionAssert.AreEqual(new[] { 1 }, dto.KategorijeID);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_IdSeNePoklapa_VracaBadRequest()
    {
        // Act
        var rezultat = await _kontroler.UrediOglas(2, UrediUslugeDto(1), null);

        // Assert
        Assert.IsInstanceOfType<BadRequestResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_NepostojeciOglas_VracaNotFound()
    {
        // Act
        var rezultat = await _kontroler.UrediOglas(99, UrediUslugeDto(99), null);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_TudjiOglas_NeUredjujeOglas()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1, vlasnikId: DrugiKorisnikId));

        // Act
        var rezultat = await _kontroler.UrediOglas(1, UrediUslugeDto(1), null);

        // Assert
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
        _fasada.Verify(f => f.UrediOglas(It.IsAny<UrediOglasUslugeDto>()), Times.Never);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_NovaSlika_SpremaSlikuIPostavljaUrl()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);
        _storage.Setup(s => s.SpremiPublic(It.IsAny<Stream>(), "image/png", It.IsAny<CancellationToken>()))
            .ReturnsAsync(NovaSlikaUrl);

        // Act
        await _kontroler.UrediOglas(1, dto, Fajl());

        // Assert
        Assert.AreEqual(NovaSlikaUrl, dto.Slika);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_SpremanjeSlikeVratiNull_ZadrzavaStaruSliku()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);

        // Act
        await _kontroler.UrediOglas(1, dto, Fajl());

        // Assert
        Assert.AreEqual("stara.png", dto.Slika);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_BezSlike_ZadrzavaStaruSliku()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);

        // Act
        await _kontroler.UrediOglas(1, dto, null);

        // Assert
        Assert.AreEqual("stara.png", dto.Slika);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_NevalidanModel_VracaFormuBezUredjivanja()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);
        _kontroler.ModelState.AddModelError("Naslov", "Naslov je obavezan.");

        // Act
        var rezultat = await _kontroler.UrediOglas(1, dto, null);

        // Assert
        ProvjeriPogledSaModelom(rezultat, dto);
        _fasada.Verify(f => f.UrediOglas(It.IsAny<UrediOglasUslugeDto>()), Times.Never);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_IspravanModel_UredjujeIPreusmjeravaNaDetalje()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);

        // Act
        var rezultat = await _kontroler.UrediOglas(1, dto, null);

        // Assert
        _fasada.Verify(f => f.UrediOglas(dto), Times.Once);
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task UrediOglas_Post_ServisBaciIzuzetak_VracaFormuSaGreskom()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        var dto = UrediUslugeDto(1);
        _fasada.Setup(f => f.UrediOglas(dto)).ThrowsAsync(new Exception("Baza nije dostupna."));

        // Act
        var rezultat = await _kontroler.UrediOglas(1, dto, null);

        // Assert
        ProvjeriPogledSaModelom(rezultat, dto);
        Assert.IsFalse(_kontroler.ModelState.IsValid);
    }

    // ---------- ObrisiOglas ----------

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObrisiOglas_Get_NepostojeciOglas_VracaNotFound()
    {
        // Act
        var rezultat = await _kontroler.ObrisiOglas(99);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ObrisiOglas_Get_PostojeciOglas_PrikazujePotvrdu()
    {
        // Arrange
        var oglas = OglasUsluge(1);
        _fasada.PostojiOglas(oglas);

        // Act
        var rezultat = await _kontroler.ObrisiOglas(1);

        // Assert
        ProvjeriPogledSaModelom(rezultat, oglas);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task PotvrdaBrisanjaOglasa_NepostojeciOglas_VracaNotFound()
    {
        // Act
        var rezultat = await _kontroler.PotvrdaBrisanjaOglasa(99);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task PotvrdaBrisanjaOglasa_TudjiOglas_NeBriseOglas()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1, vlasnikId: DrugiKorisnikId));

        // Act
        await _kontroler.PotvrdaBrisanjaOglasa(1);

        // Assert
        _fasada.Verify(f => f.ObrisiOglas(It.IsAny<int>()), Times.Never);
        Assert.AreEqual("Nemate dozvolu za brisanje ovog oglasa.", _kontroler.TempData["Error"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task PotvrdaBrisanjaOglasa_VlastitiOglas_DeaktiviraOglas()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));

        // Act
        var rezultat = await _kontroler.PotvrdaBrisanjaOglasa(1);

        // Assert
        _fasada.Verify(f => f.ObrisiOglas(1), Times.Once);
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task PotvrdaBrisanjaOglasa_OglasNestaoPriBrisanju_VracaNotFound()
    {
        // Arrange
        _fasada.PostojiOglas(OglasUsluge(1));
        _fasada.Setup(f => f.ObrisiOglas(1)).ThrowsAsync(new KeyNotFoundException());

        // Act
        var rezultat = await _kontroler.PotvrdaBrisanjaOglasa(1);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    // ---------- ZavrsiOglas ----------

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ZavrsiOglas_UspjesnoZavrsen_OznacavaPosaoZavrsenimZaKlijenta()
    {
        // Act
        var rezultat = await _kontroler.ZavrsiOglas(1);

        // Assert
        _ponude.Verify(p => p.ZavrsiPosao(1, VlasnikId), Times.Once);
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
        Assert.IsNotNull(_kontroler.TempData["Success"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ZavrsiOglas_OglasNePostoji_VracaNotFound()
    {
        // Arrange
        _ponude.Setup(p => p.ZavrsiPosao(1, VlasnikId)).ThrowsAsync(new KeyNotFoundException());

        // Act
        var rezultat = await _kontroler.ZavrsiOglas(1);

        // Assert
        Assert.IsInstanceOfType<NotFoundResult>(rezultat);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ZavrsiOglas_KlijentNijeVlasnik_PostavljaGreskuVlasnistva()
    {
        // Arrange
        _ponude.Setup(p => p.ZavrsiPosao(1, VlasnikId)).ThrowsAsync(new UnauthorizedAccessException());

        // Act
        await _kontroler.ZavrsiOglas(1);

        // Assert
        Assert.AreEqual("Samo vlasnik oglasa može označiti posao završenim.", _kontroler.TempData["Error"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ZavrsiOglas_NemaPrihvacenePonude_PrikazujePorukuServisa()
    {
        // Arrange
        _ponude.Setup(p => p.ZavrsiPosao(1, VlasnikId)).ThrowsAsync(new InvalidOperationException("Oglas nema prihvaćenu ponudu."));

        // Act
        await _kontroler.ZavrsiOglas(1);

        // Assert
        Assert.AreEqual("Oglas nema prihvaćenu ponudu.", _kontroler.TempData["Error"]);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task ZavrsiOglas_NeocekivanaGreska_PrikazujeOpcuPorukuINaDetalje()
    {
        // Arrange
        _ponude.Setup(p => p.ZavrsiPosao(1, VlasnikId)).ThrowsAsync(new Exception("Baza nije dostupna."));

        // Act
        var rezultat = await _kontroler.ZavrsiOglas(1);

        // Assert
        ProvjeriPreusmjerenjeNaDetalje(rezultat, 1);
        Assert.AreEqual("Došlo je do greške pri označavanju posla završenim.", _kontroler.TempData["Error"]);
    }
}

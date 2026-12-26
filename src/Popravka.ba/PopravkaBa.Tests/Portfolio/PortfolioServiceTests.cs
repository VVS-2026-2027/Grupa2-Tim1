


using Amazon.S3.Model;
using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using static PopravkaBa.Tests.Portfolio.PortfolioServiceTestHelper;

namespace PopravkaBa.Tests.Portfolio;

[TestClass]
[TestCategory("Service")]
[TestCategory("TDD")]
public class PortfolioServiceTests
{
    private Mock<IIzvrsilacUslugeRepository> _izvrsilacRepository = null!;
    private PortfolioService _portfolioService = null!;

    [TestInitialize]
    public void Postavi()
    {
        _izvrsilacRepository = new Mock<IIzvrsilacUslugeRepository>();
        _portfolioService = new PortfolioService(_izvrsilacRepository.Object);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_SrednjaSlika_VracaSlikuIPokazujeNaOstale()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(0, 1, 2);
        // Act
        var dto = await _portfolioService.DajPrikazSlike("m1", 1);
        // Assert
        Assert.AreEqual(1, dto.SlikaID);
        Assert.AreEqual(0, dto.PrethodnaSlikaID);
        Assert.AreEqual(2, dto.NarednaSlikaID);
        Assert.AreEqual(2, dto.TrenutnaPozicija);
        Assert.AreEqual(3, dto.UkupanPortfolio);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_PosljednjaSlika_SljedecuPrikazePrvu()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10, 20, 30);
        // Act
        var dto = await _portfolioService.DajPrikazSlike("m1", 30);
        // Assert
        Assert.AreEqual(10, dto.NarednaSlikaID);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_PrvaSlika_PrethodnaPokazujeZadnju()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10, 20, 30);
        // Act
        var dto = await _portfolioService.DajPrikazSlike("m1", 10);
        // Assert
        Assert.AreEqual(30, dto.PrethodnaSlikaID);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_SlikeNisuPoRedu_RedoslijedJePoId()
    {
        // Arrange: repozitorij vraća slike izmiješane
        _izvrsilacRepository.StubMajstorSaSlikama(40, 10, 30, 20);

        // Act
        var dto = await _portfolioService.DajPrikazSlike("m1", 20);

        // Assert
        Assert.AreEqual(10, dto.PrethodnaSlikaID);
        Assert.AreEqual(30, dto.NarednaSlikaID);
        Assert.AreEqual(2, dto.TrenutnaPozicija);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_JednaSlika_SusjediSuNull()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10);

        // Act
        var dto = await _portfolioService.DajPrikazSlike("m1", 10);

        // Assert
        Assert.IsNull(dto.NarednaSlikaID);
        Assert.IsNull(dto.PrethodnaSlikaID);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_DvijeSlike_ObjeStrelicePokazujuNaDrugu()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10,20);

        // Act
        var prikaz = await _portfolioService.DajPrikazSlike("m1", 10);

        // Assert
        Assert.AreEqual(20, prikaz.PrethodnaSlikaID);
        Assert.AreEqual(20, prikaz.NarednaSlikaID);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_NepostojecaSlika_BacaKeyNotFoundException()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10, 20);

        // Act and Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _portfolioService.DajPrikazSlike("m1", 99));
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_SlikaDrugogMajstora_BacaKeyNotFoundException()
    {
        // Arrange: m1 ima slike 10 i 20, a slika 50 stvarno postoji, ali pripada majstoru m2
        _izvrsilacRepository.StubMajstorSaSlikama("m1", 10, 20);
        _izvrsilacRepository.StubMajstorSaSlikama("m2", 50);

        // Act + Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _portfolioService.DajPrikazSlike("m1", 50));
        _izvrsilacRepository.Verify(r => r.DajProfilPoIdAsync("m2"), Times.Never);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_NepostojeciMajstor_BacaKeyNotFoundException()
    {
        // Arrange: za m99 nema Setup-a, pa mock vraća null

        // Act + Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _portfolioService.DajPrikazSlike("m99", 10));
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_PortfolioJeNull_BacaKeyNotFoundException()
    {
        // Arrange: majstor postoji, ali nema listu slika
        _izvrsilacRepository.Setup(r => r.DajProfilPoIdAsync("m1"))
            .ReturnsAsync(new Majstor { Id = "m1", SlikePortfolija = null });

        // Act + Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _portfolioService.DajPrikazSlike("m1", 10));
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_PraznaListaSlika_BacaKeyNotFoundException()
    {
        // Arrange: majstor postoji, ali nije dodao nijednu sliku
        _izvrsilacRepository.StubMajstorSaSlikama();

        // Act + Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => _portfolioService.DajPrikazSlike("m1", 10));
    }

    // ThrowsAsync, a ne ThrowsExactlyAsync: za null stiže ArgumentNullException, podtip ArgumentException
    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_PrazanIdMajstora_BacaArgumentExceptionBezPozivaRepozitorija()
    {
        // Arrange: ništa, id majstora je prazan

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _portfolioService.DajPrikazSlike("", 10));
        _izvrsilacRepository.Verify(r => r.DajProfilPoIdAsync(It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public async Task DajPrikazSlike_IspravanZahtjev_RepozitorijSePozivaJednom()
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(10, 20, 30);

        // Act
        await _portfolioService.DajPrikazSlike("m1", 20);

        // Assert
        _izvrsilacRepository.Verify(r => r.DajProfilPoIdAsync("m1"), Times.Once);
    }

    // Data-driven: slučajevi navigacije iz CSV-a. Id-evi slika su odvojeni sa ";", jer "," odvaja kolone.
    public static IEnumerable<object[]> SlucajeviNavigacije =>
        DataDrivenInputParser.CitajCsv<string, int, int, int, int>("TestData/csv/PortfolioService.csv");

    [TestMethod]
    [TestCategory("DataDriven")]
    [Owner("Aid Mustafić")]
    [DynamicData(nameof(SlucajeviNavigacije))]
    public async Task DajPrikazSlike_PodaciIzCsv_VracaOcekivaneSusjede(
        string slike, int trazena, int prethodna, int naredna, int pozicija)
    {
        // Arrange
        _izvrsilacRepository.StubMajstorSaSlikama(slike.Split(';').Select(int.Parse).ToArray());

        // Act
        var prikaz = await _portfolioService.DajPrikazSlike("m1", trazena);

        // Assert
        Assert.AreEqual(prethodna, prikaz.PrethodnaSlikaID);
        Assert.AreEqual(naredna, prikaz.NarednaSlikaID);
        Assert.AreEqual(pozicija, prikaz.TrenutnaPozicija);
    }

    // ---------- DajPrikazSlike (white-box, projektni zadatak 2) ----------
    // Čvorovi i putanje odnose se na kontrolni graf iz izvještaja SajraMalkić.md (sekcija 1).
    // Svaki test se izvršava nad svim verzijama metode (1 = original, 2-4 = code tuning, 5 = refaktoring).

    // White-box: Path P2, Branch "slikaID <= 0" = true
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T01_SlikaIdNula_Baca(int v)
    {
        var s = Servis(new());
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Pozovi(s, v, Id, 0));
    }

    // White-box: Path P3, Branch "?? throw"
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T02_NepostojeciMajstor_Baca(int v)
    {
        var s = Servis(null, false);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 1));
    }

    // White-box: Path P4, Branch "Count == 0" = true
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T03_PortfolioNull_Baca(int v)
    {
        var s = Servis(null);
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 1));
    }

    // White-box: Path P6, P7; Loop – 2 prolaza; Data flow – i ostaje -1
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T04_SlikaNijeUPortfoliju_Baca(int v)
    {
        var s = Servis(new() { Slika(1), Slika(2) });
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 99));
    }

    // White-box: Path P8; Data flow – i
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T05_TrazenaSlikaBezUrl_Baca(int v)
    {
        var s = Servis(new() { Slika(1), Slika(2, false) });
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 2));
    }

    // White-box: Path P13, P15; Loop – 0 prolaza (prethodna/naredna); Data flow – brojači, prethodna/naredna ostaju null
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T06_JednaSlika_NemaSusjednih(int v)
    {
        var s = Servis(new() { Slika(1, opis: "a") });
        var r = await Pozovi(s, v, Id, 1);
        Assert.AreEqual((int?)null, r.PrethodnaSlikaID);
        Assert.AreEqual((int?)null, r.NarednaSlikaID);
        Assert.AreEqual(1, r.TrenutnaPozicija);
        Assert.AreEqual(1, r.UkupanPortfolio);
        Assert.AreEqual(1, r.BrojSlikaSaOpisom);
    }

    // White-box: Path P1, P11, P12; Data flow – i, brojači, prethodna, naredna; Loop – 3 prolaza
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T07_TriSlike_Sredina(int v)
    {
        var s = Servis(new() { Slika(1, opis: "a"), Slika(2), Slika(3, opis: "c") });
        var r = await Pozovi(s, v, Id, 2);
        Assert.AreEqual((int?)1, r.PrethodnaSlikaID);
        Assert.AreEqual((int?)3, r.NarednaSlikaID);
        Assert.AreEqual(2, r.TrenutnaPozicija);
        Assert.AreEqual(3, r.UkupanPortfolio);
        Assert.AreEqual(2, r.BrojSlikaSaOpisom);
    }

    // White-box: Path P10, P14; bez URL-a se ne broji ni opis; Data flow – brojSaOpisom ostaje 0
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T08_PrethodnaPreskaceBezUrl(int v)
    {
        var s = Servis(new() { Slika(1), Slika(2, false, "x"), Slika(3) });
        var r = await Pozovi(s, v, Id, 3);
        Assert.AreEqual((int?)1, r.PrethodnaSlikaID);
        Assert.AreEqual((int?)1, r.NarednaSlikaID);
        Assert.AreEqual(2, r.TrenutnaPozicija);
        Assert.AreEqual(2, r.UkupanPortfolio);
        Assert.AreEqual(0, r.BrojSlikaSaOpisom);
    }

    // White-box: Path P16
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T09_NarednaPreskaceBezUrl(int v)
    {
        var s = Servis(new() { Slika(1), Slika(2, false), Slika(3) });
        var r = await Pozovi(s, v, Id, 1);
        Assert.AreEqual((int?)3, r.PrethodnaSlikaID);
        Assert.AreEqual((int?)3, r.NarednaSlikaID);
        Assert.AreEqual(1, r.TrenutnaPozicija);
        Assert.AreEqual(2, r.UkupanPortfolio);
        Assert.AreEqual(0, r.BrojSlikaSaOpisom);
    }

    // White-box: Data flow – prethodna/naredna ostaju null
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T10_OstaleBezUrl_SusjedneNull(int v)
    {
        var s = Servis(new() { Slika(1), Slika(2, false) });
        var r = await Pozovi(s, v, Id, 1);
        Assert.AreEqual((int?)null, r.PrethodnaSlikaID);
        Assert.AreEqual((int?)null, r.NarednaSlikaID);
        Assert.AreEqual(1, r.TrenutnaPozicija);
        Assert.AreEqual(1, r.UkupanPortfolio);
        Assert.AreEqual(0, r.BrojSlikaSaOpisom);
    }

    // White-box: Statement – provjera argumenta izvrsilacID
    [TestMethod]
    [TestCategory("WhiteBox")]
    [Owner("Sajra Malkić")]
    [DynamicData(nameof(PortfolioServiceTestHelper.Verzije), typeof(PortfolioServiceTestHelper))]
    public async Task T11_PrazanId_Baca(int v)
    {
        var s = Servis(new());
        await Assert.ThrowsExactlyAsync<ArgumentException>(() => Pozovi(s, v, "", 1));
    }
}

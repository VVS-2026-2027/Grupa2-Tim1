using PopravkaBa.Application.DTOs;
using PopravkaBa.Application.Services.Implementation;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Domain.Interfaces;
using PopravkaBa.Domain.Models;
using static PopravkaBa.Tests.PrijaveOglasRadnoMjesto.PrijavaOglasServiceTestHelper;

namespace PopravkaBa.Tests.PrijaveOglasRadnoMjesto;

[TestClass]
[TestCategory("Service")]
public class PrijavaOglasServiceTests
{
    private const int PrijavaId = 5;

    private Mock<IPrijavaRadnoMjestoRepository> _prijave = null!;
    private Mock<IOglasRadnoMjestoRepository> _oglasi = null!;
    private PrijavaOglasService _servis = null!;

    [TestInitialize]
    public void PripremiTest()
    {
        _prijave = new Mock<IPrijavaRadnoMjestoRepository>();
        _oglasi = new Mock<IOglasRadnoMjestoRepository>();
        _servis = new PrijavaOglasService(_prijave.Object, _oglasi.Object);
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task DajPrijavuPoId_PostojecaPrijava_VracaPrijavu()
    {
        // Arrange
        var prijava = NovaPrijava(PrijavaId);
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(prijava);

        // Act
        var rezultat = await _servis.DajPrijavuPoId(PrijavaId);

        // Assert
        Assert.AreSame(prijava, rezultat);
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task DajSvePrijave_ZadaniOglas_VracaNjegovePrijave()
    {
        // Arrange
        var prijave = new[] { NovaPrijava(PrijavaId) };
        _prijave.Setup(r => r.DajSvePrijaveOglasaAsync(OglasId))
            .ReturnsAsync(prijave);

        // Act
        var rezultat = await _servis.DajSvePrijave(OglasId);

        // Assert
        CollectionAssert.AreEqual(prijave, rezultat.ToArray());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task KreirajPrijavu_NepostojeciOglas_BacaKeyNotFoundException()
    {
        // Arrange
        var dto = NoviZahtjev();
        _oglasi.Setup(r => r.DajPoIdAsync(OglasId))
            .ReturnsAsync((OglasRadnoMjesto?)null);

        // Act
        Func<Task> kreiraj = () => _servis.KreirajPrijavu(dto);

        // Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(kreiraj);
        _prijave.Verify(r => r.DodajAsync(It.IsAny<PrijavaRadnoMjesto>()),
            Times.Never());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task KreirajPrijavu_NeaktivanOglas_OdbijaPrijavu()
    {
        // Arrange
        var dto = NoviZahtjev();
        PostaviOglas(_oglasi, 1, Status.Neaktivan);

        // Act
        Func<Task> kreiraj = () => _servis.KreirajPrijavu(dto);

        // Assert
        var greska = await Assert.ThrowsExactlyAsync<InvalidOperationException>(kreiraj);
        Assert.AreEqual("Oglas više nije aktivan.", greska.Message);
        _prijave.Verify(r => r.DodajAsync(It.IsAny<PrijavaRadnoMjesto>()),
            Times.Never());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task KreirajPrijavu_MajstorVecPrijavljen_OdbijaDuplikat()
    {
        // Arrange
        var dto = NoviZahtjev();
        var oglas = PostaviOglas(_oglasi, 1);
        oglas.Prijave = new List<PrijavaRadnoMjesto> { NovaPrijava(PrijavaId) };

        // Act
        Func<Task> kreiraj = () => _servis.KreirajPrijavu(dto);

        // Assert
        var greska = await Assert.ThrowsExactlyAsync<InvalidOperationException>(kreiraj);
        Assert.AreEqual("Već ste se prijavili na ovaj oglas.", greska.Message);
        _prijave.Verify(r => r.DodajAsync(It.IsAny<PrijavaRadnoMjesto>()),
            Times.Never());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task KreirajPrijavu_AktivanOglasBezDuplikata_SpremaPrijavuNaCekanju(
        bool imaPrijavuDrugogMajstora)
    {
        // Arrange
        var dto = NoviZahtjev();
        var oglas = PostaviOglas(_oglasi, 2);
        oglas.Prijave = imaPrijavuDrugogMajstora
            ? new List<PrijavaRadnoMjesto> { NovaPrijava(6, "m2") }
            : null;

        // Act
        await _servis.KreirajPrijavu(dto);

        // Assert
        _prijave.Verify(r => r.DodajAsync(It.Is<PrijavaRadnoMjesto>(p =>
            p.OglasID == OglasId &&
            p.MajstorID == MajstorId &&
            p.StatusPrijave == Status.NaCekanju &&
            p.VrijemePrijave.Kind == DateTimeKind.Utc)),
            Times.Once());
    }

    // ---------- PrihvatiPonudu (white-box, projektni zadatak 2) ----------
    // Čvorovi i putanje odnose se na kontrolni graf iz izvještaja AminaBukvić.md (sekcija 1).
    // "Odabrana" je prijava koja se prihvata (ID = PrijavaId).
    // Svaki test se izvršava nad svim verzijama metode (1 = original, 2-4 = code tuning).

    // White-box: Path coverage – P2: 1->2->26 (prijava ne postoji)
    // White-box: Branch coverage – odluka 1 (prijava == null) = true
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_NepostojecaPrijava_BacaKeyNotFoundException(int verzija)
    {
        // Arrange
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId))
            .ReturnsAsync((PrijavaRadnoMjesto?)null);

        // Act
        Func<Task> prihvati = () => Pozovi(_servis, verzija, PrijavaId);

        // Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(prihvati);
        _oglasi.Verify(r => r.DajPoIdAsync(It.IsAny<int>()), Times.Never());
    }

    // White-box: Path coverage – P3: 1->3->4->26 (prijava je već obrađena)
    // White-box: Branch coverage – odluka 3 (StatusPrijave != NaCekanju) = true, za oba obrađena statusa
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(Status.Prihvaceno, 1)]
    [DataRow(Status.Prihvaceno, 2)]
    [DataRow(Status.Prihvaceno, 3)]
    [DataRow(Status.Prihvaceno, 4)]
    [DataRow(Status.Odbijeno, 1)]
    [DataRow(Status.Odbijeno, 2)]
    [DataRow(Status.Odbijeno, 3)]
    [DataRow(Status.Odbijeno, 4)]
    public async Task PrihvatiPonudu_PrijavaVecObradjena_BacaInvalidOperationException(Status status, int verzija)
    {
        // Arrange
        var odabrana = PostaviOdabranu(_prijave, PrijavaId, status);

        // Act
        Func<Task> prihvati = () => Pozovi(_servis, verzija, PrijavaId);

        // Assert
        var greska = await Assert.ThrowsExactlyAsync<InvalidOperationException>(prihvati);
        Assert.AreEqual("Prijava je već obrađena.", greska.Message);
        Assert.AreEqual(status, odabrana.StatusPrijave);
        _oglasi.Verify(r => r.DajPoIdAsync(It.IsAny<int>()), Times.Never());
    }

    // White-box: Path coverage – P4: 1->3->5->6->26 (oglas ne postoji)
    // White-box: Branch coverage – odluka 3 = false, odluka 5 (oglas == null) = true
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_NepostojeciOglas_BacaKeyNotFoundException(int verzija)
    {
        // Arrange
        var prijava = NovaPrijava(PrijavaId);
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(prijava);
        _oglasi.Setup(r => r.DajPoIdAsync(OglasId))
            .ReturnsAsync((OglasRadnoMjesto?)null);

        // Act
        Func<Task> prihvati = () => Pozovi(_servis, verzija, PrijavaId);

        // Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(prihvati);
        _prijave.Verify(r => r.UrediAsync(It.IsAny<PrijavaRadnoMjesto>()),
            Times.Never());
    }

    // White-box: Path coverage – P5: 1->3->5->7->8->26 (oglas nije aktivan)
    // White-box: Branch coverage – odluka 5 = false, odluka 7 (StatusOglasa != Aktivan) = true
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_NeaktivanOglas_BacaInvalidOperationException(int verzija)
    {
        // Arrange
        PostaviOglas(_oglasi, 1, Status.Neaktivan);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);

        // Act
        Func<Task> prihvati = () => Pozovi(_servis, verzija, PrijavaId);

        // Assert
        var greska = await Assert.ThrowsExactlyAsync<InvalidOperationException>(prihvati);
        Assert.AreEqual("Oglas više nije aktivan.", greska.Message);
        Assert.AreEqual(Status.NaCekanju, odabrana.StatusPrijave);
        _prijave.Verify(r => r.UrediAsync(It.IsAny<PrijavaRadnoMjesto>()), Times.Never());
    }

    // White-box: Path coverage – P6: 1->3->5->7->9->10->26 (neispravan broj izvršilaca)
    // White-box: Branch coverage – odluka 7 = false, odluka 9 (BrojIzvrsilaca <= 0) = true, granica 0 i negativna vrijednost
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(0, 1)]
    [DataRow(0, 2)]
    [DataRow(0, 3)]
    [DataRow(0, 4)]
    [DataRow(-1, 1)]
    [DataRow(-1, 2)]
    [DataRow(-1, 3)]
    [DataRow(-1, 4)]
    public async Task PrihvatiPonudu_NeispravanBrojIzvrsilaca_BacaInvalidOperationException(int brojIzvrsilaca, int verzija)
    {
        // Arrange
        PostaviOglas(_oglasi, brojIzvrsilaca);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);

        // Act
        Func<Task> prihvati = () => Pozovi(_servis, verzija, PrijavaId);

        // Assert
        var greska = await Assert.ThrowsExactlyAsync<InvalidOperationException>(prihvati);
        Assert.AreEqual("Oglas nema ispravan broj izvršilaca.", greska.Message);
        Assert.AreEqual(Status.NaCekanju, odabrana.StatusPrijave);
        _prijave.Verify(r => r.UrediAsync(It.IsAny<PrijavaRadnoMjesto>()), Times.Never());
    }

    // White-box: Path coverage – P1 (osnovna): 1->3->5->7->9->11->[12->13->14]->12->17->19->23->25->26
    // White-box: Branch coverage – odluke 9, 17, 19 i 23 = false, odluka 13 = true
    // White-box: Loop coverage – petlja brojanja (čvor 12): 1 prolaz
    // White-box: Data flow – prihvacene (def 14 -> c-use 17), brojNaCekanju (def 11 -> c-use 19), preostalaMjesta (def 17 -> p-use 23, false)
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_SamoOdabranaIDvaMjesta_OglasOstajeAktivan(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 2);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        PostaviPrijaveOglasa(_prijave, odabrana);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.Prihvaceno, odabrana.StatusPrijave);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
        _prijave.Verify(r => r.UrediAsync(odabrana), Times.Once());
        _oglasi.Verify(r => r.UrediAsync(It.IsAny<OglasRadnoMjesto>()), Times.Never());
    }

    // White-box: Path coverage – P7: 1->3->5->7->9->11->12->17->19->23->25->26 (prazna lista prijava)
    // White-box: Loop coverage – petlja brojanja (čvor 12): 0 prolaza
    // White-box: Data flow – prihvacene (def 11 = 0 -> c-use 17) bez redefinicije u petlji
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_PraznaListaPrijava_OglasOstajeAktivan(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 1);
        PostaviOdabranu(_prijave, PrijavaId);
        PostaviPrijaveOglasa(_prijave);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
    }

    // White-box: Path coverage – P8: 1->3->5->7->9->11->[12->13->15]->12->17->19->23->25->26 (odbijena prijava)
    // White-box: Branch coverage – odluka 13 = false, odluka 15 (NaCekanju) = false
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_OdbijenaPrijavaUListi_NeBrojiSeINeMijenja(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 2);
        PostaviOdabranu(_prijave, PrijavaId);
        var odbijena = NovaPrijava(6, "m2", Status.Odbijeno);
        PostaviPrijaveOglasa(_prijave, odbijena);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.Odbijeno, odbijena.StatusPrijave);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
        _prijave.Verify(r => r.UrediAsync(odbijena), Times.Never());
    }

    // White-box: Path coverage – P9: 1->3->5->7->9->11->[12->13->15->16]->12->17->19->23->25->26 (prijava na čekanju, ima mjesta)
    // White-box: Branch coverage – odluka 15 = true, odluka 19 (visak > 0) = false
    // White-box: Data flow – brojNaCekanju (def 16 -> c-use 19), visak (def 19 -> p-use 19, false)
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_NaCekanjuManjeNegoMjesta_NikogNeOdbija(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 2);
        PostaviOdabranu(_prijave, PrijavaId);
        var naCekanju = NovaPrijava(6, "m2");
        PostaviPrijaveOglasa(_prijave, naCekanju);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.NaCekanju, naCekanju.StatusPrijave);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
    }

    // White-box: Path coverage – P10: 1->3->5->7->9->11->[12->13->14]->12->17->19->23->24->26 (zadnje slobodno mjesto)
    // White-box: Branch coverage – odluka 23 (preostalaMjesta == 0) = true
    // White-box: Data flow – preostalaMjesta (def 17 -> p-use 23, true)
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_ZadnjeSlobodnoMjesto_ZatvaraOglas(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 1);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        PostaviPrijaveOglasa(_prijave, odabrana);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsTrue(oglasPopunjen);
        Assert.AreEqual(Status.Neaktivan, oglas.StatusOglasa);
        _oglasi.Verify(r => r.UrediAsync(oglas), Times.Once());
    }

    // White-box: Path coverage – P11: 1->3->5->7->9->11->[12->13->14]×2->12->17->18->19->23->24->26 (više prihvaćenih nego mjesta)
    // White-box: Branch coverage – odluka 17 (preostalaMjesta < 0) = true
    // White-box: Loop coverage – petlja brojanja: 2 prolaza
    // White-box: Data flow – prihvacene (def 14 -> c-use 14 u sljedećem prolazu), preostalaMjesta (def 18 -> c-use 19 i p-use 23)
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_VisePrihvacenihNegoMjesta_PreostalaMjestaNisuNegativna(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 1);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        var ranijePrihvacena = NovaPrijava(6, "m2", Status.Prihvaceno);
        PostaviPrijaveOglasa(_prijave, odabrana, ranijePrihvacena);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsTrue(oglasPopunjen);
        Assert.AreEqual(Status.Neaktivan, oglas.StatusOglasa);
        _prijave.Verify(r => r.UrediAsync(ranijePrihvacena), Times.Never());
    }

    // White-box: Path coverage – P12: 1->3->5->7->9->11->[12->13->14]->[12->13->15->16]×2->12->17->19->20->[21->22]->21->23->25->26
    // White-box: Branch coverage – odluka 19 (visak > 0) = true, odluka 21 = true pa false, odluka 23 = false
    // White-box: Loop coverage – petlja odbijanja (čvor 21): 1 prolaz
    // White-box: Data flow – brojNaCekanju (def 16 -> c-use 16), visak (def 19 -> p-use 19 true i c-use 20 u Take(visak))
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_ViseNaCekanjuNegoMjesta_OdbijaNajkasnijuPrijavu(int verzija)
    {
        // Arrange: 2 mjesta, odabrana zauzima jedno, na čekanju su dvije prijave
        var oglas = PostaviOglas(_oglasi, 2);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        var ranija = NovaPrijava(6, "m2", minutaNakonPocetka: 10);
        var kasnija = NovaPrijava(7, "m3", minutaNakonPocetka: 20);
        PostaviPrijaveOglasa(_prijave, odabrana, ranija, kasnija);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert: višak je 1, pa se odbija samo najkasnija prijava, a oglas ostaje otvoren
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.Odbijeno, kasnija.StatusPrijave);
        Assert.AreEqual(Status.NaCekanju, ranija.StatusPrijave);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
        _prijave.Verify(r => r.UrediAsync(kasnija), Times.Once());
        _prijave.Verify(r => r.UrediAsync(ranija), Times.Never());
    }

    // White-box: Loop coverage – petlja brojanja: 2 prolaza (oba statusa); petlja odbijanja se ne izvršava
    // White-box: Branch coverage – odluka 13 = true i false u istom pozivu, odluka 19 = false
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_ImaSlobodnihMjesta_OstavljaOglasAktivnim(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 2);
        var odabrana = NovaPrijava(PrijavaId);
        var druga = NovaPrijava(6, "m2");
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(odabrana);
        _prijave.Setup(r => r.DajSvePrijaveOglasaAsync(OglasId))
            .ReturnsAsync(new[] { odabrana, druga });

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsFalse(oglasPopunjen);
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
        Assert.AreEqual(Status.Prihvaceno, odabrana.StatusPrijave);
        Assert.AreEqual(Status.NaCekanju, druga.StatusPrijave);
        _prijave.Verify(r => r.UrediAsync(odabrana), Times.Once());
        _prijave.Verify(r => r.UrediAsync(druga), Times.Never());
        _oglasi.Verify(r => r.UrediAsync(oglas), Times.Never());
    }

    // White-box: Branch coverage – odluka 19 = true i odluka 23 = true u istom pozivu (popunjen oglas odbija sve na čekanju)
    // White-box: Loop coverage – petlja brojanja: 3 prolaza (svi statusi); petlja odbijanja: 1 prolaz
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_PopunjenOglas_OdbijaPrijaveNaCekanju(int verzija)
    {
        // Arrange: oglas traži 2 izvršioca, jedna prijava je ranije prihvaćena, jedna čeka
        PostaviOglas(_oglasi, 2);
        var odabrana = NovaPrijava(PrijavaId);
        var ranijePrihvacena = NovaPrijava(6, "m2", Status.Prihvaceno);
        var naCekanju = NovaPrijava(7, "m3");
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(odabrana);
        _prijave.Setup(r => r.DajSvePrijaveOglasaAsync(OglasId))
            .ReturnsAsync(new[] { odabrana, ranijePrihvacena, naCekanju });

        // Act
        await Pozovi(_servis, verzija, PrijavaId);

        // Assert: odbija se samo prijava na čekanju, ranije prihvaćena ostaje
        Assert.AreEqual(Status.Odbijeno, naCekanju.StatusPrijave);
        Assert.AreEqual(Status.Prihvaceno, ranijePrihvacena.StatusPrijave);
        _prijave.Verify(r => r.UrediAsync(naCekanju), Times.Once());
        _prijave.Verify(r => r.UrediAsync(ranijePrihvacena), Times.Never());
    }

    // White-box: Branch coverage – odluka 23 = true kad je oglas popunjen ranije prihvaćenom prijavom (višak 0)
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_PopunjenOglas_ZatvaraOglas(int verzija)
    {
        // Arrange: oglas traži 2 izvršioca, jedna prijava je ranije prihvaćena
        var oglas = PostaviOglas(_oglasi, 2);
        var odabrana = NovaPrijava(PrijavaId);
        var ranijePrihvacena = NovaPrijava(6, "m2", Status.Prihvaceno);
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(odabrana);
        _prijave.Setup(r => r.DajSvePrijaveOglasaAsync(OglasId))
            .ReturnsAsync(new[] { odabrana, ranijePrihvacena });

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsTrue(oglasPopunjen);
        Assert.AreEqual(Status.Neaktivan, oglas.StatusOglasa);
        _oglasi.Verify(r => r.UrediAsync(oglas), Times.Once());
    }

    // White-box: Loop coverage – petlja odbijanja (čvor 21): 2 prolaza, petlja brojanja: 3 prolaza
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_ZadnjeMjestoIDvijeNaCekanju_OdbijaObje(int verzija)
    {
        // Arrange
        var oglas = PostaviOglas(_oglasi, 1);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        var prva = NovaPrijava(6, "m2", minutaNakonPocetka: 10);
        var druga = NovaPrijava(7, "m3", minutaNakonPocetka: 20);
        PostaviPrijaveOglasa(_prijave, odabrana, prva, druga);

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert
        Assert.IsTrue(oglasPopunjen);
        Assert.AreEqual(Status.Odbijeno, prva.StatusPrijave);
        Assert.AreEqual(Status.Odbijeno, druga.StatusPrijave);
        Assert.AreEqual(Status.Neaktivan, oglas.StatusOglasa);
        _prijave.Verify(r => r.UrediAsync(It.Is<PrijavaRadnoMjesto>(p => p.StatusPrijave == Status.Odbijeno)),
            Times.Exactly(2));
    }

    // White-box: Loop coverage – m prolaza: petlja brojanja 10 prolaza, petlja odbijanja 5 prolaza
    // White-box: Data flow – visak (def 19 -> c-use 20): Take(visak) odbija tačno 5 najkasnijih prijava
    [TestMethod]
    [Owner("Amina Bukvić")]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    [DataRow(4)]
    public async Task PrihvatiPonudu_DevetNaCekanjuICetiriMjesta_OdbijaPetNajkasnijih(int verzija)
    {
        // Arrange: 5 mjesta, odabrana zauzima jedno, ostaju 4 mjesta za 9 prijava na čekanju
        var oglas = PostaviOglas(_oglasi, 5);
        var odabrana = PostaviOdabranu(_prijave, PrijavaId);
        var naCekanju = Enumerable.Range(1, 9)
            .Select(i => NovaPrijava(100 + i, $"m{i}", minutaNakonPocetka: i))
            .ToArray();
        PostaviPrijaveOglasa(_prijave, naCekanju.Prepend(odabrana).ToArray());

        // Act
        bool oglasPopunjen = await Pozovi(_servis, verzija, PrijavaId);

        // Assert: prijave 1–4 (najranije) čekaju, prijave 5–9 (najkasnije) su odbijene
        Assert.IsFalse(oglasPopunjen);
        CollectionAssert.AreEqual(
            Enumerable.Repeat(Status.NaCekanju, 4).Concat(Enumerable.Repeat(Status.Odbijeno, 5)).ToArray(),
            naCekanju.Select(p => p.StatusPrijave).ToArray());
        Assert.AreEqual(Status.Aktivan, oglas.StatusOglasa);
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task OdbijPrijavu_PostojecaPrijava_SpremaOdbijeniStatus()
    {
        // Arrange
        var prijava = NovaPrijava(PrijavaId);
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId)).ReturnsAsync(prijava);

        // Act
        await _servis.OdbijPrijavu(PrijavaId);

        // Assert
        Assert.AreEqual(Status.Odbijeno, prijava.StatusPrijave);
        _prijave.Verify(r => r.UrediAsync(prijava), Times.Once());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task OdbijPrijavu_NepostojecaPrijava_BacaKeyNotFoundException()
    {
        // Arrange
        _prijave.Setup(r => r.DajPoIdAsync(PrijavaId))
            .ReturnsAsync((PrijavaRadnoMjesto?)null);

        // Act
        Func<Task> odbij = () => _servis.OdbijPrijavu(PrijavaId);

        // Assert
        await Assert.ThrowsExactlyAsync<KeyNotFoundException>(odbij);
        _prijave.Verify(r => r.UrediAsync(It.IsAny<PrijavaRadnoMjesto>()),
            Times.Never());
    }

    [TestMethod]
    [Owner("Amina Bukvić")]
    public async Task ObrisiPrijavu_ZadaniId_TraziBrisanjePrijave()
    {
        // Arrange
        _prijave.Setup(r => r.ObrisiAsync(PrijavaId)).Returns(Task.CompletedTask);

        // Act
        await _servis.ObrisiPrijavu(PrijavaId);

        // Assert
        _prijave.Verify(r => r.ObrisiAsync(PrijavaId), Times.Once());
    }
}
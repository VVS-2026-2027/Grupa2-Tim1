using PopravkaBa.Domain.Enums;
using static PopravkaBa.Tests.Nalog.JacinaLozinkeTestHelper;

namespace PopravkaBa.Tests.Nalog
{
    // White-box testovi za JacinaLozinke.Procijeni (projektni zadatak 2).
    // Svaki test se izvršava nad svim verzijama metode (1 = original, 2-4 = code tuning).
    // Brojevi čvorova u komentarima odgovaraju kontrolnom grafu iz sekcije 1 izvještaja.
    [TestClass]
    [TestCategory("Domain")]
    [TestCategory("WhiteBox")]
    public class JacinaLozinkeWhiteBoxTests
    {
        // ---------------------------------------------------------------
        // Bazni skup nezavisnih putanja, V(G) = 16 (TC01, TC04 - TC18)
        // ---------------------------------------------------------------

        // White-box: Path coverage – putanja P1: 1 → 2 → 3 → K (rana provjera vraća Slaba)
        // White-box: MC/DC – odluka 2, uslov JeCestaLozinka = true (A = F, B = T, C = F)
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC01_CestaLozinka_RanoVracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "Password", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: MC/DC – odluka 2, uslov SadrziDioEmaila = true (A = T); par sa TC04
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC02_LozinkaSaDijelomEmaila_RanoVracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "Amina7", "amina@gmail.com");

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: MC/DC – odluka 2, uslov SadrziDatum = true (A = F, B = F, C = T); par sa TC04
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC03_LozinkaSaDatumom_RanoVracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "Kuca!15.03.1998", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P2: jedna cifra, 1 → 2 → 4 → [5 → 6 → 7 → 13 → 16] → 17 → … → 21 → 22 → … → 33
        // White-box: Loop coverage – 1 prolaz kroz petlju
        // White-box: MC/DC – odluka 2, sva tri uslova false (bazni test za parove TC01, TC02, TC03)
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC04_JednaCifra_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "7", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P3: veliko slovo, 6 = F → 8 = T → 9; 21 = F
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC05_JednoVelikoSlovo_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "A", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P4: malo slovo, 8 = F → 10 = T → 11
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC06_JednoMaloSlovo_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "a", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P5: specijalni znak, 10 = F → 12; 25 = T → 26
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC07_JedanSpecijalniZnak_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "!", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P6: petlja 2 puta kroz granu cifre (7)
        // White-box: Loop coverage – 2 prolaza kroz petlju
        // White-box: Data flow – cifre: def u čvoru 7 → c-use u čvoru 7 (cifre++ koristi prethodni rezultat)
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC08_DvijeCifre_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "77", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P7: petlja 2 puta kroz granu specijalnog znaka (12)
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC09_DvaSpecijalnaZnaka_VracaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "!!", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P8: treći znak, 13 = T → 14 = F (nema obrasca)
        // White-box: MC/DC – odluka 14, oba uslova false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC10_TriRazliciteCifre_NemaKazne(int verzija)
        {
            var rezultat = Pozovi(verzija, "759", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P9: 14 = T → 15; 27 = T → 28 (kazna)
        // White-box: Data flow – imaSlabObrazac: def u čvoru 15 → p-use u čvoru 27 (ivica 27 → 28)
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC11_TriIstaZnaka_DobijaKaznu(int verzija)
        {
            var rezultat = Pozovi(verzija, "777", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P10: grana 14 → 15 prođena dva puta
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC12_CetiriIstaZnaka_KaznaSeDajeJednom(int verzija)
        {
            var rezultat = Pozovi(verzija, "7777", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P11: rastući niz slova, 14 = T kroz granu malih slova
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC13_RastuciNizSlova_DobijaKaznu(int verzija)
        {
            var rezultat = Pozovi(verzija, "abc", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P12: cifra + specijalni znak = 2 boda, 29 = F → 31 = T → 32
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC14_CifraISpecijalniZnak_VracaSrednja(int verzija)
        {
            var rezultat = Pozovi(verzija, "7!", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: Path coverage – putanja P13: dužina 8, 17 = T → 18
        // White-box: Data flow – bodovi: def u čvoru 17 (bodovi = 0) → c-use u čvoru 18
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC15_OsamCifara_DobijaBodZaDuzinu(int verzija)
        {
            var rezultat = Pozovi(verzija, "75931864", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: Path coverage – putanja P14: dužina 12, 19 = T → 20 (dodatni bod)
        // White-box: Data flow – bodovi: def u čvoru 18 → c-use u čvoru 20
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC16_DvanaestCifara_DobijaDodatniBodZaDuzinu(int verzija)
        {
            var rezultat = Pozovi(verzija, "759318642097", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: Path coverage – putanja P15: veliko i malo slovo, 23 = T → 24
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC17_VelikoIMaloSlovo_DobijaBod(int verzija)
        {
            var rezultat = Pozovi(verzija, "Ab", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: Path coverage – putanja P16: sva pravila osim dužine 12, 29 = T → 30
        // White-box: Loop coverage – m prolaza (9 znakova, tipična lozinka)
        // White-box: Statement coverage – izvršava sve četiri grane brojanja znakova
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC18_TipicnaJakaLozinka_VracaJaka(int verzija)
        {
            var rezultat = Pozovi(verzija, "Planina1!", Email);

            Assert.AreEqual(Jacina.Jaka, rezultat);
        }

        // ---------------------------------------------------------------
        // MC/DC za odluku 14: (prvi == drugi && drugi == znak) || (drugi == prvi + 1 && znak == drugi + 1)
        // Prefiks "Xy" daje bod za veliko i malo slovo, pa kazna mijenja rezultat (Srednja → Slaba).
        // ---------------------------------------------------------------

        // White-box: MC/DC – odluka 14, prvi == drugi = T, drugi == znak = T → kazna
        // White-box: Condition coverage – oba uslova prvog dijela true
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC19_TriIstaZnakaUSrednjoj_SpustaNaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy777", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: MC/DC – par TC19–TC20: mijenja se samo uslov drugi == znak (T → F), ishod se mijenja
        // White-box: Condition coverage – drugi == znak = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC20_DvaIstaPaDrugiZnak_NemaKazne(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy776", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: MC/DC – par TC19–TC21: mijenja se samo uslov prvi == drugi (T → F), ishod se mijenja
        // White-box: Condition coverage – prvi == drugi = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC21_PrviZnakRazlicit_NemaKazne(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy577", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: MC/DC – odluka 14, drugi == prvi + 1 = T, znak == drugi + 1 = T → kazna
        // White-box: Condition coverage – oba uslova drugog dijela true
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC22_RastuciNizUSrednjoj_SpustaNaSlaba(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy7abc", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: MC/DC – par TC22–TC23: mijenja se samo uslov znak == drugi + 1 (T → F), ishod se mijenja
        // White-box: Condition coverage – znak == drugi + 1 = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC23_NizPrekinutTrecimZnakom_NemaKazne(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy7abd", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: MC/DC – par TC22–TC24: mijenja se samo uslov drugi == prvi + 1 (T → F), ishod se mijenja
        // White-box: Condition coverage – drugi == prvi + 1 = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC24_NizPrekinutDrugimZnakom_NemaKazne(int verzija)
        {
            var rezultat = Pozovi(verzija, "Xy7acd", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // ---------------------------------------------------------------
        // MC/DC za odluku 23: velika > 0 && mala > 0
        // Cifra daje jedan bod, pa bod za slova mijenja rezultat (Slaba → Srednja).
        // ---------------------------------------------------------------

        // White-box: MC/DC – odluka 23, velika > 0 = T, mala > 0 = T → bod
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC25_VelikoIMaloSlovoICifra_VracaSrednja(int verzija)
        {
            var rezultat = Pozovi(verzija, "Kv7", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }

        // White-box: MC/DC – par TC25–TC26: mijenja se samo uslov mala > 0 (T → F), ishod se mijenja
        // White-box: Condition coverage – mala > 0 = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC26_SamoVelikaSlovaICifra_NemaBodaZaSlova(int verzija)
        {
            var rezultat = Pozovi(verzija, "KV7", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // White-box: MC/DC – par TC25–TC27: mijenja se samo uslov velika > 0 (T → F), ishod se mijenja
        // White-box: Condition coverage – velika > 0 = false
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC27_SamoMalaSlovaICifra_NemaBodaZaSlova(int verzija)
        {
            var rezultat = Pozovi(verzija, "kv7", Email);

            Assert.AreEqual(Jacina.Slaba, rezultat);
        }

        // ---------------------------------------------------------------
        // Data flow: kazna mora stići do odluke o jačini
        // ---------------------------------------------------------------

        // White-box: Data flow – bodovi: def u čvoru 28 (bodovi--) → p-use u čvoru 29, kazna spušta Jaka na Srednja
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        [DataRow(4)]
        [Owner("Emina Vatrić")]
        public void TC28_KaznaSpustaJakuNaSrednju(int verzija)
        {
            var rezultat = Pozovi(verzija, "Planin1!aaa", Email);

            Assert.AreEqual(Jacina.Srednja, rezultat);
        }
    }
}

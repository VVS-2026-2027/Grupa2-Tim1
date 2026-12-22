using Microsoft.VisualStudio.TestTools.UnitTesting;
using static PopravkaBa.Tests.PortfolioPomocna;

namespace PopravkaBa.Tests
{
    [TestClass]
    public class PortfolioServiceTests
    {
        // White-box: Path P2, Branch "slikaID <= 0" = true
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T01_SlikaIdNula_Baca(int v)
        {
            var s = Servis(new());
            await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(() => Pozovi(s, v, Id, 0));
        }

        // White-box: Path P3, Branch "?? throw"
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T02_NepostojeciMajstor_Baca(int v)
        {
            var s = Servis(null, false);
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 1));
        }

        // White-box: Path P4, Branch "Count == 0" = true
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T03_PortfolioNull_Baca(int v)
        {
            var s = Servis(null);
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 1));
        }

        // White-box: Path P6, P7; Loop – 2 prolaza
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T04_SlikaNijeUPortfoliju_Baca(int v)
        {
            var s = Servis(new() { Slika(1), Slika(2) });
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 99));
        }

        // White-box: Path P8
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T05_TrazenaSlikaBezUrl_Baca(int v)
        {
            var s = Servis(new() { Slika(1), Slika(2, false) });
            await Assert.ThrowsExactlyAsync<KeyNotFoundException>(() => Pozovi(s, v, Id, 2));
        }

        // White-box: Path P13, P15; Loop – 0 prolaza (prethodna/naredna)
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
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

        // White-box: Path P1, P11, P12; Data flow – pozicija, brojSaOpisom; Loop – 3 prolaza
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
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

        // White-box: Path P10, P14; bez URL-a se ne broji ni opis
        [TestMethod]
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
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
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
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
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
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
        [DynamicData(nameof(PortfolioPomocna.Verzije), typeof(PortfolioPomocna))]
        public async Task T11_PrazanId_Baca(int v)
        {
            var s = Servis(new());
            await Assert.ThrowsExactlyAsync<ArgumentException>(() => Pozovi(s, v, "", 1));
        }
    }
}

using PopravkaBa.Domain.Shared;
using static PopravkaBa.Tests.Nalog.JacinaLozinkeTestHelper;

namespace PopravkaBa.Tests.Nalog
{
    [TestClass]
    public class JacinaLozinkePerformanceTests
    {
        // Tipična duža lozinka bez razmaka, datuma, dijela emaila i čestih riječi,
        // tako da se izvrši cijela petlja kroz znakove (27 znakova).
        private const string Lozinka = "Planina1!Kuca?Most#Rijeka7x";

        [TestMethod]
        [TestCategory("Performance")]
        public void Procijeni_SveVerzije_Mjerenje()
        {
            Izmjeri("Procijeni", () => JacinaLozinke.Procijeni(Lozinka, Email));
            Izmjeri("Procijeni2", () => JacinaLozinke.Procijeni2(Lozinka, Email));
            Izmjeri("Procijeni3", () => JacinaLozinke.Procijeni3(Lozinka, Email));
            Izmjeri("Procijeni4", () => JacinaLozinke.Procijeni4(Lozinka, Email));
        }
    }
}

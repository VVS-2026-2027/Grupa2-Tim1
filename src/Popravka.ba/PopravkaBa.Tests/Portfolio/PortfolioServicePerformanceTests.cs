using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PopravkaBa.Application.Services.Implementation;
using static PopravkaBa.Tests.Portfolio.PortfolioServiceTestHelper;

namespace PopravkaBa.Tests
{
    [TestClass]
    public class PortfolioServicePerformanceTests
    {
        private const int BrojPoziva = 100_000;
        private const int BrojSerija = 5;

        [TestMethod]
        [TestCategory("Performance")]
        public async Task DajPrikazSlike_SveVerzije_Mjerenje()
        {
            await Izmjeri("DajPrikazSlike", s => s.DajPrikazSlike(Id, 25));
            await Izmjeri("DajPrikazSlike2", s => s.DajPrikazSlike2(Id, 25));
            await Izmjeri("DajPrikazSlike3", s => s.DajPrikazSlike3(Id, 25));
            await Izmjeri("DajPrikazSlike4", s => s.DajPrikazSlike4(Id, 25));
        }

        private static PortfolioService NoviServis() =>
            Servis(Enumerable.Range(1, 50).Select(i => Slika(i, opis: "opis")).ToList());

        private static async Task Izmjeri(string naziv, Func<PortfolioService, Task> poziv)
        {
            var zagrijavanje = NoviServis();
            for (int i = 0; i < 1_000; i++) await poziv(zagrijavanje);

            var vremena = new List<double>();
            long memorija = 0;
            for (int s = 0; s < BrojSerija; s++)
            {
                var servis = NoviServis();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                long prije = GC.GetTotalAllocatedBytes(precise: true);
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < BrojPoziva; i++) await poziv(servis);
                sw.Stop();
                memorija = GC.GetTotalAllocatedBytes(precise: true) - prije;
                vremena.Add(sw.Elapsed.TotalMilliseconds * 1000 / BrojPoziva);
            }
            vremena.Sort();
            Console.WriteLine($"{naziv}: {vremena[BrojSerija / 2]:F3} µs po pozivu (medijan od {BrojSerija} serija), {memorija / BrojPoziva} B po pozivu");
        }
    }
}
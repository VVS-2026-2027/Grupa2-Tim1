using PopravkaBa.Application.Strategies.Implementation;
using PopravkaBa.Domain.Enums;
using PopravkaBa.Application.Strategies.Interface;
using PopravkaBa.Domain.Models;
using static PopravkaBa.Tests.Statistika.StatistikaTestHelper;

namespace PopravkaBa.Tests.Statistika;

[TestClass]
[TestCategory("Service")]
public class StatistikaStrategyTests
{
    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_OcjenaOpadajuce_NajboljaOcjenaPrva()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaOcjena(), Sortiranje.Descending);

        // Assert
        CollectionAssert.AreEqual(new[] { "b", "a", "c" }, redoslijed);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_OcjenaRastuce_NajlosijaOcjenaPrva()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaOcjena(), Sortiranje.Ascending);

        // Assert
        CollectionAssert.AreEqual(new[] { "c", "a", "b" }, redoslijed);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_PosloviOpadajuce_NajviseZavrsenihPoslovaPrvi()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaPoslovi(), Sortiranje.Descending);

        // Assert
        CollectionAssert.AreEqual(new[] { "a", "c", "b" }, redoslijed);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_MajstorRastuce_AbecednoPoImenu()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaMajstor(), Sortiranje.Ascending);

        // Assert
        CollectionAssert.AreEqual(new[] { "b", "a", "c" }, redoslijed);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_KategorijaRastuce_AbecednoPoKategoriji()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaKategorija(), Sortiranje.Ascending);

        // Assert
        CollectionAssert.AreEqual(new[] { "b", "a", "c" }, redoslijed);
    }

    [TestMethod]
    [Owner("Aid Mustafić")]
    public void Primijeni_MjestoOpadajuce_ObrnutoAbecednoPoMjestu()
    {
        // Act
        var redoslijed = Poredaj(new SortStatistikaMjesto(), Sortiranje.Descending);

        // Assert
        CollectionAssert.AreEqual(new[] { "a", "c", "b" }, redoslijed);
    }
}

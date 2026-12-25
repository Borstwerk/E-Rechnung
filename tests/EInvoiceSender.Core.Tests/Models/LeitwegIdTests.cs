using EInvoiceSender.Core.Models;
using Xunit;

namespace EInvoiceSender.Core.Tests.Models;

/// <summary>Aufbau und Prüfziffer der Leitweg-ID (ER-040-FLD-01).</summary>
public sealed class LeitwegIdTests
{
    [Theory]
    [InlineData("04011000-12345-03")]
    [InlineData("04011000-1234512345-06")]
    [InlineData("  04011000-12345-03  ")]
    public void EineGültigeLeitwegIdWirdErkannt(string value)
    {
        Assert.True(LeitwegId.HasStructure(value));
        Assert.True(LeitwegId.IsValid(value));
    }

    /// <summary>
    /// Buchstaben zählen wie bei der IBAN als 10 bis 35. Zu jedem Rumpf passt
    /// genau eine der möglichen Prüfziffern.
    /// </summary>
    [Theory]
    [InlineData("991-ABC1")]
    [InlineData("99-Z")]
    [InlineData("991")]
    public void ZuJedemRumpfPasstGenauEinePrüfziffer(string body)
    {
        string[] valid = [.. Enumerable.Range(2, 97).Select(i => $"{body}-{i:00}").Where(LeitwegId.IsValid)];

        Assert.Single(valid);
        Assert.True(LeitwegId.IsValid(valid[0].ToLowerInvariant()));
    }

    [Theory]
    [InlineData("04011000-12345-04")]
    [InlineData("04011000-12354-03")]
    [InlineData("04011000-ABCDE-99")]
    public void EineFalschePrüfzifferHatDenAufbauIstAberUngültig(string value)
    {
        Assert.True(LeitwegId.HasStructure(value));
        Assert.False(LeitwegId.IsValid(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Kostenstelle 4711")]
    [InlineData("4711")]
    [InlineData("0-12345-03")]
    [InlineData("0401100012345-12345-03")]
    [InlineData("04011000-12 345-03")]
    [InlineData("04011000--03")]
    [InlineData("04011000-12345-3")]
    [InlineData("A4011000-12345-03")]
    public void AndereReferenzenHabenNichtDenAufbau(string? value)
    {
        Assert.False(LeitwegId.HasStructure(value));
        Assert.False(LeitwegId.IsValid(value));
    }
}

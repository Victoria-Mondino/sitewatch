using System.ComponentModel.DataAnnotations;
using SiteWatch.Core.Common;
using SiteWatch.Core.Dtos;

namespace SiteWatch.Tests;

public class ValidationTests
{
    private static List<ValidationResult> Validate(SiteRequest r)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(r, new ValidationContext(r), results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void Valid_request_passes() =>
        Assert.Empty(Validate(new SiteRequest { Name = "Shop", Url = "https://shop.com", ClientName = "Acme", CheckIntervalMinutes = 5, Tags = ["ecommerce"] }));

    [Theory]
    [InlineData("ftp://site.com", 5)]
    [InlineData("not a url", 5)]
    [InlineData("https://site.com", 3)]
    public void Invalid_url_or_interval_fails(string url, int interval) =>
        Assert.NotEmpty(Validate(new SiteRequest { Name = "Shop", Url = url, ClientName = "Acme", CheckIntervalMinutes = interval }));

    [Theory]
    [InlineData("Estudio Pampa & Co.", "estudio-pampa-co")]
    [InlineData("  Café Ñandú ", "cafe-nandu")]
    public void Slug_is_url_friendly(string input, string expected) => Assert.Equal(expected, Slug.From(input));
}

using Steward.Api.Authentication;

namespace Steward.Api.Tests.Authentication;

public sealed class ProductionIssuerValidatorTests
{
    [Theory]
    [InlineData(
        "https://steward.example.com/",
        "https://steward.example.com/")]
    [InlineData(
        "https://steward.example.com",
        "https://steward.example.com/")]
    public void Validate_WithValidIssuer_ReturnsUri(
        string issuer,
        string expected)
    {
        var result = ProductionIssuerValidator.Validate(issuer);

        Assert.Equal(expected, result.AbsoluteUri);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-a-uri")]
    [InlineData("/relative")]
    [InlineData("http://steward.example.com/")]
    [InlineData("ftp://steward.example.com/")]
    [InlineData("https://steward.example.com/api")]
    [InlineData("https://steward.example.com/?test=true")]
    [InlineData("https://steward.example.com/#fragment")]
    [InlineData("https://user:password@steward.example.com/")]
    public void Validate_WithInvalidIssuer_Throws(
        string? issuer)
    {
        Assert.Throws<InvalidOperationException>(() =>
            ProductionIssuerValidator.Validate(issuer));
    }
}

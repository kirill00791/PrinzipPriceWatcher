using FluentAssertions;
using PrinzipPriceWatcher.Application.Services;

namespace PrinzipPriceWatcher.Tests;

public class PrinzipUrlTests
{
    [Fact]
    public void Normalize_trims_query_and_ensures_trailing_slash()
    {
        var result = PrinzipUrl.Normalize("https://prinzip.su/flats/shartashpark/65180?utm=1");

        result.Should().Be("https://prinzip.su/flats/shartashpark/65180/");
    }

    [Fact]
    public void Validate_accepts_https_flats_url()
    {
        var act = () => PrinzipUrl.Validate("https://www.prinzip.su/flats/demo/123/");

        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_rejects_http()
    {
        var act = () => PrinzipUrl.Validate("http://prinzip.su/flats/demo/123/");

        act.Should().Throw<ArgumentException>().WithMessage("*HTTPS*");
    }

    [Fact]
    public void Validate_rejects_foreign_host()
    {
        var act = () => PrinzipUrl.Validate("https://example.com/flats/demo/123/");

        act.Should().Throw<ArgumentException>().WithMessage("*prinzip.su*");
    }

    [Fact]
    public void Validate_rejects_non_flat_path()
    {
        var act = () => PrinzipUrl.Validate("https://prinzip.su/projects/");

        act.Should().Throw<ArgumentException>().WithMessage("*apartment*");
    }
}

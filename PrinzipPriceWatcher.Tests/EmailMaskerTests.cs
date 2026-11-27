using FluentAssertions;
using PrinzipPriceWatcher.Application.Services;

namespace PrinzipPriceWatcher.Tests;

public class EmailMaskerTests
{
    [Theory]
    [InlineData("user@example.com", "u***@example.com")]
    [InlineData("a@b.co", "a***@b.co")]
    [InlineData("kirill.test@mail.ru", "k***@mail.ru")]
    public void Mask_hides_local_part_keeping_first_char(string email, string expected)
    {
        EmailMasker.Mask(email).Should().Be(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Mask_empty_returns_empty(string email)
    {
        EmailMasker.Mask(email).Should().BeEmpty();
    }

    [Theory]
    [InlineData("nodomain")]
    [InlineData("@onlydomain.com")]
    [InlineData("local@")]
    public void Mask_invalid_returns_stars(string email)
    {
        EmailMasker.Mask(email).Should().Be("***");
    }
}

using Folium.Search;

namespace Folium.Tests;

public sealed class LanguageNameTests
{
    [Theory]
    [InlineData("eng", "English")]
    [InlineData("cze", "Czech")]
    [InlineData("ger", "German")]
    [InlineData("mao", "Māori")]
    [InlineData("fre", "French")]
    [InlineData("srp", "Serbian")]
    [InlineData("eng, spa", "English, Spanish")]
    [InlineData("zzq", "zzq")]
    [InlineData("", "")]
    public void LanguageCodesBecomeNames(string codes, string expected)
    {
        Assert.Equal(expected, string.Join(", ", LanguageName.All(codes)));
    }
}

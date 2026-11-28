using System.Xml.Linq;
using FluentAssertions;

namespace EbookManager.Tests.App.Resources;

public sealed class AuthorExclusionLocalizationTests
{
    [Theory]
    [InlineData("")][InlineData(".nl")][InlineData(".de")][InlineData(".fr")][InlineData(".es")][InlineData(".it")]
    public void Author_pair_choices_and_results_are_localized(string suffix)
    {
        var strings = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "TestAssets", "Strings", $"AppResources{suffix}.resx"))
            .Descendants("data").ToDictionary(row => row.Attribute("name")!.Value, row => row.Element("value")!.Value);
        foreach (var key in new[] { "AuthorDifferent", "AuthorIgnoredShow", "AuthorIgnoredRestore", "AuthorDifferentSaved", "AuthorIgnoredRestored", "AuthorIgnoredFailed", "AuthorIgnoredCount" })
            strings[key].Should().NotBeNullOrWhiteSpace().And.NotBe(key);
        strings["AuthorIgnoredCount"].Should().Contain("{0}");
    }
}

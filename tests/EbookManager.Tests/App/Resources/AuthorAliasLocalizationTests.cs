using System.Xml.Linq;
using EbookManager.Domain.Authors;
using FluentAssertions;

namespace EbookManager.Tests.App.Resources;

public sealed class AuthorAliasLocalizationTests
{
    [Theory]
    [InlineData("")][InlineData(".nl")][InlineData(".de")][InlineData(".fr")][InlineData(".es")][InlineData(".it")]
    public void Alias_labels_and_validation_are_translated_in_both_directions(string suffix)
    {
        var strings = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "TestAssets", "Strings", $"AppResources{suffix}.resx"))
            .Descendants("data").ToDictionary(row => row.Attribute("name")!.Value, row => row.Element("value")!.Value);
        strings["AuthorIncludeLinkedBooks"].Should().NotBeNullOrWhiteSpace().And.NotBe("AuthorIncludeLinkedBooks");
        strings["Authors"].Should().NotBeNullOrWhiteSpace();
        string[] labels = ["Title", "Type", "Name", "Existing", "New", "Help", "Add", "Edit", "Open", "Remove",
            "Via", "ConfirmRemove", "RefreshFailed", "MergeBlocked", "DifferentBlocked"];
        foreach (var key in labels.Concat(Enum.GetNames<AliasResult>()).Concat(
            Enum.GetNames<AuthorAliasKind>().SelectMany(kind => new[] { "Kind" + kind, "Reverse" + kind })))
            strings["Alias" + key].Should().NotBeNullOrWhiteSpace().And.NotBe("Alias" + key);
        string.Format(strings["AliasConfirmRemove"], "Robin", "Alex").Should().Contain("Robin").And.Contain("Alex");
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class ForbiddenWordSourceTests
{
    private ForbiddenWordSource _forbiddenWordSource;

    [SetUp]
    public void SetUp()
    {
        _forbiddenWordSource = new ForbiddenWordSource();
    }

    [Test]
    public void Test_LoadEntries_EmbeddedWordLists_ReturnsEntries()
    {
        IReadOnlyList<string> entries = _forbiddenWordSource.LoadEntries();

        Assert.That(entries, Is.Not.Empty);
    }

    [Test]
    public void Test_LoadEntries_EmbeddedWordLists_SkipsEmptyLines()
    {
        IReadOnlyList<string> entries = _forbiddenWordSource.LoadEntries();

        Assert.That(entries, Has.None.Empty);
    }
}

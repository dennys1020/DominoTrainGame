using NUnit.Framework;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class LobbyCodeGeneratorTests
{
    private const string ValidCode = "ABC234";
    private const string LowercaseCode = "abc234";
    private const string ShortCode = "ABC23";
    private const string LongCode = "ABC2345";
    private const string AmbiguousCharactersCode = "ABCO10";

    private LobbyCodeGenerator _lobbyCodeGenerator;

    [SetUp]
    public void SetUp()
    {
        _lobbyCodeGenerator = new LobbyCodeGenerator();
    }

    [Test]
    public void Test_Generate_AnyCall_ReturnsValidCode()
    {
        string lobbyCode = _lobbyCodeGenerator.Generate();

        Assert.That(_lobbyCodeGenerator.IsValid(lobbyCode), Is.True);
    }

    [Test]
    public void Test_IsValid_CodeWithAllowedCharacters_ReturnsTrue()
    {
        bool isValid = _lobbyCodeGenerator.IsValid(ValidCode);

        Assert.That(isValid, Is.True);
    }

    [TestCase(LowercaseCode)]
    [TestCase(ShortCode)]
    [TestCase(LongCode)]
    [TestCase(AmbiguousCharactersCode)]
    [TestCase(null)]
    public void Test_IsValid_CodeOutsideFormat_ReturnsFalse(string invalidCode)
    {
        bool isValid = _lobbyCodeGenerator.IsValid(invalidCode);

        Assert.That(isValid, Is.False);
    }
}

using NUnit.Framework;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class GuestUsernameGeneratorTests
{
    private const string GuestUsernamePattern = "^Guest[1-9][0-9]{5}$";

    private GuestUsernameGenerator _guestUsernameGenerator;

    [SetUp]
    public void SetUp()
    {
        _guestUsernameGenerator = new GuestUsernameGenerator();
    }

    [Test]
    public void Test_Generate_AnyCall_ReturnsGuestPrefixWithSixDigitNumber()
    {
        string guestUsername = _guestUsernameGenerator.Generate();

        Assert.That(guestUsername, Does.Match(GuestUsernamePattern));
    }
}

using NUnit.Framework;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class VerificationCodeGeneratorTests
{
    private const string VerificationCodePattern = "^[0-9]{6}$";

    private VerificationCodeGenerator _verificationCodeGenerator;

    [SetUp]
    public void SetUp()
    {
        _verificationCodeGenerator = new VerificationCodeGenerator();
    }

    [Test]
    public void Test_Generate_AnyCall_ReturnsSixDigits()
    {
        string verificationCode = _verificationCodeGenerator.Generate();

        Assert.That(verificationCode, Does.Match(VerificationCodePattern));
    }
}

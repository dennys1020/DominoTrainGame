using System;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class PasswordHasherTests
{
    private const int EncodedHashLength = 49;
    private const int ShortHashLength = 3;
    private const string Password = "Domino-Train-2026";
    private const string OtherPassword = "Domino-Train-2027";
    private const string NotBase64Hash = "not a base64 hash!";

    private PasswordHasher _passwordHasher;
    private string _password;

    [SetUp]
    public void SetUp()
    {
        _passwordHasher = new PasswordHasher();
        _password = Password;
    }

    [Test]
    public void Test_Hash_NullPassword_ThrowsArgumentNullException()
    {
        _password = null;

        Assert.Throws<ArgumentNullException>(HashArrangedPassword);
    }

    [Test]
    public void Test_Hash_SamePasswordTwice_ReturnsDifferentHashes()
    {
        string firstHash = _passwordHasher.Hash(Password);

        string secondHash = _passwordHasher.Hash(Password);

        Assert.That(secondHash, Is.Not.EqualTo(firstHash));
    }

    [Test]
    public void Test_Verify_MatchingPassword_ReturnsTrue()
    {
        string hashedPassword = _passwordHasher.Hash(Password);

        bool isMatch = _passwordHasher.Verify(hashedPassword, Password);

        Assert.That(isMatch, Is.True);
    }

    [Test]
    public void Test_Verify_DifferentPassword_ReturnsFalse()
    {
        string hashedPassword = _passwordHasher.Hash(Password);

        bool isMatch = _passwordHasher.Verify(hashedPassword, OtherPassword);

        Assert.That(isMatch, Is.False);
    }

    [Test]
    public void Test_Verify_NullHash_ReturnsFalse()
    {
        bool isMatch = _passwordHasher.Verify(null, Password);

        Assert.That(isMatch, Is.False);
    }

    [Test]
    public void Test_Verify_EmptyPassword_ReturnsFalse()
    {
        string hashedPassword = _passwordHasher.Hash(Password);

        bool isMatch = _passwordHasher.Verify(hashedPassword, string.Empty);

        Assert.That(isMatch, Is.False);
    }

    [Test]
    public void Test_Verify_HashNotInBase64_ReturnsFalse()
    {
        bool isMatch = _passwordHasher.Verify(NotBase64Hash, Password);

        Assert.That(isMatch, Is.False);
    }

    [Test]
    public void Test_Verify_HashWithWrongLength_ReturnsFalse()
    {
        string shortHash = Convert.ToBase64String(new byte[ShortHashLength]);

        bool isMatch = _passwordHasher.Verify(shortHash, Password);

        Assert.That(isMatch, Is.False);
    }

    [Test]
    public void Test_Verify_HashWithUnknownFormatMarker_ReturnsFalse()
    {
        string unknownFormatHash = Convert.ToBase64String(new byte[EncodedHashLength]);

        bool isMatch = _passwordHasher.Verify(unknownFormatHash, Password);

        Assert.That(isMatch, Is.False);
    }

    private void HashArrangedPassword()
    {
        _passwordHasher.Hash(_password);
    }
}

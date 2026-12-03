using System;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Navigation;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Navigation;

[TestFixture]
public sealed class ProfileOwnerTests
{
    private const string Username = "denisse";
    private const string WhitespaceText = "   ";

    private string _username;

    [SetUp]
    public void SetUp()
    {
        _username = Username;
    }

    [Test]
    public void Test_SignedInPlayer_Instance_IsSignedInPlayer()
    {
        Assert.That(ProfileOwner.SignedInPlayer.IsSignedInPlayer, Is.True);
    }

    [Test]
    public void Test_CreateOtherPlayer_Username_IsNotSignedInPlayer()
    {
        ProfileOwner profileOwner = ProfileOwner.CreateOtherPlayer(Username);

        Assert.That(profileOwner.IsSignedInPlayer, Is.False);
    }

    [Test]
    public void Test_CreateOtherPlayer_Username_KeepsUsername()
    {
        ProfileOwner profileOwner = ProfileOwner.CreateOtherPlayer(Username);

        Assert.That(profileOwner.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_CreateOtherPlayer_BlankUsername_ThrowsArgumentException()
    {
        _username = WhitespaceText;

        Assert.Throws<ArgumentException>(CreateArrangedOwner);
    }

    private void CreateArrangedOwner()
    {
        ProfileOwner.CreateOtherPlayer(_username);
    }
}

using System;
using System.ServiceModel;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Constraints;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.UseCases;
using DominoTrainGame.Server.Service.DataContracts;
using DominoTrainGame.Server.Service.Faults;
using DominoTrainGame.Server.Service.GameServices;
using DominoTrainGame.Server.Service.Sessions;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Service.Tests.Unit.GameServices;

[TestFixture]
public sealed class ProfileServiceTests
{
    private const int PlayerId = 7;
    private const int OtherPlayerId = 8;
    private const int GuestPlayerId = 21;
    private const int GamesPlayed = 31;
    private const int Wins = 12;
    private const int TotalPoints = 240;
    private const string Username = "samuel";
    private const string OtherUsername = "denisse";
    private const string GuestUsername = "Guest123456";
    private const string NewUsername = "samuel26";
    private const string NewUsernameWithSpaces = "  samuel26  ";
    private const string Biography = "I like trains.";
    private const string Password = "Domino#2026";
    private const string FaultDetailPropertyName = nameof(FaultException<GameServiceFault>.Detail);
    private const string FaultCodePropertyName = nameof(GameServiceFault.Code);

    private IProfile _profile;
    private IAccountDeletion _accountDeletion;
    private SessionTokenRegistry _sessionTokens;
    private ServiceFaultTranslator _faultTranslator;
    private ProfileService _profileService;
    private PlayerIdentity _player;
    private string _sessionToken;
    private ProfileRequest _profileRequest;
    private UsernameChangeRequest _usernameRequest;

    [SetUp]
    public void SetUp()
    {
        _player = new PlayerIdentity(PlayerId, Username);
        _profile = Substitute.For<IProfile>();
        _accountDeletion = Substitute.For<IAccountDeletion>();
        _sessionTokens = new SessionTokenRegistry(Substitute.For<IClock>(), Substitute.For<IPresenceTracker>());
        _faultTranslator = new ServiceFaultTranslator();
        _sessionToken = _sessionTokens.Issue(_player);
        _profileRequest = new ProfileRequest { SessionToken = _sessionToken, Username = Username };
        _usernameRequest = new UsernameChangeRequest
        {
            SessionToken = _sessionToken,
            NewUsername = NewUsernameWithSpaces
        };

        ArrangeStoredProfile();
        CreateProfileService();
    }

    [Test]
    public void Test_Constructor_NullProfile_ThrowsArgumentNullException()
    {
        _profile = null;

        Assert.Throws<ArgumentNullException>(CreateProfileService);
    }

    [Test]
    public void Test_Constructor_NullAccountDeletion_ThrowsArgumentNullException()
    {
        _accountDeletion = null;

        Assert.Throws<ArgumentNullException>(CreateProfileService);
    }

    [Test]
    public void Test_Constructor_NullSessionTokens_ThrowsArgumentNullException()
    {
        _sessionTokens = null;

        Assert.Throws<ArgumentNullException>(CreateProfileService);
    }

    [Test]
    public void Test_Constructor_NullFaultTranslator_ThrowsArgumentNullException()
    {
        _faultTranslator = null;

        Assert.Throws<ArgumentNullException>(CreateProfileService);
    }

    [Test]
    public void Test_GetProfile_NullRequest_ThrowsSessionNotFoundFault()
    {
        _profileRequest = null;

        Assert.That(GetArrangedProfile, ThrowsFaultWithCode(GameServiceFaultCode.SessionNotFound));
    }

    [Test]
    public void Test_GetProfile_Guest_ThrowsGuestNotAllowedFault()
    {
        _profileRequest.SessionToken = _sessionTokens.Issue(
            PlayerIdentity.CreateGuest(GuestPlayerId, GuestUsername));

        Assert.That(GetArrangedProfile, ThrowsFaultWithCode(GameServiceFaultCode.GuestNotAllowed));
    }

    [Test]
    public void Test_GetProfile_UnknownPlayer_ThrowsPlayerNotFoundFault()
    {
        _profileRequest.Username = OtherUsername;
        _profile.FindProfileByUsername(OtherUsername).Returns(PlayerProfileSummary.Empty);

        Assert.That(GetArrangedProfile, ThrowsFaultWithCode(GameServiceFaultCode.PlayerNotFound));
    }

    [Test]
    public void Test_GetProfile_OwnDeletedAccount_ThrowsPlayerNotFoundFault()
    {
        _profile.FindOwnProfile(_player).Returns(PlayerProfileSummary.Empty);

        Assert.That(GetArrangedProfile, ThrowsFaultWithCode(GameServiceFaultCode.PlayerNotFound));
    }

    [Test]
    public void Test_GetProfile_OwnUsernameChangedAfterLogin_ReturnsStoredUsername()
    {
        PlayerProfileSummary renamedProfile = CreateStoredProfile(new PlayerIdentity(PlayerId, NewUsername));
        _profile.FindOwnProfile(_player).Returns(renamedProfile);

        ProfileResponse response = _profileService.GetProfile(_profileRequest);

        Assert.That(response.Username, Is.EqualTo(NewUsername));
    }

    [Test]
    public void Test_GetProfile_OtherPlayer_ReturnsUsernameOfThatPlayer()
    {
        PlayerProfileSummary otherProfile = CreateStoredProfile(new PlayerIdentity(OtherPlayerId, OtherUsername));
        _profileRequest.Username = OtherUsername;
        _profile.FindProfileByUsername(OtherUsername).Returns(otherProfile);
        _profile.GetProfileStatistics(OtherPlayerId).Returns(PlayerProfileStatistics.Empty);

        ProfileResponse response = _profileService.GetProfile(_profileRequest);

        Assert.That(response.Username, Is.EqualTo(OtherUsername));
    }

    [Test]
    public void Test_GetProfile_StoredProfile_ReturnsBiography()
    {
        ProfileResponse response = _profileService.GetProfile(_profileRequest);

        Assert.That(response.Biography, Is.EqualTo(Biography));
    }

    [Test]
    public void Test_GetProfile_StoredProfile_ReturnsTotalPoints()
    {
        ProfileResponse response = _profileService.GetProfile(_profileRequest);

        Assert.That(response.TotalPoints, Is.EqualTo(TotalPoints));
    }

    [Test]
    public void Test_UpdateBiography_StoredProfile_DoesNotThrow()
    {
        _profile.UpdateProfileBiography(PlayerId, Biography).Returns(true);

        Assert.DoesNotThrow(UpdateArrangedBiography);
    }

    [Test]
    public void Test_UpdateBiography_MissingProfile_ThrowsPlayerNotFoundFault()
    {
        Assert.That(UpdateArrangedBiography, ThrowsFaultWithCode(GameServiceFaultCode.PlayerNotFound));
    }

    [Test]
    public void Test_UpdateSocialLinks_MissingProfile_ThrowsPlayerNotFoundFault()
    {
        Assert.That(UpdateArrangedSocialLinks, ThrowsFaultWithCode(GameServiceFaultCode.PlayerNotFound));
    }

    [Test]
    public void Test_UpdateAvatar_MissingProfile_ThrowsPlayerNotFoundFault()
    {
        Assert.That(UpdateArrangedAvatar, ThrowsFaultWithCode(GameServiceFaultCode.PlayerNotFound));
    }

    [Test]
    public void Test_ChangeUsername_AvailableUsername_UpdatesSessionUsername()
    {
        ChangeArrangedUsername();

        PlayerIdentity tokenOwner = _sessionTokens.Resolve(_sessionToken);

        Assert.That(tokenOwner.Username, Is.EqualTo(NewUsername));
    }

    [TestCase(ChangeUsernameStatus.UsernameTaken, GameServiceFaultCode.UsernameAlreadyTaken)]
    [TestCase(ChangeUsernameStatus.GuestNotAllowed, GameServiceFaultCode.GuestNotAllowed)]
    public void Test_ChangeUsername_RejectedUsername_ThrowsFault(
        ChangeUsernameStatus status,
        GameServiceFaultCode expectedFaultCode)
    {
        _profile.ChangeProfileUsername(PlayerId, NewUsername).Returns(status);

        Assert.That(ChangeArrangedUsername, ThrowsFaultWithCode(expectedFaultCode));
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_RevokesSession()
    {
        _accountDeletion.DeleteAccount(Arg.Any<PlayerIdentity>(), Password).Returns(true);

        DeleteArrangedAccount();

        Assert.That(_sessionTokens.Resolve(_sessionToken).IsEmpty, Is.True);
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_KeepsSession()
    {
        DeleteArrangedAccount();

        PlayerIdentity tokenOwner = _sessionTokens.Resolve(_sessionToken);

        Assert.That(tokenOwner.PlayerId, Is.EqualTo(PlayerId));
    }

    private static IResolveConstraint ThrowsFaultWithCode(GameServiceFaultCode faultCode)
    {
        IResolveConstraint faultConstraint = Throws.TypeOf<FaultException<GameServiceFault>>()
            .With.Property(FaultDetailPropertyName)
            .Property(FaultCodePropertyName)
            .EqualTo(faultCode);
        return faultConstraint;
    }

    private static PlayerProfileSummary CreateStoredProfile(PlayerIdentity player)
    {
        PlayerProfileSummary storedProfile = new PlayerProfileSummary(
            player,
            new ProfileDetails(Biography, string.Empty, DateTime.MinValue),
            SocialLinks.Empty);
        return storedProfile;
    }

    private void ArrangeStoredProfile()
    {
        PlayerProfileSummary storedProfile = CreateStoredProfile(_player);

        _profile.FindOwnProfile(_player).Returns(storedProfile);
        _profile.GetProfileStatistics(PlayerId).Returns(new PlayerProfileStatistics(GamesPlayed, Wins, TotalPoints));
    }

    private void CreateProfileService()
    {
        _profileService = new ProfileService(_profile, _accountDeletion, _sessionTokens, _faultTranslator);
    }

    private void GetArrangedProfile()
    {
        _profileService.GetProfile(_profileRequest);
    }

    private void UpdateArrangedBiography()
    {
        _profileService.UpdateBiography(new BiographyUpdateRequest
        {
            SessionToken = _sessionToken,
            Biography = Biography
        });
    }

    private void UpdateArrangedSocialLinks()
    {
        _profileService.UpdateSocialLinks(new SocialLinksUpdateRequest { SessionToken = _sessionToken });
    }

    private void UpdateArrangedAvatar()
    {
        _profileService.UpdateAvatar(new AvatarUpdateRequest { SessionToken = _sessionToken });
    }

    private void ChangeArrangedUsername()
    {
        _profileService.ChangeUsername(_usernameRequest);
    }

    private void DeleteArrangedAccount()
    {
        _profileService.DeleteAccount(new AccountDeletionRequest
        {
            SessionToken = _sessionToken,
            Password = Password
        });
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Persistence.Data;
using DominoTrainGame.Server.Persistence.Data.Repositories;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Persistence.Tests.Integration.Data.Repositories;

[TestFixture]
public sealed class PlayerRepositoryTests
{
    private const int ExpectedProfileCount = 1;
    private const int NoProfiles = 0;
    private const int UnknownPlayerId = -1;
    private const string Username = "samuel";
    private const string Email = "samuel@uv.mx";
    private const string PasswordHash = "stored-hash";
    private const string NewPasswordHash = "new-stored-hash";
    private const string OtherUsername = "denisse";
    private const string OtherEmail = "denisse@uv.mx";
    private const string GuestUsername = "Guest123456";
    private const string UnknownIdentifier = "nobody";
    private const string EmptyText = "";
    private const string WhitespaceText = "   ";

    private TransactionScope _transaction;
    private DatabaseExecutor _databaseExecutor;
    private IClock _clock;
    private PlayerRepository _playerRepository;
    private FriendshipRepository _friendshipRepository;
    private PlayerRegistration _registration;
    private string _guestUsername;

    [SetUp]
    public void SetUp()
    {
        _transaction = new TransactionScope();
        _databaseExecutor = new DatabaseExecutor();
        _clock = new SystemClock();
        _playerRepository = new PlayerRepository(_databaseExecutor, _clock);
        _friendshipRepository = new FriendshipRepository(_databaseExecutor, _clock);
        _registration = new PlayerRegistration(Username, Email, PasswordHash);
        _guestUsername = GuestUsername;
    }

    [TearDown]
    public void TearDown()
    {
        _transaction.Dispose();
    }

    [Test]
    public void Test_Constructor_NullDatabaseExecutor_ThrowsArgumentNullException()
    {
        _databaseExecutor = null;

        Assert.Throws<ArgumentNullException>(CreatePlayerRepository);
    }

    [Test]
    public void Test_Constructor_NullClock_ThrowsArgumentNullException()
    {
        _clock = null;

        Assert.Throws<ArgumentNullException>(CreatePlayerRepository);
    }

    [Test]
    public void Test_CreatePlayer_NewPlayer_ReturnsTrue()
    {
        bool isRegistered = _playerRepository.CreatePlayer(_registration);

        Assert.That(isRegistered, Is.True);
    }

    [Test]
    public void Test_CreatePlayer_NewPlayer_CreatesProfile()
    {
        _playerRepository.CreatePlayer(_registration);

        int profileCount = _databaseExecutor.Execute(CountProfilesByUsername, Username);

        Assert.That(profileCount, Is.EqualTo(ExpectedProfileCount));
    }

    [Test]
    public void Test_CreatePlayer_UsernameTaken_ReturnsFalse()
    {
        _playerRepository.CreatePlayer(_registration);
        _registration = new PlayerRegistration(Username, OtherEmail, PasswordHash);

        bool isRegistered = _playerRepository.CreatePlayer(_registration);

        Assert.That(isRegistered, Is.False);
    }

    [Test]
    public void Test_CreatePlayer_EmailTaken_ReturnsFalse()
    {
        _playerRepository.CreatePlayer(_registration);
        _registration = new PlayerRegistration(OtherUsername, Email, PasswordHash);

        bool isRegistered = _playerRepository.CreatePlayer(_registration);

        Assert.That(isRegistered, Is.False);
    }

    [Test]
    public void Test_CreatePlayer_NullRegistration_ThrowsArgumentNullException()
    {
        _registration = null;

        Assert.Throws<ArgumentNullException>(CreateArrangedPlayer);
    }

    [Test]
    public void Test_FindCredentials_RegisteredUsername_ReturnsUsername()
    {
        _playerRepository.CreatePlayer(_registration);

        PlayerCredentials credentials = _playerRepository.FindCredentials(Username);

        Assert.That(credentials.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_FindCredentials_RegisteredUsername_ReturnsStoredPasswordHash()
    {
        _playerRepository.CreatePlayer(_registration);

        PlayerCredentials credentials = _playerRepository.FindCredentials(Username);

        Assert.That(credentials.PasswordHash, Is.EqualTo(PasswordHash));
    }

    [Test]
    public void Test_FindCredentials_RegisteredEmail_ReturnsUsername()
    {
        _playerRepository.CreatePlayer(_registration);

        PlayerCredentials credentials = _playerRepository.FindCredentials(Email);

        Assert.That(credentials.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_FindCredentials_UnknownIdentifier_ReturnsEmptyCredentials()
    {
        PlayerCredentials credentials = _playerRepository.FindCredentials(UnknownIdentifier);

        Assert.That(credentials.IsEmpty, Is.True);
    }

    [Test]
    public void Test_FindCredentials_GuestUsername_ReturnsEmptyCredentials()
    {
        _playerRepository.CreateGuest(_guestUsername);

        PlayerCredentials credentials = _playerRepository.FindCredentials(GuestUsername);

        Assert.That(credentials.IsEmpty, Is.True);
    }

    [Test]
    public void Test_FindCredentialsByPlayerId_RegisteredPlayer_ReturnsStoredPasswordHash()
    {
        _playerRepository.CreatePlayer(_registration);

        PlayerCredentials credentials = _playerRepository.FindCredentialsByPlayerId(FindRegisteredPlayerId());

        Assert.That(credentials.PasswordHash, Is.EqualTo(PasswordHash));
    }

    [Test]
    public void Test_FindCredentialsByPlayerId_Guest_ReturnsEmptyCredentials()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        PlayerCredentials credentials = _playerRepository.FindCredentialsByPlayerId(guest.PlayerId);

        Assert.That(credentials.IsEmpty, Is.True);
    }

    [Test]
    public void Test_CreateGuest_FreeUsername_ReturnsGuestIdentity()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        Assert.That(guest.IsGuest, Is.True);
    }

    [Test]
    public void Test_CreateGuest_FreeUsername_ReturnsUsername()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        Assert.That(guest.Username, Is.EqualTo(GuestUsername));
    }

    [Test]
    public void Test_CreateGuest_FreeUsername_DoesNotCreateProfile()
    {
        _playerRepository.CreateGuest(_guestUsername);

        int profileCount = _databaseExecutor.Execute(CountProfilesByUsername, GuestUsername);

        Assert.That(profileCount, Is.EqualTo(NoProfiles));
    }

    [Test]
    public void Test_CreateGuest_UsernameTaken_ReturnsEmptyIdentity()
    {
        _playerRepository.CreatePlayer(_registration);
        _guestUsername = Username;

        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        Assert.That(guest.IsEmpty, Is.True);
    }

    [TestCase(EmptyText)]
    [TestCase(WhitespaceText)]
    [TestCase(null)]
    public void Test_CreateGuest_BlankUsername_ThrowsArgumentException(string blankUsername)
    {
        _guestUsername = blankUsername;

        Assert.Throws<ArgumentException>(CreateArrangedGuest);
    }

    [Test]
    public void Test_IsRegistrationTaken_UsedUsername_ReturnsTrue()
    {
        _playerRepository.CreatePlayer(_registration);

        bool isTaken = _playerRepository.IsRegistrationTaken(Username, OtherEmail);

        Assert.That(isTaken, Is.True);
    }

    [Test]
    public void Test_IsRegistrationTaken_UsedEmail_ReturnsTrue()
    {
        _playerRepository.CreatePlayer(_registration);

        bool isTaken = _playerRepository.IsRegistrationTaken(OtherUsername, Email);

        Assert.That(isTaken, Is.True);
    }

    [Test]
    public void Test_IsRegistrationTaken_FreeUsernameAndEmail_ReturnsFalse()
    {
        _playerRepository.CreatePlayer(_registration);

        bool isTaken = _playerRepository.IsRegistrationTaken(OtherUsername, OtherEmail);

        Assert.That(isTaken, Is.False);
    }

    [Test]
    public void Test_UpdatePasswordHash_RegisteredPlayer_ReturnsTrue()
    {
        _playerRepository.CreatePlayer(_registration);

        bool isUpdated = _playerRepository.UpdatePasswordHash(CreateNewCredentials(FindRegisteredPlayerId()));

        Assert.That(isUpdated, Is.True);
    }

    [Test]
    public void Test_UpdatePasswordHash_RegisteredPlayer_StoresNewPasswordHash()
    {
        _playerRepository.CreatePlayer(_registration);
        _playerRepository.UpdatePasswordHash(CreateNewCredentials(FindRegisteredPlayerId()));

        string storedPasswordHash = _playerRepository.FindCredentials(Username).PasswordHash;

        Assert.That(storedPasswordHash, Is.EqualTo(NewPasswordHash));
    }

    [Test]
    public void Test_UpdatePasswordHash_GuestPlayer_ReturnsFalse()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        bool isUpdated = _playerRepository.UpdatePasswordHash(CreateNewCredentials(guest.PlayerId));

        Assert.That(isUpdated, Is.False);
    }

    [Test]
    public void Test_UpdatePasswordHash_UnknownPlayer_ReturnsFalse()
    {
        bool isUpdated = _playerRepository.UpdatePasswordHash(CreateNewCredentials(UnknownPlayerId));

        Assert.That(isUpdated, Is.False);
    }

    [Test]
    public void Test_FindActivePlayer_RegisteredPlayer_ReturnsUsername()
    {
        _playerRepository.CreatePlayer(_registration);

        PlayerIdentity player = _playerRepository.FindActivePlayer(FindRegisteredPlayerId());

        Assert.That(player.Username, Is.EqualTo(Username));
    }

    [Test]
    public void Test_FindActivePlayer_DeletedPlayer_ReturnsEmptyIdentity()
    {
        _playerRepository.CreatePlayer(_registration);
        int playerId = FindRegisteredPlayerId();
        _playerRepository.DeactivatePlayer(playerId);

        PlayerIdentity player = _playerRepository.FindActivePlayer(playerId);

        Assert.That(player.IsEmpty, Is.True);
    }

    [Test]
    public void Test_FindActivePlayer_UnknownPlayer_ReturnsEmptyIdentity()
    {
        PlayerIdentity player = _playerRepository.FindActivePlayer(UnknownPlayerId);

        Assert.That(player.IsEmpty, Is.True);
    }

    [Test]
    public void Test_FindActivePlayer_Guest_ReturnsGuestIdentity()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        PlayerIdentity player = _playerRepository.FindActivePlayer(guest.PlayerId);

        Assert.That(player.IsGuest, Is.True);
    }

    [Test]
    public void Test_DeactivatePlayer_RegisteredPlayer_ReturnsDeactivated()
    {
        _playerRepository.CreatePlayer(_registration);

        AccountDeactivation deactivation = _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        Assert.That(deactivation.IsDeactivated, Is.True);
    }

    [Test]
    public void Test_DeactivatePlayer_RegisteredPlayer_HidesCredentials()
    {
        _playerRepository.CreatePlayer(_registration);
        _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        PlayerCredentials credentials = _playerRepository.FindCredentials(Email);

        Assert.That(credentials.IsEmpty, Is.True);
    }

    [Test]
    public void Test_DeactivatePlayer_RegisteredPlayer_FreesUsernameAndEmail()
    {
        _playerRepository.CreatePlayer(_registration);
        _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        bool isRegistered = _playerRepository.CreatePlayer(_registration);

        Assert.That(isRegistered, Is.True);
    }

    [Test]
    public void Test_DeactivatePlayer_RegisteredPlayer_KeepsPlayerRow()
    {
        _playerRepository.CreatePlayer(_registration);
        _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        int profileCount = _databaseExecutor.Execute(CountProfilesByUsername, Username);

        Assert.That(profileCount, Is.EqualTo(ExpectedProfileCount));
    }

    [Test]
    public void Test_DeactivatePlayer_WithFriend_ReturnsFriendId()
    {
        int friendPlayerId = CreateAcceptedFriendship();

        AccountDeactivation deactivation = _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        Assert.That(deactivation.RelatedPlayerIds, Is.EquivalentTo(new[] { friendPlayerId }));
    }

    [Test]
    public void Test_DeactivatePlayer_WithFriend_RemovesFriendship()
    {
        int friendPlayerId = CreateAcceptedFriendship();
        _playerRepository.DeactivatePlayer(FindRegisteredPlayerId());

        IReadOnlyList<PlayerIdentity> friends = _friendshipRepository.GetFriends(friendPlayerId);

        Assert.That(friends, Is.Empty);
    }

    [Test]
    public void Test_DeactivatePlayer_DeactivatedPlayer_ReturnsEmptyDeactivation()
    {
        _playerRepository.CreatePlayer(_registration);
        int playerId = FindRegisteredPlayerId();
        _playerRepository.DeactivatePlayer(playerId);

        AccountDeactivation deactivation = _playerRepository.DeactivatePlayer(playerId);

        Assert.That(deactivation.IsDeactivated, Is.False);
    }

    [Test]
    public void Test_DeactivatePlayer_GuestPlayer_ReturnsEmptyDeactivation()
    {
        PlayerIdentity guest = _playerRepository.CreateGuest(_guestUsername);

        AccountDeactivation deactivation = _playerRepository.DeactivatePlayer(guest.PlayerId);

        Assert.That(deactivation.IsDeactivated, Is.False);
    }

    [Test]
    public void Test_DeactivatePlayer_UnknownPlayer_ReturnsEmptyDeactivation()
    {
        AccountDeactivation deactivation = _playerRepository.DeactivatePlayer(UnknownPlayerId);

        Assert.That(deactivation.IsDeactivated, Is.False);
    }

    [Test]
    public void Test_UpdatePasswordHash_NullCredentials_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(UpdateNullPasswordHash);
    }

    private static PlayerCredentials CreateNewCredentials(int playerId)
    {
        PlayerCredentials credentials = new PlayerCredentials(playerId, Username, Email, NewPasswordHash);
        return credentials;
    }

    private static int CountProfilesByUsername(DominoGameDBEntities context, string username)
    {
        int profileCount = context.PlayerProfiles.Count(profile => profile.Player.Username == username);
        return profileCount;
    }

    private int CreateAcceptedFriendship()
    {
        _playerRepository.CreatePlayer(_registration);
        _playerRepository.CreatePlayer(new PlayerRegistration(OtherUsername, OtherEmail, PasswordHash));
        int playerId = FindRegisteredPlayerId();
        int friendPlayerId = _playerRepository.FindCredentials(OtherUsername).PlayerId;

        _friendshipRepository.CreateRequest(playerId, friendPlayerId);
        int requestId = _friendshipRepository.GetPendingRequests(friendPlayerId)[CollectionIndex.First].RequestId;
        _friendshipRepository.AcceptRequest(requestId, friendPlayerId);

        return friendPlayerId;
    }

    private int FindRegisteredPlayerId()
    {
        int playerId = _playerRepository.FindCredentials(Username).PlayerId;
        return playerId;
    }

    private void UpdateNullPasswordHash()
    {
        _playerRepository.UpdatePasswordHash(null);
    }

    private void CreatePlayerRepository()
    {
        _playerRepository = new PlayerRepository(_databaseExecutor, _clock);
    }

    private void CreateArrangedPlayer()
    {
        _playerRepository.CreatePlayer(_registration);
    }

    private void CreateArrangedGuest()
    {
        _playerRepository.CreateGuest(_guestUsername);
    }
}

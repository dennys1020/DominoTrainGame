using System;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Errors;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.UseCases;

namespace DominoTrainGame.Server.Application.Tests.Unit.UseCases;

[TestFixture]
public sealed class AccountDeletionTests
{
    private const int PlayerId = 7;
    private const int FriendPlayerId = 8;
    private const int RequesterPlayerId = 9;
    private const int ExpectedCallCount = 1;
    private const string Username = "samuel";
    private const string ValidPassword = "Secret123";
    private const string WrongPassword = "Wrong123";
    private const string EmptyPassword = "";
    private const string InvalidPasswordMessage = "The password is empty.";
    private const string DatabaseErrorMessage = "The database is unavailable.";

    private IPlayerRepository _playerRepository;
    private ILogin _login;
    private ISocialNotifier _socialNotifier;
    private AccountDeletion _accountDeletion;
    private PlayerIdentity _player;
    private string _password;

    [SetUp]
    public void SetUp()
    {
        _playerRepository = Substitute.For<IPlayerRepository>();
        _login = Substitute.For<ILogin>();
        _socialNotifier = Substitute.For<ISocialNotifier>();
        _player = new PlayerIdentity(PlayerId, Username);
        _password = ValidPassword;

        _login.VerifyPassword(_player, ValidPassword).Returns(true);
        _playerRepository.DeactivatePlayer(PlayerId)
            .Returns(new AccountDeactivation(new[] { FriendPlayerId, RequesterPlayerId }));

        CreateAccountDeletion();
    }

    [Test]
    public void Test_Constructor_NullPlayerRepository_ThrowsArgumentNullException()
    {
        _playerRepository = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletion);
    }

    [Test]
    public void Test_Constructor_NullLogin_ThrowsArgumentNullException()
    {
        _login = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletion);
    }

    [Test]
    public void Test_Constructor_NullSocialNotifier_ThrowsArgumentNullException()
    {
        _socialNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletion);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_ReturnsTrue()
    {
        bool isDeleted = _accountDeletion.DeleteAccount(_player, _password);

        Assert.That(isDeleted, Is.True);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_NotifiesFriend()
    {
        _accountDeletion.DeleteAccount(_player, _password);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(FriendPlayerId);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_NotifiesPlayerWithPendingRequest()
    {
        _accountDeletion.DeleteAccount(_player, _password);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(RequesterPlayerId);
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_ReturnsFalse()
    {
        _password = WrongPassword;

        bool isDeleted = _accountDeletion.DeleteAccount(_player, _password);

        Assert.That(isDeleted, Is.False);
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_KeepsAccount()
    {
        _password = WrongPassword;

        _accountDeletion.DeleteAccount(_player, _password);

        _playerRepository.DidNotReceive().DeactivatePlayer(Arg.Any<int>());
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_NotifiesNobody()
    {
        _password = WrongPassword;

        _accountDeletion.DeleteAccount(_player, _password);

        _socialNotifier.DidNotReceive().NotifyFriendsChanged(Arg.Any<int>());
    }

    [Test]
    public void Test_DeleteAccount_AccountAlreadyDeleted_ReturnsFalse()
    {
        _playerRepository.DeactivatePlayer(PlayerId).Returns(AccountDeactivation.Empty);

        bool isDeleted = _accountDeletion.DeleteAccount(_player, _password);

        Assert.That(isDeleted, Is.False);
    }

    [Test]
    public void Test_DeleteAccount_NullPlayer_ThrowsArgumentNullException()
    {
        _player = null;

        Assert.Throws<ArgumentNullException>(DeleteArrangedAccount);
    }

    [Test]
    public void Test_DeleteAccount_EmptyPassword_ThrowsArgumentException()
    {
        _password = EmptyPassword;
        _login.VerifyPassword(_player, EmptyPassword)
            .Throws(new ArgumentException(InvalidPasswordMessage));

        Assert.Throws<ArgumentException>(DeleteArrangedAccount);
    }

    [Test]
    public void Test_DeleteAccount_DatabaseUnavailable_ThrowsDatabaseUnavailableException()
    {
        _playerRepository.DeactivatePlayer(PlayerId)
            .Throws(new DatabaseUnavailableException(DatabaseErrorMessage));

        Assert.Throws<DatabaseUnavailableException>(DeleteArrangedAccount);
    }

    private void CreateAccountDeletion()
    {
        _accountDeletion = new AccountDeletion(_playerRepository, _login, _socialNotifier);
    }

    private void DeleteArrangedAccount()
    {
        _accountDeletion.DeleteAccount(_player, _password);
    }
}

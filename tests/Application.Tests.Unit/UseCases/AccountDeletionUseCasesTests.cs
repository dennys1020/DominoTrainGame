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
public sealed class AccountDeletionUseCasesTests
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
    private ILoginUseCases _loginUseCases;
    private ISocialNotifier _socialNotifier;
    private AccountDeletionUseCases _accountDeletionUseCases;
    private PlayerIdentity _player;
    private string _password;

    [SetUp]
    public void SetUp()
    {
        _playerRepository = Substitute.For<IPlayerRepository>();
        _loginUseCases = Substitute.For<ILoginUseCases>();
        _socialNotifier = Substitute.For<ISocialNotifier>();
        _player = new PlayerIdentity(PlayerId, Username);
        _password = ValidPassword;

        _loginUseCases.VerifyPassword(_player, ValidPassword).Returns(true);
        _playerRepository.DeactivatePlayer(PlayerId)
            .Returns(new AccountDeactivation(new[] { FriendPlayerId, RequesterPlayerId }));

        CreateAccountDeletionUseCases();
    }

    [Test]
    public void Test_Constructor_NullPlayerRepository_ThrowsArgumentNullException()
    {
        _playerRepository = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletionUseCases);
    }

    [Test]
    public void Test_Constructor_NullLoginUseCases_ThrowsArgumentNullException()
    {
        _loginUseCases = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletionUseCases);
    }

    [Test]
    public void Test_Constructor_NullSocialNotifier_ThrowsArgumentNullException()
    {
        _socialNotifier = null;

        Assert.Throws<ArgumentNullException>(CreateAccountDeletionUseCases);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_ReturnsTrue()
    {
        bool isDeleted = _accountDeletionUseCases.DeleteAccount(_player, _password);

        Assert.That(isDeleted, Is.True);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_NotifiesFriend()
    {
        _accountDeletionUseCases.DeleteAccount(_player, _password);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(FriendPlayerId);
    }

    [Test]
    public void Test_DeleteAccount_CorrectPassword_NotifiesPlayerWithPendingRequest()
    {
        _accountDeletionUseCases.DeleteAccount(_player, _password);

        _socialNotifier.Received(ExpectedCallCount).NotifyFriendsChanged(RequesterPlayerId);
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_ReturnsFalse()
    {
        _password = WrongPassword;

        bool isDeleted = _accountDeletionUseCases.DeleteAccount(_player, _password);

        Assert.That(isDeleted, Is.False);
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_KeepsAccount()
    {
        _password = WrongPassword;

        _accountDeletionUseCases.DeleteAccount(_player, _password);

        _playerRepository.DidNotReceive().DeactivatePlayer(Arg.Any<int>());
    }

    [Test]
    public void Test_DeleteAccount_WrongPassword_NotifiesNobody()
    {
        _password = WrongPassword;

        _accountDeletionUseCases.DeleteAccount(_player, _password);

        _socialNotifier.DidNotReceive().NotifyFriendsChanged(Arg.Any<int>());
    }

    [Test]
    public void Test_DeleteAccount_AccountAlreadyDeleted_ReturnsFalse()
    {
        _playerRepository.DeactivatePlayer(PlayerId).Returns(AccountDeactivation.Empty);

        bool isDeleted = _accountDeletionUseCases.DeleteAccount(_player, _password);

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
        _loginUseCases.VerifyPassword(_player, EmptyPassword)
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

    private void CreateAccountDeletionUseCases()
    {
        _accountDeletionUseCases = new AccountDeletionUseCases(_playerRepository, _loginUseCases, _socialNotifier);
    }

    private void DeleteArrangedAccount()
    {
        _accountDeletionUseCases.DeleteAccount(_player, _password);
    }
}

using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class AccountDeletionUseCases : IAccountDeletionUseCases
{
    private static readonly ITraceLog _logger;

    private readonly IPlayerRepository _playerRepository;
    private readonly ILoginUseCases _loginUseCases;
    private readonly ISocialNotifier _socialNotifier;

    static AccountDeletionUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(AccountDeletionUseCases));
    }

    public AccountDeletionUseCases(
        IPlayerRepository playerRepository,
        ILoginUseCases loginUseCases,
        ISocialNotifier socialNotifier)
    {
        _playerRepository = ArgumentGuard.NotNull(playerRepository, nameof(playerRepository), _logger);
        _loginUseCases = ArgumentGuard.NotNull(loginUseCases, nameof(loginUseCases), _logger);
        _socialNotifier = ArgumentGuard.NotNull(socialNotifier, nameof(socialNotifier), _logger);
    }

    public bool DeleteAccount(PlayerIdentity player, string password)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);

        bool isPasswordCorrect = _loginUseCases.VerifyPassword(player, password);
        AccountDeactivation deactivation = isPasswordCorrect
            ? _playerRepository.DeactivatePlayer(player.PlayerId)
            : AccountDeactivation.Empty;

        foreach (int relatedPlayerId in deactivation.RelatedPlayerIds)
        {
            _socialNotifier.NotifyFriendsChanged(relatedPlayerId);
        }

        LogAccountDeletion(deactivation, player.PlayerId);
        return deactivation.IsDeactivated;
    }

    private static void LogAccountDeletion(AccountDeactivation deactivation, int playerId)
    {
        if (deactivation.IsDeactivated)
        {
            _logger.InfoFormat(
                "A player deleted the account. PlayerId: {0}. NotifiedPlayers: {1}.",
                playerId,
                deactivation.RelatedPlayerIds.Count);
        }
        else
        {
            _logger.InfoFormat(
                "An account deletion was rejected because the password is incorrect or the account is inactive. " +
                "PlayerId: {0}.",
                playerId);
        }
    }
}

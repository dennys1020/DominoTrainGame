using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.UseCases.Validation;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class LoginUseCases : ILoginUseCases
{
    private const int MinimumLoginPasswordLength = 1;

    private static readonly ITraceLog _logger;

    private readonly IPlayerRepository _playerRepository;
    private readonly IPasswordHasher _passwordHasher;

    static LoginUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(LoginUseCases));
    }

    public LoginUseCases(IPlayerRepository playerRepository, IPasswordHasher passwordHasher)
    {
        _playerRepository = ArgumentGuard.NotNull(playerRepository, nameof(playerRepository), _logger);
        _passwordHasher = ArgumentGuard.NotNull(passwordHasher, nameof(passwordHasher), _logger);
    }

    public PlayerIdentity LogIn(string identifier, string password)
    {
        string normalizedIdentifier = InputText.Normalize(identifier);

        ValidateIdentifier(normalizedIdentifier);
        PlayerInputValidator.ValidatePassword(password, MinimumLoginPasswordLength);

        PlayerIdentity player = VerifyCredentials(normalizedIdentifier, password);
        return player;
    }

    public bool VerifyPassword(PlayerIdentity player, string password)
    {
        ArgumentGuard.ThrowIfNull(player, nameof(player), _logger);
        PlayerInputValidator.ValidatePassword(password, MinimumLoginPasswordLength);

        PlayerCredentials credentials = _playerRepository.FindCredentials(player.Username);
        bool isPasswordCorrect = credentials.PlayerId == player.PlayerId && IsPasswordCorrect(credentials, password);

        return isPasswordCorrect;
    }

    private static void ValidateIdentifier(string identifier)
    {
        bool isIdentifierValid = !string.IsNullOrWhiteSpace(identifier)
            && !GameRules.IsEmailTooLong(identifier);

        if (!isIdentifierValid)
        {
            _logger.Warn("A login identifier that is empty or too long was rejected.");
            throw new ArgumentException(
                "The identifier is empty or exceeds the maximum allowed length.",
                nameof(identifier));
        }
    }

    private PlayerIdentity VerifyCredentials(string identifier, string password)
    {
        PlayerCredentials credentials = _playerRepository.FindCredentials(identifier);
        bool isAuthenticated = IsPasswordCorrect(credentials, password);

        LogLoginAttempt(isAuthenticated, credentials);

        PlayerIdentity player = isAuthenticated
            ? new PlayerIdentity(credentials.PlayerId, credentials.Username)
            : PlayerIdentity.Empty;
        return player;
    }

    private bool IsPasswordCorrect(PlayerCredentials credentials, string password)
    {
        bool isPasswordCorrect = !credentials.IsEmpty && _passwordHasher.Verify(credentials.PasswordHash, password);
        return isPasswordCorrect;
    }

    private static void LogLoginAttempt(bool isAuthenticated, PlayerCredentials credentials)
    {
        if (isAuthenticated)
        {
            _logger.InfoFormat("A player logged in. PlayerId: {0}.", credentials.PlayerId);
        }
        else
        {
            _logger.Info("A login attempt was rejected because the credentials are invalid.");
        }
    }
}

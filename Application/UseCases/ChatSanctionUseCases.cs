using System;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Results;
using DominoTrainGame.Server.Application.State;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;
using DominoTrainGame.Shared.Time;

namespace DominoTrainGame.Server.Application.UseCases;

public sealed class ChatSanctionUseCases : IChatSanctionUseCases
{
    private const int NoRemainingSeconds = 0;
    private const int OnePreviousSanction = 1;
    private const int FirstChatMuteMinutes = 2;
    private const int OffensiveMessagesForWarning = 5;
    private const int OffensiveMessagesForSanction = 7;
    private const int SecondChatMuteMinutes = 15;
    private const int GameBanMinutes = 30;

    private static readonly ITraceLog _logger;

    private readonly ISanctionRepository _sanctionRepository;
    private readonly ChatInfractionRegistry _infractionRegistry;
    private readonly IClock _clock;

    static ChatSanctionUseCases()
    {
        _logger = TraceLogManager.GetLogger(typeof(ChatSanctionUseCases));
    }

    public ChatSanctionUseCases(
        ISanctionRepository sanctionRepository,
        ChatInfractionRegistry infractionRegistry,
        IClock clock)
    {
        _sanctionRepository = ArgumentGuard.NotNull(sanctionRepository, nameof(sanctionRepository), _logger);
        _infractionRegistry = ArgumentGuard.NotNull(infractionRegistry, nameof(infractionRegistry), _logger);
        _clock = ArgumentGuard.NotNull(clock, nameof(clock), _logger);
    }

    public bool CanChat(int playerId)
    {
        PlayerSanction sanction = _sanctionRepository.FindActiveSanction(playerId, _clock.UtcNow);
        bool canChat = sanction.IsEmpty;

        return canChat;
    }

    public ChatInfractionStatus RegisterInfraction(int playerId)
    {
        int infractionCount = _infractionRegistry.Add(playerId);
        ChatInfractionStatus chatInfractionStatus = ChatInfractionStatus.Success;

        if (infractionCount >= OffensiveMessagesForSanction)
        {
            chatInfractionStatus = ApplySanction(playerId);
        }
        else if (infractionCount >= OffensiveMessagesForWarning)
        {
            chatInfractionStatus = ChatInfractionStatus.Warned;
        }

        _logger.WarnFormat(
            "A chat infraction was registered. PlayerId: {0}. Count: {1}. Status: {2}.",
            playerId,
            infractionCount,
            chatInfractionStatus);
        return chatInfractionStatus;
    }

    public bool IsBannedFromPlaying(int playerId)
    {
        PlayerSanction sanction = _sanctionRepository.FindActiveSanction(playerId, _clock.UtcNow);
        bool isBanned = !sanction.IsEmpty && sanction.Type == SanctionType.GameBan;
        return isBanned;
    }

    public int FindRemainingSanctionSeconds(int playerId)
    {
        DateTime currentTime = _clock.UtcNow;
        PlayerSanction sanction = _sanctionRepository.FindActiveSanction(playerId, currentTime);
        int remainingSeconds = sanction.IsEmpty
            ? NoRemainingSeconds
            : ToRemainingSeconds(sanction.ExpiresAt - currentTime);

        return remainingSeconds;
    }

    private static PlayerSanction CreateSanction(int previousSanctions, DateTime startedAt)
    {
        PlayerSanction sanction;

        if (previousSanctions < OnePreviousSanction)
        {
            sanction = new PlayerSanction(SanctionType.ChatMute, startedAt.AddMinutes(FirstChatMuteMinutes));
        }
        else if (previousSanctions == OnePreviousSanction)
        {
            sanction = new PlayerSanction(SanctionType.ChatMute, startedAt.AddMinutes(SecondChatMuteMinutes));
        }
        else
        {
            sanction = new PlayerSanction(SanctionType.GameBan, startedAt.AddMinutes(GameBanMinutes));
        }

        return sanction;
    }

    private static int ToRemainingSeconds(TimeSpan remainingTime)
    {
        double roundedSeconds = Math.Ceiling(remainingTime.TotalSeconds);
        bool isPermanent = roundedSeconds >= GameRules.PermanentSanctionSeconds;
        int remainingSeconds = isPermanent ? GameRules.PermanentSanctionSeconds : (int)roundedSeconds;
        return remainingSeconds;
    }

    private ChatInfractionStatus ApplySanction(int playerId)
    {
        DateTime startedAt = _clock.UtcNow;
        int previousSanctions = _sanctionRepository.CountSanctions(playerId);
        PlayerSanction sanction = CreateSanction(previousSanctions, startedAt);

        _sanctionRepository.AddSanction(new SanctionRecord(playerId, sanction, startedAt));
        _infractionRegistry.Reset(playerId);
        _logger.WarnFormat(
            "A player was sanctioned for offensive chat messages. PlayerId: {0}. Type: {1}.",
            playerId,
            sanction.Type);

        ChatInfractionStatus chatInfractionStatus = sanction.Type == SanctionType.GameBan
            ? ChatInfractionStatus.GameBanned
            : ChatInfractionStatus.ChatBlocked;
        return chatInfractionStatus;
    }
}

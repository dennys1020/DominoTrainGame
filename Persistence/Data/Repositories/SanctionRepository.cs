using System;
using System.Collections.Generic;
using System.Linq;
using log4net;
using DominoTrainGame.Server.Application.Domain;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Persistence.Data.Repositories;

public sealed class SanctionRepository : ISanctionRepository
{
    private const string ChatMuteBanType = "ChatMute";
    private const string GameBanType = "GameBan";
    private const string ChatMuteReason = "Repeated offensive language in the lobby chat.";
    private const string GameBanReason = "Repeated chat sanctions for offensive language.";

    private static readonly ILog _logger;

    private readonly DatabaseExecutor _databaseExecutor;

    static SanctionRepository()
    {
        _logger = LogManager.GetLogger(typeof(SanctionRepository));
    }

    public SanctionRepository(DatabaseExecutor databaseExecutor)
    {
        _databaseExecutor = ArgumentGuard.NotNull(databaseExecutor, nameof(databaseExecutor), _logger);
    }

    public PlayerSanction FindActiveSanction(int playerId, DateTime now)
    {
        List<Ban> activeBans = _databaseExecutor.Execute(context => FindActiveBans(context, playerId, now));
        PlayerSanction sanction = activeBans.Any() ? ToSanction(activeBans) : PlayerSanction.Empty;

        return sanction;
    }

    public int CountSanctions(int playerId)
    {
        int sanctionCount = _databaseExecutor.Execute(context => CountChatSanctions(context, playerId));
        return sanctionCount;
    }

    public bool AddSanction(SanctionRecord sanctionRecord)
    {
        ArgumentGuard.ThrowIfNull(sanctionRecord, nameof(sanctionRecord), _logger);

        bool wasSaved = _databaseExecutor.Execute(context => InsertBan(context, sanctionRecord));
        return wasSaved;
    }

    private static List<Ban> FindActiveBans(DominoGameDBEntities context, int playerId, DateTime now)
    {
        List<Ban> activeBans = context.Bans
            .Where(ban => ban.PlayerId == playerId)
            .Where(ban => ban.ExpiresAt == null || ban.ExpiresAt > now)
            .ToList();
        return activeBans;
    }

    private static int CountChatSanctions(DominoGameDBEntities context, int playerId)
    {
        int sanctionCount = context.Bans
            .Where(ban => ban.PlayerId == playerId)
            .Count(ban => ban.BanType == ChatMuteBanType || ban.BanType == GameBanType);
        return sanctionCount;
    }

    private static bool InsertBan(DominoGameDBEntities context, SanctionRecord sanctionRecord)
    {
        string banType = ToBanType(sanctionRecord.Sanction.Type);
        Ban ban = new Ban
        {
            PlayerId = sanctionRecord.PlayerId,
            Reason = ToReason(banType),
            BanType = banType,
            StartedAt = sanctionRecord.StartedAt,
            ExpiresAt = sanctionRecord.Sanction.ExpiresAt
        };

        context.Bans.Add(ban);
        bool wasSaved = ContextChanges.Save(context);
        return wasSaved;
    }

    private static string ToBanType(SanctionType sanctionType)
    {
        string banType = sanctionType == SanctionType.GameBan ? GameBanType : ChatMuteBanType;
        return banType;
    }

    private static string ToReason(string banType)
    {
        string reason = banType == GameBanType ? GameBanReason : ChatMuteReason;
        return reason;
    }

    private static PlayerSanction ToSanction(List<Ban> activeBans)
    {
        DateTime expiresAt = DateTime.MinValue;
        SanctionType sanctionType = SanctionType.ChatMute;

        foreach (Ban activeBan in activeBans)
        {
            DateTime banExpiresAt = activeBan.ExpiresAt ?? DateTime.MaxValue;
            expiresAt = banExpiresAt > expiresAt ? banExpiresAt : expiresAt;
            sanctionType = activeBan.BanType == GameBanType ? SanctionType.GameBan : sanctionType;
        }

        PlayerSanction sanction = new PlayerSanction(sanctionType, expiresAt);
        return sanction;
    }
}

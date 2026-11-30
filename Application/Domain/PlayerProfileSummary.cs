using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class PlayerProfileSummary
{
    static PlayerProfileSummary()
    {
        Empty = new PlayerProfileSummary(PlayerIdentity.Empty, ProfileDetails.Empty, SocialLinks.Empty);
    }

    public PlayerProfileSummary(PlayerIdentity player, ProfileDetails details, SocialLinks socialLinks)
    {
        Player = ArgumentGuard.NotNull(player, nameof(player));
        Details = ArgumentGuard.NotNull(details, nameof(details));
        SocialLinks = ArgumentGuard.NotNull(socialLinks, nameof(socialLinks));
    }

    public static PlayerProfileSummary Empty { get; }

    public PlayerIdentity Player { get; }

    public ProfileDetails Details { get; }

    public SocialLinks SocialLinks { get; }

    public bool IsEmpty => ReferenceEquals(this, Empty);
}

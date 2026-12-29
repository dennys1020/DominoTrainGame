using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class Tile
{
    public const int MinimumPips = 0;
    public const int EmptyPips = -1;

    private static readonly ITraceLog _logger;

    static Tile()
    {
        _logger = TraceLogManager.GetLogger(typeof(Tile));
        Empty = new Tile(EmptyPips, EmptyPips);
    }

    public Tile(int leftPips, int rightPips)
    {
        LeftPips = leftPips;
        RightPips = rightPips;
    }

    public static Tile Empty { get; }

    public int LeftPips { get; }

    public int RightPips { get; }

    public bool IsDouble => LeftPips == RightPips;

    public int PipCount => LeftPips + RightPips;

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public bool HasPips(int pips)
    {
        bool hasPips = LeftPips == pips || RightPips == pips;
        return hasPips;
    }

    public int GetOppositePips(int pips)
    {
        int oppositePips = LeftPips == pips ? RightPips : LeftPips;
        return oppositePips;
    }

    public bool IsSameTile(Tile otherTile)
    {
        ArgumentGuard.ThrowIfNull(otherTile, nameof(otherTile), _logger);

        bool hasSameOrientation = LeftPips == otherTile.LeftPips && RightPips == otherTile.RightPips;
        bool hasInvertedOrientation = LeftPips == otherTile.RightPips && RightPips == otherTile.LeftPips;
        bool isSameTile = hasSameOrientation || hasInvertedOrientation;
        return isSameTile;
    }
}

using System.Collections.Generic;
using System.Linq;
using log4net.Ext.Trace;
using DominoTrainGame.Shared.Guards;
using DominoTrainGame.Shared.Rules;

namespace DominoTrainGame.Server.Application.Domain;

public sealed class Train
{
    private const int EmptyOwnerId = -1;
    private const bool IsOpenState = true;

    private static readonly ITraceLog _logger;

    private readonly List<Tile> _tiles = new List<Tile>();

    static Train()
    {
        _logger = TraceLogManager.GetLogger(typeof(Train));
        Empty = new Train(EmptyOwnerId, Tile.EmptyPips);
    }

    public Train(int ownerId, int enginePips)
    {
        OwnerId = ownerId;
        EndPips = enginePips;
        IsOpen = IsMexicanTrain;
    }

    public static Train Empty { get; }

    public int OwnerId { get; }

    public int EndPips { get; private set; }

    public bool IsOpen { get; private set; }

    public bool IsMexicanTrain => MatchRules.IsMexicanTrain(OwnerId);

    public bool HasOpenDouble => _tiles.Any() && _tiles.Last().IsDouble;

    public IReadOnlyList<Tile> Tiles => _tiles;

    public bool IsEmpty => ReferenceEquals(this, Empty);

    public bool CanAccept(Tile tile)
    {
        ArgumentGuard.ThrowIfNull(tile, nameof(tile), _logger);

        bool canAccept = tile.HasPips(EndPips);
        return canAccept;
    }

    public bool CanBePlayedBy(int playerId)
    {
        bool isOwner = OwnerId == playerId;
        bool canBePlayed = isOwner || IsOpen;
        return canBePlayed;
    }

    public void AddTile(Tile tile)
    {
        ArgumentGuard.ThrowIfInvalidState(!CanAccept(tile), "The tile does not match the end of the train.");

        Tile orientedTile = new Tile(EndPips, tile.GetOppositePips(EndPips));
        EndPips = orientedTile.RightPips;
        _tiles.Add(orientedTile);
    }

    public void Open()
    {
        IsOpen = IsOpenState;
    }

    public void Close()
    {
        IsOpen = !IsOpenState;
    }
}

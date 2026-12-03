using System.Text.RegularExpressions;
using DominoTrainGame.Shared.Common;

namespace DominoTrainGame.Shared.Rules;

public static class EmailRules
{
    private const string EmailPattern =
        @"^[A-Za-z0-9_%+\-]+(?:\.[A-Za-z0-9_%+\-]+)*@[A-Za-z0-9\-]+(?:\.[A-Za-z0-9\-]+)*\.[A-Za-z]{2,}$";

    private static readonly Regex _emailRegex;

    static EmailRules()
    {
        _emailRegex = InputText.CreateRegex(EmailPattern);
    }

    public static bool IsWellFormedEmail(string email)
    {
        bool isWellFormed = InputText.MatchesWithinTimeout(_emailRegex, email ?? string.Empty);
        return isWellFormed;
    }
}

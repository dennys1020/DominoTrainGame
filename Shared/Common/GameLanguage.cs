using System;

namespace DominoTrainGame.Shared.Common;

public static class GameLanguage
{
    public const string EnglishCode = "en";
    public const string SpanishCultureName = "es-MX";
    public const string EnglishCultureName = "en-US";

    public static bool IsEnglish(string languageName)
    {
        bool isEnglish = InputText.Normalize(languageName).StartsWith(EnglishCode, StringComparison.OrdinalIgnoreCase);
        return isEnglish;
    }
}

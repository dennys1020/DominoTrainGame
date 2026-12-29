using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using log4net.Ext.Trace;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Shared.Common;
using DominoTrainGame.Shared.Guards;

namespace DominoTrainGame.Server.Application.Security;

public sealed class ChatMessageFilter : IChatMessageFilter
{
    private const char CensorCharacter = '#';
    private const char PrefixMarker = '*';
    private const int SingleRepetition = 1;
    private const int DoubleRepetition = 2;

    private static readonly ITraceLog _logger;

    private readonly HashSet<string> _forbiddenWords = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<string> _forbiddenPrefixes = new List<string>();

    static ChatMessageFilter()
    {
        _logger = TraceLogManager.GetLogger(typeof(ChatMessageFilter));
    }

    public ChatMessageFilter(IForbiddenWordSource forbiddenWordSource)
    {
        ArgumentGuard.ThrowIfNull(forbiddenWordSource, nameof(forbiddenWordSource), _logger);

        foreach (string forbiddenEntry in forbiddenWordSource.LoadEntries())
        {
            AddForbiddenEntry(forbiddenEntry);
        }
    }

    public string Filter(string text)
    {
        ArgumentGuard.ThrowIfNull(text, nameof(text), _logger);

        StringBuilder filteredText = new StringBuilder(text);

        foreach (ChatToken token in ChatTextNormalizer.Tokenize(text))
        {
            if (IsForbidden(token.Text))
            {
                CensorToken(filteredText, token);
            }
        }

        string censoredText = filteredText.ToString();
        return censoredText;
    }

    private static void CensorToken(StringBuilder text, ChatToken token)
    {
        int tokenEnd = token.Start + token.Text.Length;

        for (int characterIndex = token.Start; characterIndex < tokenEnd; characterIndex++)
        {
            text[characterIndex] = CensorCharacter;
        }
    }

    private void AddForbiddenEntry(string forbiddenEntry)
    {
        string trimmedEntry = forbiddenEntry.Trim();
        bool isPrefix = trimmedEntry.EndsWith(PrefixMarker.ToString(), StringComparison.Ordinal);
        string normalizedEntry = ChatTextNormalizer.Normalize(trimmedEntry);

        if (normalizedEntry.Length > InputText.EmptyLength)
        {
            if (isPrefix)
            {
                _forbiddenPrefixes.Add(normalizedEntry);
            }
            else
            {
                _forbiddenWords.Add(normalizedEntry);
            }
        }
    }

    private bool IsForbidden(string word)
    {
        string normalizedWord = ChatTextNormalizer.Normalize(word);
        string wordWithDoubleLetters = ChatTextNormalizer.LimitRepetitions(normalizedWord, DoubleRepetition);
        string wordWithSingleLetters = ChatTextNormalizer.LimitRepetitions(normalizedWord, SingleRepetition);

        bool isForbidden = MatchesForbiddenEntry(normalizedWord)
            || MatchesForbiddenEntry(wordWithDoubleLetters)
            || MatchesForbiddenEntry(wordWithSingleLetters);
        return isForbidden;
    }

    private bool MatchesForbiddenEntry(string normalizedWord)
    {
        bool matchesEntry = _forbiddenWords.Contains(normalizedWord)
            || _forbiddenPrefixes.Any(prefix => normalizedWord.StartsWith(prefix, StringComparison.Ordinal));
        return matchesEntry;
    }
}

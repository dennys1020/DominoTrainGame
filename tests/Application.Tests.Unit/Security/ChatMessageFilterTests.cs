using System;
using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using DominoTrainGame.Server.Application.Ports;
using DominoTrainGame.Server.Application.Security;

namespace DominoTrainGame.Server.Application.Tests.Unit.Security;

[TestFixture]
public sealed class ChatMessageFilterTests
{
    private const string ForbiddenWord = "prohibido";
    private const string ForbiddenPrefixEntry = "veto*";
    private const string DoubleLetterWord = "zorro";
    private const string SymbolWord = "basta";
    private const string JoinersOnlyEntry = "--";
    private const string CleanText = "hola a todos";
    private const string CensoredForbiddenWord = "#########";
    private const string UppercaseText = "PROHIBIDO";
    private const string AccentedText = "prohíbído";
    private const string LookAlikeText = "pr0h1b1d0";
    private const string RepeatedLettersText = "prohiiiiibido";
    private const string CensoredRepeatedLettersText = "#############";
    private const string StretchedDoubleLetterText = "zorrrrro";
    private const string CensoredStretchedDoubleLetterText = "########";
    private const string SymbolText = "b@$ta";
    private const string CensoredSymbolText = "#####";
    private const string JoinedText = "pro.hi-bi_do";
    private const string CensoredJoinedText = "############";
    private const string WrappedText = "*prohibido*";
    private const string CensoredWrappedText = "*#########*";
    private const string PrefixedText = "vetoes";
    private const string CensoredPrefixedText = "######";
    private const string SentenceText = "eso es prohibido!";
    private const string CensoredSentenceText = "eso es #########!";

    private IForbiddenWordSource _forbiddenWordSource;
    private ChatMessageFilter _chatMessageFilter;

    [SetUp]
    public void SetUp()
    {
        _forbiddenWordSource = Substitute.For<IForbiddenWordSource>();
        _forbiddenWordSource.LoadEntries().Returns(new List<string>
        {
            ForbiddenWord,
            ForbiddenPrefixEntry,
            DoubleLetterWord,
            SymbolWord,
            JoinersOnlyEntry
        });
        CreateChatMessageFilter();
    }

    [Test]
    public void Test_Constructor_NullForbiddenWordSource_ThrowsArgumentNullException()
    {
        _forbiddenWordSource = null;

        Assert.Throws<ArgumentNullException>(CreateChatMessageFilter);
    }

    [Test]
    public void Test_Filter_NullText_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(FilterNullText);
    }

    [Test]
    public void Test_Filter_CleanText_ReturnsSameText()
    {
        string filteredText = _chatMessageFilter.Filter(CleanText);

        Assert.That(filteredText, Is.EqualTo(CleanText));
    }

    [Test]
    public void Test_Filter_ForbiddenWord_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(ForbiddenWord);

        Assert.That(filteredText, Is.EqualTo(CensoredForbiddenWord));
    }

    [Test]
    public void Test_Filter_UppercaseForbiddenWord_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(UppercaseText);

        Assert.That(filteredText, Is.EqualTo(CensoredForbiddenWord));
    }

    [Test]
    public void Test_Filter_AccentedForbiddenWord_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(AccentedText);

        Assert.That(filteredText, Is.EqualTo(CensoredForbiddenWord));
    }

    [Test]
    public void Test_Filter_LookAlikeCharacters_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(LookAlikeText);

        Assert.That(filteredText, Is.EqualTo(CensoredForbiddenWord));
    }

    [Test]
    public void Test_Filter_SymbolLookAlikes_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(SymbolText);

        Assert.That(filteredText, Is.EqualTo(CensoredSymbolText));
    }

    [Test]
    public void Test_Filter_RepeatedLetters_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(RepeatedLettersText);

        Assert.That(filteredText, Is.EqualTo(CensoredRepeatedLettersText));
    }

    [Test]
    public void Test_Filter_StretchedDoubleLetters_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(StretchedDoubleLetterText);

        Assert.That(filteredText, Is.EqualTo(CensoredStretchedDoubleLetterText));
    }

    [Test]
    public void Test_Filter_WordSplitByJoiners_CensorsWholeWord()
    {
        string filteredText = _chatMessageFilter.Filter(JoinedText);

        Assert.That(filteredText, Is.EqualTo(CensoredJoinedText));
    }

    [Test]
    public void Test_Filter_WordWrappedByJoiners_KeepsOuterJoiners()
    {
        string filteredText = _chatMessageFilter.Filter(WrappedText);

        Assert.That(filteredText, Is.EqualTo(CensoredWrappedText));
    }

    [Test]
    public void Test_Filter_WordStartingWithForbiddenPrefix_CensorsWord()
    {
        string filteredText = _chatMessageFilter.Filter(PrefixedText);

        Assert.That(filteredText, Is.EqualTo(CensoredPrefixedText));
    }

    [Test]
    public void Test_Filter_ForbiddenWordInSentence_CensorsOnlyThatWord()
    {
        string filteredText = _chatMessageFilter.Filter(SentenceText);

        Assert.That(filteredText, Is.EqualTo(CensoredSentenceText));
    }

    private void FilterNullText()
    {
        _chatMessageFilter.Filter(null);
    }

    private void CreateChatMessageFilter()
    {
        _chatMessageFilter = new ChatMessageFilter(_forbiddenWordSource);
    }
}

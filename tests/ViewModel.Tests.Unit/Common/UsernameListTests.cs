using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Common;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class UsernameListTests
{
    private const string FirstUsername = "samuel";
    private const string SecondUsername = "denisse";
    private const string JoinedUsernames = "samuel, denisse";

    [Test]
    public void Test_Join_TwoUsernames_SeparatesWithComma()
    {
        string joinedUsernames = UsernameList.Join(new[] { FirstUsername, SecondUsername });

        Assert.That(joinedUsernames, Is.EqualTo(JoinedUsernames));
    }
}

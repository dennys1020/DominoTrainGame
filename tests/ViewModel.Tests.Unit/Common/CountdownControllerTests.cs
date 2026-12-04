using System.Threading.Tasks;
using NUnit.Framework;
using DominoTrainGame.Client.ViewModel.Common;

namespace DominoTrainGame.Client.ViewModel.Tests.Unit.Common;

[TestFixture]
public sealed class CountdownControllerTests
{
    private const int UnsetSeconds = -1;
    private const int NoSeconds = 0;
    private const int CountdownSeconds = 1;
    private const int CountdownWaitMilliseconds = 1500;
    private const int MinutesOnlySeconds = 75;
    private const int OverOneHourSeconds = 3725;
    private const string MinutesOnlyText = "1:15";
    private const string OverOneHourText = "1:02:05";

    private CountdownController _countdown;
    private int _lastRemainingSeconds;

    [SetUp]
    public void SetUp()
    {
        _countdown = new CountdownController();
        _lastRemainingSeconds = UnsetSeconds;
        _countdown.Ticked += HandleCountdownTicked;
    }

    [TearDown]
    public void TearDown()
    {
        _countdown.Ticked -= HandleCountdownTicked;
        _countdown.Stop();
    }

    [Test]
    public void Test_Restart_PositiveSeconds_TicksStartingSeconds()
    {
        _countdown.Restart(CountdownSeconds);

        Assert.That(_lastRemainingSeconds, Is.EqualTo(CountdownSeconds));
    }

    [Test]
    public void Test_Restart_NoSeconds_TicksNoSeconds()
    {
        _countdown.Restart(NoSeconds);

        Assert.That(_lastRemainingSeconds, Is.EqualTo(NoSeconds));
    }

    [Test]
    public async Task Test_Restart_AfterCountdownTime_TicksNoSeconds()
    {
        _countdown.Restart(CountdownSeconds);

        await Task.Delay(CountdownWaitMilliseconds);

        Assert.That(_lastRemainingSeconds, Is.EqualTo(NoSeconds));
    }

    [Test]
    public async Task Test_Stop_RunningCountdown_StopsTicking()
    {
        _countdown.Restart(CountdownSeconds);
        _countdown.Stop();

        await Task.Delay(CountdownWaitMilliseconds);

        Assert.That(_lastRemainingSeconds, Is.EqualTo(CountdownSeconds));
    }

    [Test]
    public void Test_FormatRemainingTime_LessThanOneHour_ShowsMinutesAndSeconds()
    {
        string formattedTime = CountdownController.FormatRemainingTime(MinutesOnlySeconds);

        Assert.That(formattedTime, Is.EqualTo(MinutesOnlyText));
    }

    [Test]
    public void Test_FormatRemainingTime_OneHourOrMore_ShowsHoursMinutesAndSeconds()
    {
        string formattedTime = CountdownController.FormatRemainingTime(OverOneHourSeconds);

        Assert.That(formattedTime, Is.EqualTo(OverOneHourText));
    }

    private void HandleCountdownTicked(object sender, CountdownTickedEventArgs eventArgs)
    {
        _lastRemainingSeconds = eventArgs.RemainingSeconds;
    }
}

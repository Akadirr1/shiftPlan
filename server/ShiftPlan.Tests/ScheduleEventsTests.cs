using Microsoft.Extensions.Logging.Abstractions;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Tests;

public sealed class ScheduleEventsTests
{
    private static readonly SchedulePublished SampleEvent = new(
        new DateOnly(2026, 12, 21),
        1,
        new DateTime(2026, 12, 20, 18, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task PublishAsync_TwoObservers_DeliversEventToBoth()
    {
        var firstObserver = new RecordingObserver();
        var secondObserver = new RecordingObserver();
        var scheduleEvents = new ScheduleEvents(
            [firstObserver, secondObserver],
            NullLogger<ScheduleEvents>.Instance);

        await scheduleEvents.PublishAsync(SampleEvent);

        Assert.Equal(SampleEvent, Assert.Single(firstObserver.ReceivedEvents));
        Assert.Equal(SampleEvent, Assert.Single(secondObserver.ReceivedEvents));
    }

    [Fact]
    public async Task PublishAsync_FirstObserverThrows_StillDeliversToSecondWithoutThrowing()
    {
        var failingObserver = new FailingObserver();
        var secondObserver = new RecordingObserver();
        var scheduleEvents = new ScheduleEvents(
            [failingObserver, secondObserver],
            NullLogger<ScheduleEvents>.Instance);

        await scheduleEvents.PublishAsync(SampleEvent);

        Assert.Equal(SampleEvent, Assert.Single(secondObserver.ReceivedEvents));
    }

    [Fact]
    public async Task PublishAsync_NoObservers_CompletesWithoutError()
    {
        var scheduleEvents = new ScheduleEvents(
            [],
            NullLogger<ScheduleEvents>.Instance);

        await scheduleEvents.PublishAsync(SampleEvent);
    }

    [Fact]
    public async Task PublishAsync_RequestCancelledAfterSave_StillDeliversEvent()
    {
        var observer = new RecordingObserver();
        var scheduleEvents = new ScheduleEvents([observer], NullLogger<ScheduleEvents>.Instance);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await scheduleEvents.PublishAsync(SampleEvent, cancellation.Token);

        Assert.Equal(SampleEvent, Assert.Single(observer.ReceivedEvents));
        Assert.False(observer.LastToken.IsCancellationRequested);
    }

    private sealed class RecordingObserver : IScheduleObserver
    {
        public List<ScheduleEvent> ReceivedEvents { get; } = [];
        public CancellationToken LastToken { get; private set; }

        public Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default)
        {
            ReceivedEvents.Add(scheduleEvent);
            LastToken = cancellationToken;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingObserver : IScheduleObserver
    {
        public Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Gözlemci hatası.");
    }
}

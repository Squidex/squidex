// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Logging;

namespace Squidex.Infrastructure.EventSourcing.Consume;

public class EventConsumerWorkerTests
{
    private readonly IEventConsumer consumer1 = A.Fake<IEventConsumer>();
    private readonly IEventConsumer consumer2 = A.Fake<IEventConsumer>();
    private readonly EventConsumerProcessor processor1 = A.Fake<EventConsumerProcessor>();
    private readonly EventConsumerProcessor processor2 = A.Fake<EventConsumerProcessor>();
    private readonly ILogger<EventConsumerWorker> log = A.Fake<ILogger<EventConsumerWorker>>();
    private readonly EventConsumerWorker sut;

    public EventConsumerWorkerTests()
    {
        var factory = new Func<IEventConsumer, EventConsumerProcessor>(consumer =>
        {
            return consumer == consumer1 ? processor1 : processor2;
        });

        A.CallTo(() => consumer1.Name).Returns("1");
        A.CallTo(() => consumer2.Name).Returns("2");

        sut = new EventConsumerWorker([consumer1, consumer2], factory, log);
    }

    [Fact]
    public async Task Should_stop_without_start()
    {
        await sut.StopAsync(default);
    }

    [Fact]
    public async Task Should_initialize_all_processors_on_initialize()
    {
        await sut.StartAsync(default);

        A.CallTo(() => processor1.InitializeAsync(default))
            .MustHaveHappenedOnceExactly();

        A.CallTo(() => processor2.InitializeAsync(default))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Should_activate_all_processors_on_initialize()
    {
        await sut.StartAsync(default);

        A.CallTo(() => processor1.ActivateAsync())
            .MustHaveHappened();

        A.CallTo(() => processor2.ActivateAsync())
            .MustHaveHappened();
    }

    [Fact]
    public async Task Shoud_start_correct_processor()
    {
        await sut.HandleAsync(new EventConsumerStart(consumer1.Name), default);

        A.CallTo(() => processor1.StartAsync())
            .MustHaveHappened();

        A.CallTo(() => processor2.StartAsync())
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Shoud_stop_correct_processor()
    {
        await sut.HandleAsync(new EventConsumerStart(consumer1.Name), default);

        A.CallTo(() => processor1.StartAsync())
            .MustHaveHappened();

        A.CallTo(() => processor2.StartAsync())
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Shoud_reset_correct_processor()
    {
        await sut.HandleAsync(new EventConsumerReset(consumer1.Name), default);

        A.CallTo(() => processor1.ResetAsync())
            .MustHaveHappened();

        A.CallTo(() => processor2.ResetAsync())
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task Should_handle_commands_for_other_processors_if_processor_hangs()
    {
        sut.CommandTimeout = TimeSpan.FromMilliseconds(100);

        A.CallTo(() => processor1.StopAsync())
            .Returns(new ValueTask(new TaskCompletionSource().Task));

        await sut.HandleAsync(new EventConsumerStop(consumer1.Name), default).WaitAsync(TimeSpan.FromSeconds(5));
        await sut.HandleAsync(new EventConsumerStart(consumer2.Name), default).WaitAsync(TimeSpan.FromSeconds(5));

        A.CallTo(() => processor2.StartAsync())
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_activate_other_processors_if_processor_hangs()
    {
        A.CallTo(() => processor1.ActivateAsync())
            .Returns(new ValueTask(new TaskCompletionSource().Task));

        await sut.StartAsync(default).WaitAsync(TimeSpan.FromSeconds(5));

        A.CallTo(() => processor2.ActivateAsync())
            .MustHaveHappened();
    }

    [Fact]
    public async Task Should_only_log_first_error_if_activation_fails_multiple_times()
    {
        var exception = new InvalidOperationException();

        SetupActivations(exception, exception, exception);

        await ActivateAsync(3);

        AssertLogged(exception, 1);
    }

    [Fact]
    public async Task Should_log_error_again_if_activation_succeeded_in_between()
    {
        var exception = new InvalidOperationException();

        SetupActivations(exception, null, exception);

        await ActivateAsync(3);

        AssertLogged(exception, 2);
    }

    private void SetupActivations(params Exception?[] exceptions)
    {
        A.CallTo(() => log.IsEnabled(LogLevel.Error))
            .Returns(true);

        A.CallTo(() => processor1.ActivateAsync())
            .ReturnsNextFromSequence(exceptions.Select(x => x == null ? default : ValueTask.FromException(x)).ToArray());
    }

    private async Task ActivateAsync(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await sut.StartAsync(default);
            await sut.StopAsync(default);
        }
    }

    private void AssertLogged(Exception exception, int count)
    {
        A.CallTo(log)
            .Where(x => x.Method.Name == nameof(ILogger.Log) && x.Arguments.Contains(exception))
            .MustHaveHappened(count, Times.Exactly);
    }
}

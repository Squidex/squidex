// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Squidex.Hosting;
using Squidex.Infrastructure.Timers;
using Squidex.Messaging;

namespace Squidex.Infrastructure.EventSourcing.Consume;

public sealed class EventConsumerWorker(
    IEnumerable<IEventConsumer> eventConsumers,
    Func<IEventConsumer, EventConsumerProcessor> factory,
    ILogger<EventConsumerWorker> log)
    : IMessageHandler<EventConsumerStart>, IMessageHandler<EventConsumerStop>, IMessageHandler<EventConsumerReset>, IBackgroundProcess
{
    private readonly Dictionary<string, Task> activations = [];
    private readonly ConcurrentDictionary<string, bool> activationsFailed = [];
    private readonly Dictionary<string, EventConsumerProcessor> processors = eventConsumers.ToDictionary(x => x.Name, factory);
    private CompletionTimer? timer;

    public TimeSpan CommandTimeout { get; set; } = TimeSpan.FromSeconds(10);

    public async Task StartAsync(
        CancellationToken ct)
    {
        foreach (var (_, processor) in processors)
        {
            await processor.InitializeAsync(ct);
        }

        ActivateAll();

        timer = new CompletionTimer(TimeSpan.FromSeconds(30), _ =>
        {
            ActivateAll();
            return Task.CompletedTask;
        });
    }

    public Task StopAsync(
        CancellationToken ct)
    {
        return timer?.StopAsync() ?? Task.CompletedTask;
    }

    public Task HandleAsync(EventConsumerStart message,
        CancellationToken ct)
    {
        return RunAsync(message.Name, x => x.StartAsync().AsTask(), ct);
    }

    public Task HandleAsync(EventConsumerStop message,
        CancellationToken ct)
    {
        return RunAsync(message.Name, x => x.StopAsync().AsTask(), ct);
    }

    public Task HandleAsync(EventConsumerReset message,
        CancellationToken ct)
    {
        return RunAsync(message.Name, x => x.ResetAsync(), ct);
    }

    private void ActivateAll()
    {
        // The timer runs one callback at a time, therefore we do not need to synchronize the activations.
        foreach (var (name, processor) in processors)
        {
            // A processor is locked while it handles a batch. Do not queue another activation behind a hanging consumer.
            if (activations.TryGetValue(name, out var previous) && !previous.IsCompleted)
            {
                continue;
            }

            activations[name] = ActivateAsync(name, processor);
        }
    }

    private async Task ActivateAsync(string name, EventConsumerProcessor processor)
    {
        try
        {
            await processor.ActivateAsync();

            activationsFailed.TryRemove(name, out _);
        }
        catch (Exception ex)
        {
            // The timer tries it again, therefore only the first error is logged until the activation succeeds.
            if (activationsFailed.TryAdd(name, true))
            {
                LogMessages.LogEventConsumerActivationFailed(log, name, ex);
            }
        }
    }

    private async Task RunAsync(string name, Func<EventConsumerProcessor, Task> command,
        CancellationToken ct)
    {
        if (!processors.TryGetValue(name, out var processor))
        {
            return;
        }

        try
        {
            // Messages are handled one by one, therefore a hanging consumer must not block the commands for other consumers.
            await command(processor).WaitAsync(CommandTimeout, ct);
        }
        catch (TimeoutException)
        {
            LogMessages.LogEventConsumerBusy(log, name);
        }
    }
}

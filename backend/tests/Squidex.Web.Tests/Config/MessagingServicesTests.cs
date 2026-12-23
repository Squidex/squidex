// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Squidex.Caching;
using Squidex.Config.Messaging;
using Squidex.Messaging;
using Squidex.Messaging.Implementation;

namespace Squidex.Web.Config;

public class MessagingServicesTests
{
    [Fact]
    public async Task Should_remove_cache_entry_if_invalidated_by_other_instance()
    {
        await using var services = CreateServices();

        var cache = services.GetRequiredService<IReplicatedCache>();
        await cache.AddAsync("key", "value", TimeSpan.FromMinutes(5), default);

        var message = new CacheInvalidateMessage { Keys = ["key"], Source = Guid.NewGuid() };

        foreach (var handler in services.GetRequiredService<HandlerPipeline>().GetHandlers(message.GetType()))
        {
            await handler(message, default);
        }

        Assert.False(cache.TryGetValue("key", out _));
    }

    private static ServiceProvider CreateServices()
    {
        var config =
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["clustering:worker"] = "false",
                    ["messaging:type"] = "MongoDb",
                })
                .Build();

        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSquidexMessaging(config);
        services.AddSingleton(A.Fake<IMessageBus>());
        services.AddSingleton(new JsonSerializerOptions());

        return services.BuildServiceProvider();
    }
}

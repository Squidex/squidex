// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.CLI.Commands.Implementation;
using Squidex.CLI.Commands.Implementation.FileSystem;
using Squidex.CLI.Commands.Implementation.Sync;
using Squidex.CLI.Commands.Implementation.Sync.App;
using Squidex.CLI.Commands.Implementation.Sync.AssetFolders;
using Squidex.CLI.Commands.Implementation.Sync.Assets;
using Squidex.CLI.Commands.Implementation.Sync.Contents;
using Squidex.CLI.Commands.Implementation.Sync.Rules;
using Squidex.CLI.Commands.Implementation.Sync.Schemas;
using Squidex.CLI.Commands.Implementation.Sync.Workflows;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure.Commands;
using Squidex.Log;

namespace Squidex.Domain.Apps.Entities.Apps.Templates;

public sealed class TemplateCommandMiddleware(
    TemplatesClient client,
    TemplateDownloader downloader,
    SessionFactory sessionFactory,
    ISemanticLog log)
    : ICommandMiddleware
{
    public async Task HandleAsync(CommandContext context, NextDelegate next,
        CancellationToken ct)
    {
        if (context.Command is not CreateApp createApp)
        {
            await next(context, ct);
            return;
        }

        if (!TemplateLink.IsLink(createApp.Template))
        {
            await next(context, ct);

            if (context.IsCompleted)
            {
                await ApplyTemplateAsync(context.Result<App>(), createApp.Template);
            }

            return;
        }

        // Download the template first, so that no empty app is created when the link does not work.
        await using var downloaded = await downloader.DownloadAsync(createApp.Template!);

        await next(context, ct);

        if (context.IsCompleted)
        {
            await ImportAsync(context.Result<App>(), createApp.Template!, downloaded.Folder);
        }
    }

    private async Task ApplyTemplateAsync(App app, string? template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return;
        }

        var repository = await client.GetRepositoryUrl(template);

        if (string.IsNullOrEmpty(repository))
        {
            log.LogWarning(w => w
                .WriteProperty("message", "Template not found.")
                .WriteProperty("template", template));
            return;
        }

        await ImportAsync(app, template, repository);
    }

    private async Task ImportAsync(App app, string template, string repository)
    {
        var cliLog = new StringLogger();
        try
        {
            var session = sessionFactory.CreateSession(app);

            var syncService = await CreateSyncServiceAsync(repository, session);
            var syncOptions = new SyncOptions();

            var targets = new ISynchronizer[]
            {
                    new AppSynchronizer(cliLog),
                    new AssetFoldersSynchronizer(cliLog),
                    new AssetsSynchronizer(cliLog),
                    new RulesSynchronizer(cliLog),
                    new SchemasSynchronizer(cliLog),
                    new WorkflowsSynchronizer(cliLog),
                    new ContentsSynchronizer(cliLog),
            };

            foreach (var target in targets)
            {
                await target.ImportAsync(syncService, syncOptions, session);
            }
        }
        finally
        {
            cliLog.Flush(log, template);
        }
    }

    private static async Task<ISyncService> CreateSyncServiceAsync(string repository, ISession session)
    {
        var fs = await FileSystems.CreateAsync(repository);

        return new SyncService(fs, session);
    }
}

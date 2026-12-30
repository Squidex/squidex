// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.Extensions.Logging;
using NodaTime;
using Squidex.Domain.Apps.Core.Contents;
using Squidex.Domain.Apps.Core.Schemas;
using Squidex.Domain.Apps.Entities.Contents.Commands;
using Squidex.Domain.Apps.Entities.Contents.DomainObject.Guards;
using Squidex.Domain.Apps.Events;
using Squidex.Domain.Apps.Events.Contents;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Commands;
using Squidex.Infrastructure.EventSourcing;
using Squidex.Infrastructure.Reflection;
using Squidex.Infrastructure.States;
using Squidex.Shared;

#pragma warning disable MA0022 // Return Task.FromResult instead of returning null

namespace Squidex.Domain.Apps.Entities.Contents.DomainObject;

public partial class ContentDomainObject(
    DomainId id,
    IPersistenceFactory<WriteContent> persistence,
    ILogger<ContentDomainObject> log,
    IServiceProvider serviceProvider)
    : DomainObject<WriteContent>(id, persistence, log)
{
    protected override bool IsDeleted(WriteContent snapshot)
    {
        return snapshot.IsDeleted;
    }

    protected override bool IsRecreation(IEvent @event)
    {
        return @event is ContentCreated;
    }

    protected override bool CanAccept(ICommand command)
    {
        return command is ContentCommand c && c.AppId == Snapshot.AppId && c.SchemaId == Snapshot.SchemaId && c.ContentId == Snapshot.Id;
    }

    protected override bool CanAccept(ICommand command, DomainObjectState state)
    {
        switch (state)
        {
            case DomainObjectState.Undefined:
                return command is CreateContent;
            case DomainObjectState.Deleted:
                return command is CreateContent or UpsertContent or DeleteContent { Permanent: true };
            case DomainObjectState.Empty:
                return command is CreateContent or UpsertContent;
            default:
                return command is not CreateContent;
        }
    }

    public override Task<CommandResult> ExecuteAsync(IAggregateCommand command,
        CancellationToken ct)
    {
        switch (command)
        {
            case UpsertContent upsertContent:
                return ApplyReturnAsync(upsertContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    if (Version <= EtagVersion.Empty || IsDeleted(Snapshot))
                    {
                        await CreateCore(c.AsCreate(), operation, ct);
                    }
                    else if (c.Patch)
                    {
                        await PatchCore(c.AsUpdate(), operation, ct);
                    }
                    else
                    {
                        await UpdateCore(c.AsUpdate(), operation, ct);
                    }

                    if (Is.OptionalChange(operation.Snapshot.EditingStatus, c.Status))
                    {
                        // The upsert endpoint does not check the change status permission, so the owner shortcut must not be used.
                        operation.MustHaveUserPermission(PermissionIds.AppContentsChangeStatusOwn);

                        await ChangeCore(c.AsChange(c.Status.Value), operation, ct);
                    }

                    return Snapshot;
                }, ct);

            case CreateContent createContent:
                return ApplyReturnAsync(createContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await CreateCore(c, operation, ct);

                    if (operation.Schema.Type == SchemaType.Singleton)
                    {
                        ChangeStatus(c.AsChange(Status.Published));
                    }
                    else if (c.Status != null && c.Status != Snapshot.EditingStatus)
                    {
                        // The create endpoint does not check the change status permission, but the creator is always the owner.
                        operation.MustHaveUserPermission(PermissionIds.AppContentsChangeStatusOwn);

                        await ChangeCore(c.AsChange(c.Status.Value), operation, ct);
                    }

                    return Snapshot;
                }, ct);

            case ValidateContent validate:
                return ApplyReturnAsync(validate, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await ValidateCore(operation, ct);

                    return true;
                }, ct);

            case CreateContentDraft createDraft:
                return ApplyReturnAsync(createDraft, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await CreateDraftCore(c, operation);

                    return Snapshot;
                }, ct);

            case DeleteContentDraft deleteDraft:
                return ApplyReturnAsync(deleteDraft, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    DeleteDraftCore(c, operation);

                    return Snapshot;
                }, ct);

            case PatchContent patchContent:
                return ApplyReturnAsync(patchContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await PatchCore(c, operation, ct);

                    return Snapshot;
                }, ct);

            case UpdateContent updateContent:
                return ApplyReturnAsync(updateContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await UpdateCore(c, operation, ct);

                    return Snapshot;
                }, ct);

            case CancelContentSchedule cancelContentSchedule:
                return ApplyReturnAsync(cancelContentSchedule, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    CancelChangeCore(c, operation);

                    return Snapshot;
                }, ct);

            case ChangeContentStatus changeContentStatus:
                return ApplyReturnAsync(changeContentStatus, async (c, ct) =>
                {
                    try
                    {
                        var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                        if (c.DueTime > SystemClock.Instance.GetCurrentInstant())
                        {
                            await ScheduleCore(c, c.DueTime.Value, operation);
                        }
                        else
                        {
                            await ChangeCore(c, operation, ct);
                        }
                    }
                    catch (Exception)
                    {
                        if (Snapshot.ScheduleJob != null && Snapshot.ScheduleJob.Id == c.StatusJobId)
                        {
                            CancelChangeStatus(c);
                        }
                        else
                        {
                            throw;
                        }
                    }

                    return Snapshot;
                }, ct);

            case EnrichContentDefaults enrichContentDefaults:
                return ApplyReturnAsync(enrichContentDefaults, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    // Enriching defaults changes the data, so it needs the same permission as an update.
                    operation.MustHavePermission(PermissionIds.AppContentsUpdate);

                    var newData = operation.GenerateDefaultValues(Snapshot.EditingData.Clone(), !c.EnrichRequiredFields);

                    if (!newData.Equals(Snapshot.EditingData))
                    {
                        operation.MustNotGrantMorePermissions(newData);

                        Update(c, newData);
                    }

                    return Snapshot;
                }, ct);

            case MigrateContent migrateContent:
                return ApplyReturn(migrateContent, c =>
                {
                    MigrateCore(c);

                    return Snapshot;
                }, ct);

            case DeleteContent { Permanent: true } deleteContent:
                return DeletePermanentAsync(deleteContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await DeleteCore(c, operation, ct);
                }, ct);

            case DeleteContent deleteContent:
                return ApplyAsync(deleteContent, async (c, ct) =>
                {
                    var operation = await ContentOperation.CreateAsync(serviceProvider, c, () => Snapshot);

                    await DeleteCore(c, operation, ct);
                }, ct);

            default:
                ThrowHelper.NotSupportedException();
                return default!;
        }
    }

    private async Task CreateCore(CreateContent c, ContentOperation operation,
        CancellationToken ct)
    {
        operation.MustNotCreateComponent();
        operation.MustNotCreateSingleton();
        operation.MustNotCreateForUnpublishedSchema();
        operation.MustHaveData(c.Data);

        if (!c.DoNotValidate)
        {
            await operation.ValidateInputAsync(c.Data, c.OptimizeValidation, Snapshot.IsPublished, null, ct);
        }

        var status = await operation.GetInitialStatusAsync();

        if (!c.DoNotScript)
        {
            c.Data = await operation.ExecuteCreateScriptAsync(c.Data, status, ct);
        }

        c.Data = operation.GenerateDefaultValues(c.Data, false);

        if (!c.DoNotValidate)
        {
            await operation.ValidateContentAsync(c.Data, c.OptimizeValidation, Snapshot.IsPublished, ct);
        }

        operation.MustNotGrantMorePermissions(c.Data);

        Create(c, status);
    }

    private async Task ChangeCore(ChangeContentStatus c, ContentOperation operation,
        CancellationToken ct)
    {
        // Permission and workflow transition of scheduled changes have already been checked when the change was scheduled.
        var isScheduled = c.StatusJobId != null && Snapshot.ScheduleJob?.Id == c.StatusJobId;
        if (!isScheduled)
        {
            operation.MustHavePermission(PermissionIds.AppContentsChangeStatus);
        }

        operation.MustNotChangeSingleton(c.Status);

        if (c.Status == Snapshot.EditingStatus)
        {
            return;
        }

        if (isScheduled || operation.CanSkipWorkflow(c.DoNotValidateWorkflow))
        {
            await operation.CheckStatusAsync(c.Status);
        }
        else
        {
            await operation.CheckTransitionAsync(c.Status);
        }

        if (!c.DoNotScript)
        {
            var newData = await operation.ExecuteChangeScriptAsync(c.Status, GetChange(c.Status), ct);

            if (!newData.Equals(Snapshot.EditingData))
            {
                operation.MustNotGrantMorePermissions(newData);

                Update(c, newData);
            }
        }

        if (c.CheckReferrers && Snapshot.IsPublished)
        {
            await operation.CheckReferrersAsync(ct);
        }

        if (!c.DoNotValidate && await operation.ShouldValidateAsync(c.Status))
        {
            await operation.ValidateContentAndInputAsync(Snapshot.EditingData, c.OptimizeValidation, true, ct);
        }

        ChangeStatus(c);
    }

    private async Task ScheduleCore(ChangeContentStatus c, Instant dueTime, ContentOperation operation)
    {
        // The scheduled change is executed later without a user, therefore permissions and workflow roles must be checked now.
        operation.MustHavePermission(PermissionIds.AppContentsChangeStatus);

        if (operation.CanSkipWorkflow(c.DoNotValidateWorkflow))
        {
            await operation.CheckStatusAsync(c.Status);
        }
        else
        {
            await operation.CheckTransitionAsync(c.Status);
        }

        ChangeStatusScheduled(c, dueTime);
    }

    private void MigrateCore(MigrateContent c)
    {
        // The data has already been converted by the caller, therefore only the changed versions are written.
        var newCurrentData = c.Data != null && !c.Data.Equals(Snapshot.CurrentVersion.Data) ? c.Data : null;
        var newDraftData = c.NewData != null && Snapshot.NewVersion != null && !c.NewData.Equals(Snapshot.NewVersion.Data) ? c.NewData : null;

        if (newCurrentData != null || newDraftData != null)
        {
            Migrate(c, newCurrentData, newDraftData);
        }
    }

    private async Task UpdateCore(UpdateContent c, ContentOperation operation,
        CancellationToken ct)
    {
        operation.MustHavePermission(PermissionIds.AppContentsUpdate);
        operation.MustHaveData(c.Data);

        var newData = operation.InvokeUpdates(c.Data, Snapshot.EditingData, true);

        if (!c.DoNotValidate)
        {
            await operation.ValidateInputAsync(newData, c.OptimizeValidation, Snapshot.IsPublished, Snapshot.EditingData, ct);
        }

        if (!operation.CanSkipWorkflow(c.DoNotValidateWorkflow))
        {
            await operation.CheckUpdateAsync();
        }

        if (c.EnrichDefaults)
        {
            newData = operation.GenerateDefaultValues(newData, true);
        }

        if (newData.Equals(Snapshot.EditingData))
        {
            return;
        }

        if (!c.DoNotScript)
        {
            newData = await operation.ExecuteUpdateScriptAsync(newData, ct);
        }

        if (!c.DoNotValidate)
        {
            await operation.ValidateContentAsync(newData, c.OptimizeValidation, Snapshot.IsPublished, ct);
        }

        operation.MustNotGrantMorePermissions(newData);

        Update(c, newData);
    }

    private async Task PatchCore(UpdateContent c, ContentOperation operation,
        CancellationToken ct)
    {
        operation.MustHavePermission(PermissionIds.AppContentsUpdate);
        operation.MustHaveData(c.Data);

        c.Data = operation.InvokeUpdates(c.Data, Snapshot.EditingData, false);

        if (!c.DoNotValidate)
        {
            await operation.ValidateInputPartialAsync(c.Data, c.OptimizeValidation, Snapshot.IsPublished, ct);
        }

        if (!operation.CanSkipWorkflow(c.DoNotValidateWorkflow))
        {
            await operation.CheckUpdateAsync();
        }

        var newData = c.Data.MergeInto(Snapshot.EditingData);

        if (newData.Equals(Snapshot.EditingData))
        {
            return;
        }

        if (!c.DoNotScript)
        {
            newData = await operation.ExecuteUpdateScriptAsync(newData, ct);
        }

        if (!c.DoNotValidate)
        {
            await operation.ValidateContentAsync(newData, c.OptimizeValidation, Snapshot.IsPublished, ct);
        }

        operation.MustNotGrantMorePermissions(newData);

        Update(c, newData);
    }

    private void CancelChangeCore(CancelContentSchedule c, ContentOperation operation)
    {
        operation.MustHavePermission(PermissionIds.AppContentsChangeStatusCancel);

        if (Snapshot.ScheduleJob != null)
        {
            CancelChangeStatus(c);
        }
    }

    private async Task ValidateCore(ContentOperation operation,
        CancellationToken ct)
    {
        operation.MustHavePermission(PermissionIds.AppContentsRead);

        await operation.ValidateContentAndInputAsync(Snapshot.EditingData, false, Snapshot.IsPublished, ct);
    }

    private async Task CreateDraftCore(CreateContentDraft c, ContentOperation operation)
    {
        operation.MustHavePermission(PermissionIds.AppContentsVersionCreate);
        operation.MustCreateDraft();

        var status = await operation.GetInitialStatusAsync();

        CreateDraft(c, status);
    }

    private void DeleteDraftCore(DeleteContentDraft c, ContentOperation operation)
    {
        operation.MustHavePermission(PermissionIds.AppContentsVersionDelete);
        operation.MustDeleteDraft();

        DeleteDraft(c);
    }

    private async Task DeleteCore(DeleteContent c, ContentOperation operation,
        CancellationToken ct)
    {
        operation.MustHavePermission(PermissionIds.AppContentsDelete);
        operation.MustNotDeleteSingleton();

        if (!c.DoNotScript)
        {
            await operation.ExecuteDeleteScriptAsync(c.Permanent, ct);
        }

        if (c.CheckReferrers)
        {
            await operation.CheckReferrersAsync(ct);
        }

        Delete(c);
    }

    private void Create(CreateContent command, Status status)
    {
        var @event = SimpleMapper.Map(command, new ContentCreated());

        @event.Status = status;

        RaiseEvent(Envelope.Create(@event));
    }

    private void Update(ContentCommand command, ContentData data)
    {
        Raise(command, new ContentUpdated { Data = data });
    }

    private void Migrate(ContentCommand command, ContentData? data, ContentData? newData)
    {
        Raise(command, new ContentMigrated { Data = data, NewData = newData });
    }

    private void ChangeStatus(ChangeContentStatus command)
    {
        Raise(command, new ContentStatusChanged { Change = GetChange(command.Status) });
    }

    private void ChangeStatusScheduled(ChangeContentStatus command, Instant dueTime)
    {
        Raise(command, new ContentStatusScheduled { DueTime = dueTime });
    }

    private void CancelChangeStatus(ContentCommand command)
    {
        Raise(command, new ContentSchedulingCancelled());
    }

    private void CreateDraft(CreateContentDraft command, Status status)
    {
        Raise(command, new ContentDraftCreated { Status = status });
    }

    private void Delete(DeleteContent command)
    {
        Raise(command, new ContentDeleted());
    }

    private void DeleteDraft(DeleteContentDraft command)
    {
        Raise(command, new ContentDraftDeleted());
    }

    private void Raise<T, TEvent>(T command, TEvent @event) where T : class where TEvent : AppEvent
    {
        RaiseEvent(Envelope.Create(SimpleMapper.Map(command, @event)));
    }

    private StatusChange GetChange(Status status)
    {
        if (status == Status.Published)
        {
            return StatusChange.Published;
        }
        else if (Snapshot.IsPublished)
        {
            return StatusChange.Unpublished;
        }
        else
        {
            return StatusChange.Change;
        }
    }
}

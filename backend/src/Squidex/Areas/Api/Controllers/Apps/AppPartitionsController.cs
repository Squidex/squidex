// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using Squidex.Areas.Api.Controllers.Apps.Models;
using Squidex.Domain.Apps.Core.Apps;
using Squidex.Domain.Apps.Entities.Apps.Commands;
using Squidex.Infrastructure;
using Squidex.Infrastructure.Commands;
using Squidex.Shared;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Apps;

[ApiExplorerSettings(GroupName = nameof(Apps))]
public sealed class AppPartitionsController(ICommandBus commandBus) : ApiController(commandBus)
{
    /// <summary>
    /// Get the custom partitions of the app.
    /// </summary>
    /// <param name="app">The name of the app.</param>
    /// <response code="200">Partitions returned.</response>
    /// <response code="404">App not found.</response>
    [HttpGet]
    [Route("apps/{app}/partitions/")]
    [ProducesResponseType(typeof(AppPartitionsDto), StatusCodes.Status200OK)]
    [ApiPermissionOrAnonymous(PermissionIds.AppPartitionsRead)]
    [ApiCosts(0)]
    public IActionResult GetPartitions(string app)
    {
        var response = Deferred.Response(() =>
        {
            return GetResponse(App);
        });

        Response.Headers[HeaderNames.ETag] = App.ToEtag();

        return Ok(response);
    }

    /// <summary>
    /// Add a custom partition to the app.
    /// </summary>
    /// <param name="app">The name of the app.</param>
    /// <param name="request">The partition to add.</param>
    /// <response code="200">Partition created.</response>
    /// <response code="400">Partition request not valid.</response>
    /// <response code="404">App not found.</response>
    [HttpPost]
    [Route("apps/{app}/partitions/")]
    [ProducesResponseType(typeof(AppPartitionsDto), StatusCodes.Status200OK)]
    [ApiPermissionOrAnonymous(PermissionIds.AppPartitionsCreate)]
    [ApiCosts(0)]
    public async Task<IActionResult> PostPartition(string app, [FromBody] AddAppPartitionDto request)
    {
        var command = request.ToCommand();

        var response = await InvokeCommandAsync(command);

        return Ok(response);
    }

    /// <summary>
    /// Update a custom partition of the app.
    /// </summary>
    /// <param name="app">The name of the app.</param>
    /// <param name="partition">The key of the partition.</param>
    /// <param name="request">The partition to update.</param>
    /// <response code="200">Partition updated.</response>
    /// <response code="400">Partition request not valid.</response>
    /// <response code="404">Partition or app not found.</response>
    [HttpPut]
    [Route("apps/{app}/partitions/{partition}/")]
    [ProducesResponseType(typeof(AppPartitionsDto), StatusCodes.Status200OK)]
    [ApiPermissionOrAnonymous(PermissionIds.AppPartitionsUpdate)]
    [ApiCosts(0)]
    public async Task<IActionResult> PutPartition(string app, string partition, [FromBody] UpdateAppPartitionDto request)
    {
        var command = request.ToCommand(partition);

        var response = await InvokeCommandAsync(command);

        return Ok(response);
    }

    /// <summary>
    /// Delete a custom partition from the app.
    /// </summary>
    /// <param name="app">The name of the app.</param>
    /// <param name="partition">The key of the partition.</param>
    /// <response code="200">Partition deleted.</response>
    /// <response code="404">Partition or app not found.</response>
    [HttpDelete]
    [Route("apps/{app}/partitions/{partition}/")]
    [ProducesResponseType(typeof(AppPartitionsDto), StatusCodes.Status200OK)]
    [ApiPermissionOrAnonymous(PermissionIds.AppPartitionsDelete)]
    [ApiCosts(0)]
    public async Task<IActionResult> DeletePartition(string app, string partition)
    {
        var command = new DeleteAppPartition { PartitionKey = partition };

        var response = await InvokeCommandAsync(command);

        return Ok(response);
    }

    private async Task<AppPartitionsDto> InvokeCommandAsync(ICommand command)
    {
        var context = await CommandBus.PublishAsync(command, HttpContext.RequestAborted);

        return GetResponse(context.Result<App>());
    }

    private AppPartitionsDto GetResponse(App result)
    {
        return AppPartitionsDto.FromDomain(result, Resources);
    }
}

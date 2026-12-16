// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.HandleRules;
using Squidex.Flows.Internal.Execution;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Rules.Models;

public sealed class RuleEventDto : Resource
{
    /// <summary>
    /// The ID of the event.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// The flow state.
    /// </summary>
    public FlowExecutionStateDto FlowState { get; set; }

    public static RuleEventDto FromDomain(FlowExecutionState<FlowEventContext> state, Resources resources)
    {
        var result = new RuleEventDto
        {
            Id = state.InstanceId,
            FlowState = FlowExecutionStateDto.FromDomain(state),
        };

        return result.CreateLinks(resources);
    }

    private RuleEventDto CreateLinks(Resources resources)
    {
        var app = resources.App;

        if (resources.CanUpdateRuleEvents)
        {
            AddPutLink("update",
                ApiUrls.Rules.PutEvent(app, Id));
        }

        if (resources.CanDeleteRuleEvents && FlowState.NextRun != null)
        {
            AddDeleteLink("cancel",
                ApiUrls.Rules.DeleteEvent(app, Id));
        }

        return this;
    }
}

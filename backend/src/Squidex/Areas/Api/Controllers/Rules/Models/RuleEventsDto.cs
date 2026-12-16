// ==========================================================================
//  Squidex Headless CMS
// ==========================================================================
//  Copyright (c) Squidex UG (haftungsbeschraenkt)
//  All rights reserved. Licensed under the MIT license.
// ==========================================================================

using Squidex.Domain.Apps.Core.HandleRules;
using Squidex.Flows.Internal.Execution;
using Squidex.Infrastructure;
using Squidex.Web;

namespace Squidex.Areas.Api.Controllers.Rules.Models;

public sealed class RuleEventsDto : Resource
{
    /// <summary>
    /// The total number of rule events.
    /// </summary>
    public long Total { get; set; }

    /// <summary>
    /// The rule events.
    /// </summary>
    public RuleEventDto[] Items { get; set; }

    public static RuleEventsDto FromDomain(IResultList<FlowExecutionState<FlowEventContext>> flowStates, Resources resources, DomainId? ruleId)
    {
        var result = new RuleEventsDto
        {
            Total = flowStates.Total,
            Items = flowStates.Select(x => RuleEventDto.FromDomain(x, resources)).ToArray(),
        };

        return result.CreateLinks(resources, ruleId);
    }

    private RuleEventsDto CreateLinks(Resources resources, DomainId? ruleId)
    {
        var app = resources.App;

        AddSelfLink(ApiUrls.Rules.GetEvents(app));

        if (resources.CanDeleteRuleEvents)
        {
            if (ruleId != null)
            {
                AddDeleteLink("cancel",
                    ApiUrls.Rules.DeleteRuleEvents(app, ruleId.Value));
            }
            else
            {
                AddDeleteLink("cancel",
                    ApiUrls.Rules.DeleteEvents(app));
            }
        }

        return this;
    }
}

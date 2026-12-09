using FleetOS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace FleetOS.API.Common;

public sealed class RecordRelationshipConflictFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not RecordRelationshipConflictException error)
            return;

        context.Result = new ConflictObjectResult(new { message = error.Message });
        context.ExceptionHandled = true;
    }
}

using eLearning.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace eLearning.Services;

// Serialize competing writes to one course, including approval and certificate issuance.
// The lock is held until the action's final SaveChanges completes or the transaction rolls back.
[AttributeUsage(AttributeTargets.Method)]
public sealed class CourseWriteAttribute : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        if (!context.ActionArguments.TryGetValue("id", out var value) || value is not int id)
        {
            context.Result = new BadRequestResult();
            return;
        }
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(920, {id})");
        var result = await next();
        if (result.Exception == null && !result.Canceled)
            await transaction.CommitAsync();
    }
}

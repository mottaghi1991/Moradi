using Application.Admin.UserSupport;
using Application.Legacy.Extensions;
using Microsoft.AspNetCore.Mvc;
using WebStore.Base;

namespace DrMoradi.Areas.Admin.Controllers;

[Area("Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UserSupportController : BaseController
{
    private readonly IUserSupportUseCase _support;
    private readonly ILogger _auditLogger;

    public UserSupportController(IUserSupportUseCase support, ILoggerFactory loggerFactory)
    {
        _support = support;
        _auditLogger = loggerFactory.CreateLogger("SecurityAudit.UserDataAccess");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? term, CancellationToken cancellationToken)
    {
        var results = await _support.SearchAsync(term, cancellationToken);
        _auditLogger.LogInformation("Admin {AdminUserId} searched user support records; result count {ResultCount}",
            User.GetUserId(), results.Count);

        return View(new SupportUserSearchPage { Term = term?.Trim(), Results = results });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int userId, CancellationToken cancellationToken)
    {
        var details = await _support.GetDetailsAsync(userId, cancellationToken);
        if (details is null)
            return NotFound();

        _auditLogger.LogInformation("Admin {AdminUserId} viewed support profile for user {TargetUserId}",
            User.GetUserId(), details.UserId);

        return View(details);
    }
}

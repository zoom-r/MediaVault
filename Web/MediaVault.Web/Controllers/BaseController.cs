using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

public abstract class BaseController : Controller
{
    protected bool IsUserAuthenticated()
        => this.User?.Identity?.IsAuthenticated ?? false;

    protected string? GetUserId()
        => this.User?.FindFirstValue(ClaimTypes.NameIdentifier);
}
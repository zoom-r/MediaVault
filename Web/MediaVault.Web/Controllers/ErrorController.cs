using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Controllers;

[AllowAnonymous]
public class ErrorController : BaseController
{
    [Route("Error/{statusCode:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult HttpStatusCodeHandler(int statusCode)
    {
        this.Response.StatusCode = statusCode;

        return statusCode switch
        {
            StatusCodes.Status404NotFound => this.View("NotFound404"),
            _ => this.View("ServerError500"),
        };
    }

    [Route("Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult ServerError()
    {
        this.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return this.View("ServerError500");
    }
}

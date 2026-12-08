using MediaVault.Common;
using MediaVault.Services.Data.Models;
using MediaVault.Web.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaVault.Web.Areas.Admin.Controllers;

[Area(GeneralApplicationConstants.AdminAreaName)]
[Authorize(Roles = GeneralApplicationConstants.AdministratorRoleName)]
public abstract class BaseAdminController : BaseController
{
    protected void SetFeedbackMessage(ServiceResult result)
    {
        this.TempData[result.Succeeded
            ? GeneralApplicationConstants.SuccessMessageKey
            : GeneralApplicationConstants.ErrorMessageKey] = result.Message;
    }
}

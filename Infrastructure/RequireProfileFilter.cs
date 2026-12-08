using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SocialNetwork.Services;

namespace SocialNetwork.Infrastructure;

/// <summary>
/// Every account must have a profile. An account registered before that rule (no profile yet)
/// is sent to "Create my profile" first; signing in and out keeps working.
/// </summary>
public class RequireProfileFilter : IAsyncActionFilter
{
    private static readonly HashSet<string> AllowedUsersActions =
        ["Create", "AutoSave", "DiscardDraft", "CheckEmail"];

    private readonly AccessService _access;
    private readonly ITempDataDictionaryFactory _tempData;

    public RequireProfileFilter(AccessService access, ITempDataDictionaryFactory tempData)
    {
        _access = access;
        _tempData = tempData;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated == true
            && context.ActionDescriptor is ControllerActionDescriptor action
            && !IsAllowedWithoutProfile(action)
            && (await _access.CurrentAsync()).ProfileId == null)
        {
            _tempData.GetTempData(context.HttpContext)["Info"] =
                "Fill in your profile first: it is how other people see you in the list of users and in groups.";
            context.Result = new RedirectToActionResult("Create", "Users", null);
            return;
        }

        await next();
    }

    private static bool IsAllowedWithoutProfile(ControllerActionDescriptor action)
        => action.ControllerName == "Account"
            || (action.ControllerName == "Users" && AllowedUsersActions.Contains(action.ActionName))
            || action.ControllerName == "Home" && action.ActionName == "Error"
            || action.EndpointMetadata.OfType<ApiControllerAttribute>().Any(); // the REST API answers with status codes
}

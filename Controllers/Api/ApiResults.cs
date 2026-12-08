using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers.Api;

public static class ApiResults
{
    /// <summary>A refused permission check as ProblemDetails (403 Forbidden or 409 Conflict).</summary>
    public static ObjectResult Denied(this ControllerBase controller, AccessCheck check)
        => controller.Problem(
            statusCode: check.StatusCode,
            title: check.StatusCode == StatusCodes.Status403Forbidden ? "Forbidden" : "Conflict",
            detail: check.Message);

    public static ObjectResult Denied(this ControllerBase controller, string message)
        => controller.Denied(AccessCheck.Forbidden(message));
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Controllers;

/// <summary>Base of every controller that needs a signed-in user.</summary>
[ApiController, Authorize, ActiveUser]
public abstract class SignedInController : ControllerBase;

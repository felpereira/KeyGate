using KeyGate.API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KeyGate.API.Controllers.Admin;

/// <summary>Every administrative controller inherits the route prefix and the policy from here.</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Policy = AdminPolicy.Name)]
public abstract class AdminController : ControllerBase;

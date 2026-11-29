using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

[ApiController]
[Route("api/test-probe")]
public sealed class PermissionProbeController : ControllerBase
{
    [HttpGet("permission")]
    [Authorize(Policy = Permissions.ToolsManage)]
    public IActionResult RequiresPermission() => Ok();
}

using System.Globalization;
using Microsoft.AspNetCore.Mvc;

namespace TSQR.SoupKitchen.WebApi.Controllers;

/// <summary>
/// Supplies the tenant derived from the authenticated token. The authorization
/// policy on the application guarantees the claim exists and is a positive
/// integer before a controller action runs.
/// </summary>
public abstract class CommunityControllerBase : ControllerBase
{
    protected int CommunityId
    {
        get
        {
            var value = User.FindFirst("community_id")?.Value
                ?? User.FindFirst("communityId")?.Value;

            return int.Parse(value!, CultureInfo.InvariantCulture);
        }
    }
}

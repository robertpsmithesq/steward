using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Steward.Api.Authentication;
using Steward.Api.Models.Households;
using Steward.Application.Households.Models;
using Steward.Application.Households.Services;

namespace Steward.Api.Controllers;

[ApiController]
[Route("api/households")]
[Authorize(Policy = AuthorizationPolicies.StewardApi)]
public sealed class HouseholdsController(
    HouseholdService householdService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<HouseholdDto>>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<HouseholdDto>>> GetAll(
        CancellationToken cancellationToken)
    {
        var households = await householdService.GetByUserIdAsync(
            User.GetRequiredUserId(),
            cancellationToken);

        return Ok(households);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<HouseholdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HouseholdDto>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var household = await householdService.GetByIdAsync(
            id,
            User.GetRequiredUserId(),
            cancellationToken);

        if (household is null)
        {
            return NotFound();
        }

        return Ok(household);
    }

    [HttpPost]
    [ProducesResponseType<HouseholdDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<HouseholdDto>> Create(
        CreateHouseholdRequest request,
        CancellationToken cancellationToken)
    {
        var household = await householdService.CreateAsync(
            request.Name,
            User.GetRequiredUserId(),
            cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = household.Id },
            household);
    }

    [HttpPatch("{id:guid}")]
    [ProducesResponseType<HouseholdDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HouseholdDto>> Rename(
        Guid id,
        RenameHouseholdRequest request,
        CancellationToken cancellationToken)
    {
        var household = await householdService.RenameAsync(
            id,
            User.GetRequiredUserId(),
            request.Name,
            cancellationToken);

        if (household is null)
        {
            return NotFound();
        }

        return Ok(household);
    }
}

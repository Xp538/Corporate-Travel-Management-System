using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Services;

namespace TravelManagement.Api.Controllers;

[ApiController]
[Route("api/admin/policies")]
[Authorize(Roles = AppRoles.Admin)]
public class PoliciesController : ControllerBase
{
    private readonly IPolicyService _policyService;

    public PoliciesController(IPolicyService policyService)
    {
        _policyService = policyService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PolicyDto>>>  GetPolicies()
    {
        var policies = await _policyService.GetPoliciesAsync();
        return Ok(policies);
    }

    [HttpPost]
    public async Task<ActionResult<PolicyDto>> CreatePolicy([FromBody] CreatePolicyDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _policyService.CreatePolicyAsync(currentUserId, dto);

        if (result.IsBadRequest)
        {
            return BadRequest(new { message = result.ErrorMessage });
        }

        return CreatedAtAction(nameof(GetPolicies), result.Data);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<PolicyDto>> UpdatePolicy(int id, [FromBody] UpdatePolicyDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var result = await _policyService.UpdatePolicyAsync(id, currentUserId, dto);

        if (result.IsNotFound)
        {
            return NotFound(new { message = result.ErrorMessage });
        }

        return Ok(result.Data);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportConnect.Application.DTOs.OwnerOnboarding;
using SportConnect.Application.Interfaces.Services;

namespace SportConnect.API.Controllers;

[Route("api/owner-onboarding")]
[Authorize]
public class OwnerOnboardingController : BaseApiController
{
    private readonly IOwnerOnboardingService _onboardingService;

    public OwnerOnboardingController(IOwnerOnboardingService onboardingService)
    {
        _onboardingService = onboardingService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var status = await _onboardingService.GetStatusAsync(GetUserId());
        return OkResponse(status);
    }

    [HttpPost("save-draft")]
    public async Task<IActionResult> SaveDraft([FromBody] SaveDraftDto dto)
    {
        await _onboardingService.SaveDraftAsync(GetUserId(), dto);
        return OkMessage("Draft saved successfully");
    }

    [HttpPost("submit")]
    public async Task<IActionResult> Submit([FromBody] SaveDraftDto dto)
    {
        await _onboardingService.SubmitAsync(GetUserId(), dto.DraftData);
        return OkMessage("Application submitted successfully");
    }
}

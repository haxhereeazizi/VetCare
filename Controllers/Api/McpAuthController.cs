using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Constants;
using VetCare.DTOs;
using VetCare.Models;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/mcp-auth")]
public class McpAuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public McpAuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ResponseCache(
        NoStore = true,
        Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Login(
        [FromBody] McpLoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Invalid login credentials."
            });
        }

        var result =
            await _signInManager.CheckPasswordSignInAsync(
                user,
                request.Password,
                lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return Unauthorized(new
            {
                message = "Invalid login credentials."
            });
        }

        if (await _userManager.GetTwoFactorEnabledAsync(user))
        {
            return Unauthorized(new
            {
                message = "Two-factor authentication is not supported by this endpoint."
            });
        }

        if (!await _userManager.IsInRoleAsync(
            user,
            RoleNames.PetOwner))
        {
            return StatusCode(403, new
            {
                message = "Only pet owners can access MCP."
            });
        }

        var principal =
            await _signInManager.CreateUserPrincipalAsync(user);

        return SignIn(
            principal,
            new AuthenticationProperties(),
            IdentityConstants.BearerScheme);
    }
}
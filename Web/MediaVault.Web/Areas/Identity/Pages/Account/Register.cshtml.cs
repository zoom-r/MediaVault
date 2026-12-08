using System.ComponentModel.DataAnnotations;
using MediaVault.Common;
using MediaVault.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MediaVault.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly ILogger<RegisterModel> logger;

    public RegisterModel(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<RegisterModel> logger)
    {
        this.userManager = userManager;
        this.signInManager = signInManager;
        this.logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required]
        [StringLength(
            EntityValidationConstants.ApplicationUser.FirstNameMaxLength,
            MinimumLength = EntityValidationConstants.ApplicationUser.FirstNameMinLength)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = null!;

        [Required]
        [StringLength(
            EntityValidationConstants.ApplicationUser.LastNameMaxLength,
            MinimumLength = EntityValidationConstants.ApplicationUser.LastNameMinLength)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = null!;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = null!;

        [Required]
        [StringLength(
            100,
            ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.",
            MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = null!;
    }

    public void OnGet(string? returnUrl = null)
    {
        this.ReturnUrl = returnUrl;
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl = string.IsNullOrEmpty(returnUrl) || !this.Url.IsLocalUrl(returnUrl)
            ? this.Url.Content("~/")
            : returnUrl;

        this.ReturnUrl = returnUrl;

        if (!this.ModelState.IsValid)
        {
            return this.Page();
        }

        string normalizedEmail = this.Input.Email.Trim();

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FirstName = this.Input.FirstName.Trim(),
            LastName = this.Input.LastName.Trim(),
        };

        IdentityResult result = await this.userManager.CreateAsync(user, this.Input.Password);
        if (result.Succeeded)
        {
            this.logger.LogInformation("User created a new account with password.");

            await this.userManager.AddToRoleAsync(user, GeneralApplicationConstants.UserRoleName);
            await this.signInManager.SignInAsync(user, isPersistent: false);

            return this.LocalRedirect(returnUrl);
        }

        foreach (IdentityError error in result.Errors)
        {
            this.ModelState.AddModelError(string.Empty, error.Description);
        }

        return this.Page();
    }
}

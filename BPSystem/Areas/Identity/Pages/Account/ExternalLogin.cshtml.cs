using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using BPSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

#nullable disable
namespace BPSystem.Areas.Identity.Pages.Account
{
    public class ExternalLoginModel : PageModel
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<ExternalLoginModel> _logger;

        public ExternalLoginModel(
            SignInManager<AppUser> signInManager,
            UserManager<AppUser> userManager,
            IEmailSender emailSender,
            ILogger<ExternalLoginModel> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _emailSender = emailSender;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string LoginProvider { get; set; }
        public string ReturnUrl { get; set; }

        public class InputModel
        {
            [Required, EmailAddress]
            public string Email { get; set; }

            [Required, Display(Name = "First Name")]
            public string FirstName { get; set; }

            [Required, Display(Name = "Last Name")]
            public string LastName { get; set; }
        }

        public IActionResult OnGet() => RedirectToPage("./Login");

        public IActionResult OnPost(string provider, string returnUrl = null)
        {

            var redirectUrl = Url.Page("./ExternalLogin", pageHandler: "Callback", values: new { returnUrl });
            var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
            return new ChallengeResult(provider, properties);
        }

        public async Task<IActionResult> OnGetCallbackAsync(string returnUrl = null, string remoteError = null)
        {
            returnUrl ??= Url.Content("~/");

            if (remoteError != null)
            {
                TempData["ErrorMessage"] = $"Error from external provider: {remoteError}";
                return RedirectToPage("./Login");
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
                return RedirectToPage("./Login");

            // If user already has login
            var signInResult = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false);
            if (signInResult.Succeeded)
            {
                _logger.LogInformation("{Name} logged in with {LoginProvider} provider.", info.Principal.Identity.Name, info.LoginProvider);
                return LocalRedirect(returnUrl);
            }

            // New user
            LoginProvider = info.LoginProvider;
            ReturnUrl = returnUrl;

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var given = info.Principal.FindFirstValue(ClaimTypes.GivenName);
            var family = info.Principal.FindFirstValue(ClaimTypes.Surname);
            var displayName = info.Principal.FindFirstValue("name");

            if (string.IsNullOrWhiteSpace(given) || string.IsNullOrWhiteSpace(family))
            {
                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    var parts = displayName.Split(' ', 2, System.StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0 && string.IsNullOrWhiteSpace(given)) given = parts[0];
                    if (parts.Length > 1 && string.IsNullOrWhiteSpace(family)) family = parts[1];
                }
            }

            Input = new InputModel
            {
                Email = email ?? "",
                FirstName = given ?? "",
                LastName = family ?? ""
            };

            return Page();
        }

        public async Task<IActionResult> OnPostConfirmationAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");


            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
                throw new System.Exception("Error loading external login information during confirmation.");

            if (!ModelState.IsValid)
            {
                LoginProvider = info.LoginProvider;
                ReturnUrl = returnUrl;
                return Page();
            }

            var email = Input.Email;
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FirstName = Input.FirstName?.Trim(),
                LastName = Input.LastName?.Trim(),
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user);
            if (createResult.Succeeded)
            {
                // Assign role to "User"
                await _userManager.AddToRoleAsync(user, "User");

                var addLoginResult = await _userManager.AddLoginAsync(user, info);
                if (addLoginResult.Succeeded)
                {
                    _logger.LogInformation("User created an account using {Name} provider.", info.LoginProvider);

     
                    await _signInManager.SignInAsync(user, isPersistent: false, info.LoginProvider);
                    return LocalRedirect(returnUrl);
                }
                foreach (var e in addLoginResult.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
            }
            else
            {
                foreach (var e in createResult.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
            }

            LoginProvider = info.LoginProvider;
            ReturnUrl = returnUrl;
            return Page();
        }
    }
}
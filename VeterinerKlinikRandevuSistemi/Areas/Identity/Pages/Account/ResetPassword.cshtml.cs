using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace VeterinerKlinikRandevuSistemi.Areas.Identity.Pages.Account;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ResetPasswordModel(UserManager<IdentityUser> users) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Code { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? UserId { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Yeni parolanı gir.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [BindProperty]
    [Required(ErrorMessage = "Yeni parolanı tekrar gir.")]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public bool Gecerli { get; private set; }
    public int EnAz => users.Options.Password.RequiredLength;

    private async Task<(IdentityUser? User, string Token)> BaglantiyiKontrolEt()
    {
        Response.Headers["Referrer-Policy"] = "no-referrer";
        if (string.IsNullOrWhiteSpace(Code) || string.IsNullOrWhiteSpace(UserId))
            return (null, "");

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(Code));
        }
        catch (FormatException)
        {
            return (null, "");
        }

        var user = await users.FindByIdAsync(UserId);
        Gecerli = user != null && await users.IsEmailConfirmedAsync(user) &&
            await users.VerifyUserTokenAsync(user, users.Options.Tokens.PasswordResetTokenProvider,
                UserManager<IdentityUser>.ResetPasswordTokenPurpose, token);
        return (user, token);
    }

    public async Task OnGetAsync() => await BaglantiyiKontrolEt();

    public async Task<IActionResult> OnPostAsync()
    {
        var (user, token) = await BaglantiyiKontrolEt();
        if (!Gecerli || user == null || !ModelState.IsValid)
            return Page();

        var sonuc = await users.ResetPasswordAsync(user, token, Password);
        if (sonuc.Succeeded)
            return RedirectToPage("./ResetPasswordConfirmation");

        foreach (var hata in sonuc.Errors)
        {
            if (hata.Code == "InvalidToken")
                Gecerli = false;
            else
                ModelState.AddModelError(nameof(Password), hata.Code switch
                {
                    "PasswordTooShort" => $"En az {EnAz} karakter kullan.",
                    "PasswordRequiresDigit" => "En az bir rakam ekle.",
                    "PasswordRequiresUpper" => "En az bir büyük harf ekle.",
                    "PasswordRequiresLower" => "En az bir küçük harf ekle.",
                    "PasswordRequiresNonAlphanumeric" => "En az bir özel karakter ekle.",
                    _ => "Parola güncellenemedi. Lütfen tekrar dene."
                });
        }
        return Page();
    }
}

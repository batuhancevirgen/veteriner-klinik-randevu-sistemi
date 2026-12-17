using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace VeterinerKlinikRandevuSistemi.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class ForgotPasswordModel(UserManager<IdentityUser> users, IConfiguration config,
    ILogger<ForgotPasswordModel> logger) : PageModel
{
    [BindProperty]
    [Required(ErrorMessage = "E-posta adresini gir.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
    public string Email { get; set; } = "";

    private readonly IConfigurationSection posta = config.GetSection("ParolaPostasi");

    public bool GonderimAcik =>
        !string.IsNullOrWhiteSpace(posta["Sunucu"]) &&
        MailAddress.TryCreate(posta["Gonderen"], out _) &&
        Uri.TryCreate(posta["SiteAdresi"], UriKind.Absolute, out var adres) &&
        adres.Scheme == Uri.UriSchemeHttps;

    public async Task<IActionResult> OnPostAsync()
    {
        if (!GonderimAcik || !ModelState.IsValid)
            return Page();

        var user = await users.FindByEmailAsync(Email.Trim());
        if (user != null && await users.IsEmailConfirmedAsync(user))
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var path = Url.Page("./ResetPassword", new { code, userId = user.Id });
            var link = new Uri(new Uri(posta["SiteAdresi"]!), path!);
            using var mail = new MailMessage(posta["Gonderen"]!, user.Email!)
            {
                Subject = "Veteriner Kliniği | Parolanı yenile",
                IsBodyHtml = true,
                Body = $"<p><a href=\"{HtmlEncoder.Default.Encode(link.AbsoluteUri)}\">Yeni parola belirle</a></p>" +
                    "<p>Bu isteği sen yapmadıysan e-postayı dikkate alma.</p>"
            };
            using var smtp = new SmtpClient(posta["Sunucu"], posta.GetValue("Port", 587))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(posta["Kullanici"], posta["Parola"])
            };
            try
            {
                await smtp.SendMailAsync(mail, HttpContext.RequestAborted);
            }
            catch (SmtpException ex)
            {
                logger.LogWarning("Parola e-postası gönderilemedi. SMTP kodu {Kod}", ex.StatusCode);
            }
        }

        return RedirectToPage("./ForgotPasswordConfirmation");
    }
}

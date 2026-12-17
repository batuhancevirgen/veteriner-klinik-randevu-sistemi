using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinikRandevuSistemi.Data;

namespace VeterinerKlinikRandevuSistemi.Controllers;

[Authorize(Roles = "Üye")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class McpTestController(ApplicationDbContext db, IWebHostEnvironment ortam) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!ortam.IsDevelopment()) return NotFound();
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(id)) return Forbid();

        ViewBag.Hayvanlar = await db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.SahipID == id).OrderBy(h => h.HayvanAd)
            .Select(h => new { h.Id, h.HayvanAd }).ToListAsync();

        return View(await db.HekimHizmetler.AsNoTracking()
            .Include(x => x.Hizmet).Include(x => x.VeterinerHekim)
            .Where(x => x.Hizmet != null && x.VeterinerHekim != null)
            .OrderBy(x => x.Hizmet!.Ad).ThenBy(x => x.VeterinerHekim!.HekimAdSoyad)
            .ToListAsync());
    }
}

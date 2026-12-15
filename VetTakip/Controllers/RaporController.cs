using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetTakip.Models;

namespace VetTakip.Controllers
{
    // Rapor sayfası. Sayfa boş gelir; veriyi jQuery ile api/raporlar/hizmetciro adresinden alır.
    [Authorize(Roles = Roller.Admin)]
    public class RaporController : Controller
    {
        public IActionResult HizmetCiro()
        {
            return View();
        }
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers
{
    // Üyenin randevu alma ekranı
    [Authorize(Roles = "Uye")]
    public class RandevuController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuService _randevuService;

        public RandevuController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            RandevuService randevuService)
        {
            _context = context;
            _userManager = userManager;
            _randevuService = randevuService;
        }

        // GET: Randevu/Create
        // Randevu alma formu
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await ListeleriYukle();

            return View(new Randevu
            {
                // Varsayılan: yarın saat 10:00
                RandevuTarihi = DateTime.Today.AddDays(1).AddHours(10)
            });
        }

        // POST: Randevu/Create
        // Randevu "Bekliyor" durumunda oluşur, veteriner sonra onaylar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("EvcilHayvanId,VeterinerId,HizmetId,RandevuTarihi")]
            Randevu model)
        {
            var kullaniciId = _userManager.GetUserId(User);

            // Navigasyon nesneleri formdan gelmiyor
            ModelState.Remove(nameof(Randevu.EvcilHayvan));
            ModelState.Remove(nameof(Randevu.Veteriner));
            ModelState.Remove(nameof(Randevu.Hizmet));

            // Üye sadece KENDİ hayvanı için randevu alabilir (SahipId kontrolü)
            bool hayvanBenim = await _context.EvcilHayvanlar
                .AnyAsync(h =>
                    h.Id == model.EvcilHayvanId &&
                    h.SahipId == kullaniciId);

            if (!hayvanBenim)
            {
                ModelState.AddModelError(
                    nameof(Randevu.EvcilHayvanId),
                    "Geçerli bir evcil hayvan seçiniz.");
            }

            // Bütün iş kuralları serviste: hizmet, çalışma saati, çakışma
            if (ModelState.IsValid)
            {
                var hata = await _randevuService.UygunlukHatasi(
                    model.VeterinerId,
                    model.HizmetId,
                    model.RandevuTarihi);

                if (hata != null)
                    ModelState.AddModelError(string.Empty, hata);
            }

            if (!ModelState.IsValid)
            {
                await ListeleriYukle();
                return View(model);
            }

            // Süre ve ücret o anki hizmetten kopyalanır;
            // hizmet sonradan değişse de randevu etkilenmez
            var hizmet = await _context.Hizmetler
                .AsNoTracking()
                .FirstAsync(h => h.Id == model.HizmetId);

            model.SureDakika = hizmet.SureDakika;
            model.Ucret = hizmet.Ucret;
            model.Durum = RandevuDurumu.Bekliyor;

            _context.Randevular.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Randevu talebiniz alındı. Veteriner onayı bekleniyor.";

            return RedirectToAction(nameof(Create));
        }

        // Açılır listeler hem GET hem hatalı POST'ta lazım
        private async Task ListeleriYukle()
        {
            var kullaniciId = _userManager.GetUserId(User);

            ViewBag.Hayvanlar = new SelectList(
                await _context.EvcilHayvanlar
                    .AsNoTracking()
                    .Where(h => h.SahipId == kullaniciId)
                    .OrderBy(h => h.Ad)
                    .ToListAsync(),
                "Id", "Ad");

            ViewBag.Veterinerler = new SelectList(
                await _context.Veterinerler
                    .AsNoTracking()
                    .OrderBy(v => v.Ad)
                    .Select(v => new
                    {
                        v.Id,
                        AdSoyad = v.Ad + " " + v.Soyad +
                                  " (" + v.UzmanlikAlani + ")"
                    })
                    .ToListAsync(),
                "Id", "AdSoyad");

            ViewBag.Hizmetler = new SelectList(
                await _context.Hizmetler
                    .AsNoTracking()
                    .OrderBy(h => h.Ad)
                    .Select(h => new
                    {
                        h.Id,
                        Bilgi = h.Ad + " - " + h.SureDakika + " dk"
                    })
                    .ToListAsync(),
                "Id", "Bilgi");
        }
    }
}

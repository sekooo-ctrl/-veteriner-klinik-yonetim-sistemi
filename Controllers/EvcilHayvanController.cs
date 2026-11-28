
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Controllers
{
    [Authorize(Roles = "Uye")]
    public class EvcilHayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public EvcilHayvanController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            return View(hayvanlar);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            hayvan.SahipId = kullaniciId;

            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            ModelState.Remove(nameof(EvcilHayvan.Id));

            if (string.IsNullOrWhiteSpace(hayvan.Ad))
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Ad),
                    "Hayvan adı zorunludur.");

            if (string.IsNullOrWhiteSpace(hayvan.Tur))
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Tur),
                    "Hayvan türü zorunludur.");

            if (hayvan.DogumTarihi == default ||
                hayvan.DogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError(
                    nameof(EvcilHayvan.DogumTarihi),
                    "Geçerli bir doğum tarihi giriniz.");

            if (hayvan.Kilo <= 0)
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Kilo),
                    "Kilo sıfırdan büyük olmalıdır.");

            if (!ModelState.IsValid)
                return View(hayvan);

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Evcil hayvan başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // Düzenleme formunu aç
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h =>
                    h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        // Hayvan bilgilerini güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan model)
        {
            if (id != model.Id)
                return BadRequest();

            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            // Kullanıcı yalnızca kendi hayvanını düzenleyebilir
            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h =>
                    h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            model.SahipId = kullaniciId;
            ModelState.Remove(nameof(EvcilHayvan.SahipId));

            if (string.IsNullOrWhiteSpace(model.Ad))
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Ad),
                    "Hayvan adı zorunludur.");

            if (string.IsNullOrWhiteSpace(model.Tur))
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Tur),
                    "Hayvan türü zorunludur.");

            if (model.DogumTarihi == default ||
                model.DogumTarihi.Date > DateTime.Today)
                ModelState.AddModelError(
                    nameof(EvcilHayvan.DogumTarihi),
                    "Geçerli bir doğum tarihi giriniz.");

            if (model.Kilo <= 0)
                ModelState.AddModelError(
                    nameof(EvcilHayvan.Kilo),
                    "Kilo sıfırdan büyük olmalıdır.");

            if (!ModelState.IsValid)
                return View(model);

            hayvan.Ad = model.Ad;
            hayvan.Tur = model.Tur;
            hayvan.Irk = model.Irk;
            hayvan.DogumTarihi = model.DogumTarihi;
            hayvan.Kilo = model.Kilo;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // Silme onay sayfası
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var hayvan = await _context.EvcilHayvanlar
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        // Hayvanı sil
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var hayvan = await _context.EvcilHayvanlar
                .FirstOrDefaultAsync(h =>
                    h.Id == id && h.SahipId == kullaniciId);

            if (hayvan == null)
                return NotFound();

            bool randevuVar = await _context.Randevular
                .AnyAsync(r => r.EvcilHayvanId == id);

            bool asiKaydiVar = await _context.AsiKayitlari
                .AnyAsync(a => a.EvcilHayvanId == id);

            if (randevuVar || asiKaydiVar)
            {
                TempData["Error"] =
                    "Bu hayvana ait randevu veya aşı kaydı bulunduğu için silinemez.";

                return RedirectToAction(nameof(Index));
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Evcil hayvan başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}

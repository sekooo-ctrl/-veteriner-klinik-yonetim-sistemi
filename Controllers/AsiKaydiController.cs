
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models;

namespace VeterinerKlinik.Web.Controllers
{
    [Authorize(Roles = "Uye")]
    public class AsiKaydiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public AsiKaydiController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Kendi hayvanlarımın aşı kayıtları
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var kayitlar = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .Where(a => a.EvcilHayvan.SahipId == kullaniciId)
                .OrderByDescending(a => a.YapilmaTarihi)
                .ToListAsync();

            return View(kayitlar);
        }

        // Aşı ekleme sayfası
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            await HayvanlariYukle(kullaniciId);

            return View();
        }

        // Aşı kaydını ekle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("AsiAdi,YapilmaTarihi,SonrakiDozTarihi,EvcilHayvanId")]
            AsiKaydi kayit)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            // EvcilHayvan nesnesi formdan gelmiyor.
            ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));

            KayitBilgileriniDogrula(kayit);

            // Seçilen hayvan giriş yapan kullanıcıya ait mi?
            bool kendiHayvani = await _context.EvcilHayvanlar
                .AnyAsync(h =>
                    h.Id == kayit.EvcilHayvanId &&
                    h.SahipId == kullaniciId);

            if (!kendiHayvani)
            {
                ModelState.AddModelError(
                    nameof(AsiKaydi.EvcilHayvanId),
                    "Lütfen kendi evcil hayvanlarınızdan birini seçin.");
            }

            if (!ModelState.IsValid)
            {
                await HayvanlariYukle(kullaniciId);
                return View(kayit);
            }

            _context.AsiKayitlari.Add(kayit);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Aşı kaydı başarıyla eklendi.";

            return RedirectToAction(nameof(Index));
        }

        // Düzenleme sayfası
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var kayit = await _context.AsiKayitlari
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.EvcilHayvan.SahipId == kullaniciId);

            if (kayit == null)
                return NotFound();

            await HayvanlariYukle(kullaniciId);

            return View(kayit);
        }

        // Aşı kaydını güncelle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi,EvcilHayvanId")]
            AsiKaydi model)
        {
            if (id != model.Id)
                return BadRequest();

            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            // Sadece kullanıcının kendi aşı kaydı bulunabilir.
            var kayit = await _context.AsiKayitlari
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.EvcilHayvan.SahipId == kullaniciId);

            if (kayit == null)
                return NotFound();

            ModelState.Remove(nameof(AsiKaydi.EvcilHayvan));

            KayitBilgileriniDogrula(model);

            // Düzenlemede seçilen yeni hayvan da kullanıcıya ait olmalı.
            bool kendiHayvani = await _context.EvcilHayvanlar
                .AnyAsync(h =>
                    h.Id == model.EvcilHayvanId &&
                    h.SahipId == kullaniciId);

            if (!kendiHayvani)
            {
                ModelState.AddModelError(
                    nameof(AsiKaydi.EvcilHayvanId),
                    "Bu evcil hayvanı seçme yetkiniz yok.");
            }

            if (!ModelState.IsValid)
            {
                await HayvanlariYukle(kullaniciId);
                return View(model);
            }

            kayit.AsiAdi = model.AsiAdi;
            kayit.YapilmaTarihi = model.YapilmaTarihi;
            kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
            kayit.EvcilHayvanId = model.EvcilHayvanId;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Aşı kaydı başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        // Silme onay sayfası
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var kayit = await _context.AsiKayitlari
                .AsNoTracking()
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.EvcilHayvan.SahipId == kullaniciId);

            if (kayit == null)
                return NotFound();

            return View(kayit);
        }

        // Aşı kaydını sil
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            string? kullaniciId = _userManager.GetUserId(User);

            if (kullaniciId == null)
                return Challenge();

            var kayit = await _context.AsiKayitlari
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.EvcilHayvan.SahipId == kullaniciId);

            if (kayit == null)
                return NotFound();

            _context.AsiKayitlari.Remove(kayit);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Aşı kaydı başarıyla silindi.";

            return RedirectToAction(nameof(Index));
        }

        // Form doğrulamalarını tek yerde topluyoruz.
        private void KayitBilgileriniDogrula(AsiKaydi kayit)
        {
            if (string.IsNullOrWhiteSpace(kayit.AsiAdi))
            {
                ModelState.AddModelError(
                    nameof(AsiKaydi.AsiAdi),
                    "Aşı adı zorunludur.");
            }

            if (kayit.YapilmaTarihi == default ||
                kayit.YapilmaTarihi.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(AsiKaydi.YapilmaTarihi),
                    "Geçerli bir aşı tarihi giriniz.");
            }

            if (kayit.SonrakiDozTarihi.HasValue &&
                kayit.SonrakiDozTarihi.Value.Date <=
                kayit.YapilmaTarihi.Date)
            {
                ModelState.AddModelError(
                    nameof(AsiKaydi.SonrakiDozTarihi),
                    "Sonraki doz tarihi aşı tarihinden sonra olmalıdır.");
            }
        }

        // Açılır listede sadece kendi hayvanları gösterilir.
        private async Task HayvanlariYukle(string kullaniciId)
        {
            var hayvanlar = await _context.EvcilHayvanlar
                .AsNoTracking()
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();

            ViewBag.Hayvanlar = new SelectList(
                hayvanlar,
                "Id",
                "Ad");
        }
    }
}

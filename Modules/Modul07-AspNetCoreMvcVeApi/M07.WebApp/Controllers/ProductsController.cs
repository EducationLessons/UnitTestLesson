using M07.WebApp.Data;
using M07.WebApp.Domain;
using M07.WebApp.Models;
using Microsoft.AspNetCore.Mvc;

namespace M07.WebApp.Controllers;

/// <summary>
/// KONU 01–04 — MVC controller (Index, Details, Create, Edit, Delete).
///
/// Controller'ın SORUMLULUĞU HTTP'dir:
///   • isteği modele bağla,
///   • geçersizse uygun sonucu döndür,
///   • iş katmanını çağır,
///   • doğru ActionResult'ı üret.
///
/// İŞ KURALLARI burada DEĞİL, PricingRules gibi saf sınıflarda yaşar.
/// Bu ayrım sayesinde controller testleri ince ve hızlı kalır.
/// </summary>
public sealed class ProductsController(IProductRepository repository) : Controller
{
    /// <summary>Liste sayfası → ViewResult + model.</summary>
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var products = await repository.ListAsync(cancellationToken);

        var model = products
            .Select(p => new ProductViewModel(p.Id, p.Name, p.Price, p.Stock))
            .ToList();

        return View(model);
    }

    /// <summary>Detay sayfası → bulunamazsa NotFound.</summary>
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var product = await repository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        return View(new ProductViewModel(product.Id, product.Name, product.Price, product.Stock));
    }

    /// <summary>Oluşturma formu.</summary>
    [HttpGet]
    public IActionResult Create() => View(new CreateProductRequest());

    /// <summary>
    /// Oluşturma POST'u.
    /// Üç senaryo: geçersiz model, iş kuralı ihlali, başarı.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        // 1) Model doğrulama hatası → formu GİRİLEN VERİYLE geri göster.
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        // 2) İş kuralı ihlali → hatayı ModelState'e ekle ve formu geri göster.
        if (!PricingRules.CanChangePrice(currentPrice: 0m, request.Price, out var reason))
        {
            ModelState.AddModelError(nameof(request.Price), reason!);
            return View(request);
        }

        var created = await repository.AddAsync(request.Name, request.Price, request.Stock, cancellationToken);

        // 3) Başarı → TempData ile tek seferlik mesaj + PRG (Post/Redirect/Get) deseni.
        TempData["Success"] = $"'{created.Name}' eklendi.";

        return RedirectToAction(nameof(Details), new { id = created.Id });
    }

    /// <summary>Düzenleme formu → ürün yoksa NotFound, varsa mevcut değerlerle dolu form.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await repository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        return View(new UpdateProductRequest
        {
            Name = product.Name,
            Price = product.Price,
            Stock = product.Stock,
        });
    }

    /// <summary>
    /// Düzenleme POST'u.
    /// Dört senaryo: geçersiz model, kaynak yok, iş kuralı ihlali, başarı.
    /// Create'ten farkı: iş kuralı MEVCUT fiyata göre değerlendirilir (%50 zam sınırı).
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        // 1) Model doğrulama hatası → formu GİRİLEN VERİYLE geri göster.
        if (!ModelState.IsValid)
        {
            return View(request);
        }

        // 2) Kaynak yok → NotFound.
        var product = await repository.GetAsync(id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        // 3) İş kuralı ihlali → hatayı ModelState'e ekle ve formu geri göster.
        if (!PricingRules.CanChangePrice(product.Price, request.Price, out var reason))
        {
            ModelState.AddModelError(nameof(request.Price), reason!);
            return View(request);
        }

        // Okuma ile yazma arasında ürün silinmiş olabilir (eşzamanlılık) → yine NotFound.
        var updated = await repository.UpdateAsync(id, request.Name, request.Price, request.Stock, cancellationToken);

        if (!updated)
        {
            return NotFound();
        }

        // 4) Başarı → TempData + PRG deseni.
        TempData["Success"] = $"'{request.Name}' güncellendi.";

        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Silme → başarıda listeye yönlendir, yoksa NotFound.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(id, cancellationToken);

        if (!deleted)
        {
            return NotFound();
        }

        TempData["Success"] = "Ürün silindi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Yalnızca yöneticilerin görebildiği sayfa.
    /// ClaimsPrincipal testinde kullanacağız.
    /// </summary>
    [HttpGet]
    public IActionResult AdminPanel()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Challenge();
        }

        if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        return View(model: User.Identity.Name);
    }
}

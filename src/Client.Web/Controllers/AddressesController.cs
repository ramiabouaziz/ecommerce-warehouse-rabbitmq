namespace OnlineStore.Web.Controllers;
[Authorize(Roles = "Customer")]
public sealed class AddressesController(IAddressService addresses) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet] public async Task<IActionResult> Index(CancellationToken ct) => View(await addresses.ListAsync(UserId, ct));
    [HttpGet] public IActionResult Create() => View("Edit", new AddressVm());
    [HttpGet] public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var a = await addresses.GetAsync(UserId, id, ct); if (a is null) return NotFound();
        return View(new AddressVm { Id = a.Id, Label = a.Label, Recipient = a.Recipient, Phone = a.Phone, Line1 = a.Line1,
            Line2 = a.Line2, City = a.City, Region = a.Region, PostalCode = a.PostalCode, Country = a.Country, IsDefault = a.IsDefault });
    }
    [HttpPost] public async Task<IActionResult> Save(AddressVm model, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Edit", model);
        try { await addresses.SaveAsync(UserId, model, ct); TempData["Success"] = "Address saved."; return RedirectToAction(nameof(Index)); }
        catch (StoreException ex) { ModelState.AddModelError("", ex.Message); return View("Edit", model); }
    }
    [HttpPost] public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    { try { await addresses.DeleteAsync(UserId, id, ct); TempData["Success"] = "Address removed."; } catch (StoreException ex) { TempData["Error"] = ex.Message; } return RedirectToAction(nameof(Index)); }
    [HttpPost] public async Task<IActionResult> SetDefault(Guid id, CancellationToken ct)
    { try { await addresses.SetDefaultAsync(UserId, id, ct); TempData["Success"] = "Default address updated."; } catch (StoreException ex) { TempData["Error"] = ex.Message; } return RedirectToAction(nameof(Index)); }
}

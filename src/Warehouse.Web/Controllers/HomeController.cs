using Microsoft.AspNetCore.Mvc;

namespace Warehouse.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => Content("Warehouse app is running");
}

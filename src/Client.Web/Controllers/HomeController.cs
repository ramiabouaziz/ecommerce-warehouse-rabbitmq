using Microsoft.AspNetCore.Mvc;

namespace Client.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => Content("Client app is running");
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Controllers;

[Authorize]
public class CheckoutController(IConfiguration config) : Controller
{
    public IActionResult Index(int productId)
    {
        ViewBag.ProductId = productId;
        ViewBag.AllowSimulation = config.GetValue<bool>("Payments:AllowSimulation");
        return View();
    }
}

[Authorize]
public class OrdersController : Controller
{
    public IActionResult Index() => View();
}

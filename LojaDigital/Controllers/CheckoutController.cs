using Microsoft.AspNetCore.Mvc;

namespace LojaDigital.Controllers;

public class CheckoutController(IConfiguration config) : Controller
{
    public IActionResult Index(int productId)
    {
        ViewBag.ProductId = productId;
        ViewBag.AllowSimulation = config.GetValue<bool>("Payments:AllowSimulation");
        return View();
    }
}

public class OrdersController : Controller
{
    public IActionResult Index() => View();
}

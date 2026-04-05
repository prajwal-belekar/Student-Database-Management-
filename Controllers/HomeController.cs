using Microsoft.AspNetCore.Mvc;
using StudentWebDMS.Services;

namespace StudentWebDMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly StudentService _svc;
        public HomeController(StudentService svc) => _svc = svc;

        public IActionResult Index()
        {
            var stats = _svc.GetStats();
            return View(stats);
        }
    }
}

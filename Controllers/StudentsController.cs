using Microsoft.AspNetCore.Mvc;
using StudentWebDMS.Models;
using StudentWebDMS.Services;

namespace StudentWebDMS.Controllers
{
    public class StudentsController : Controller
    {
        private readonly StudentService _svc;

        public StudentsController(StudentService svc)
        {
            _svc = svc;
        }

        // GET /Students
        public IActionResult Index(string? q, string? course, int? year, double? minGpa, double? maxGpa, string? sort)
        {
            var students = _svc.Search(q, course, year, minGpa, maxGpa, sort);
            ViewBag.Query   = q;
            ViewBag.Course  = course;
            ViewBag.Year    = year;
            ViewBag.MinGpa  = minGpa;
            ViewBag.MaxGpa  = maxGpa;
            ViewBag.Sort    = sort;
            ViewBag.Courses = _svc.GetAllCourses();
            return View(students);
        }

        // GET /Students/Details/STU1001
        public IActionResult Details(string id)
        {
            var s = _svc.GetById(id);
            if (s == null) return NotFound();
            return View(s);
        }

        // GET /Students/Create
        public IActionResult Create()
        {
            ViewBag.NextId = _svc.GenerateId();
            return View(new Student());
        }

        // POST /Students/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Student student, string subjectsRaw)
        {
            if (!string.IsNullOrWhiteSpace(subjectsRaw))
                student.Subjects = subjectsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

            if (!ModelState.IsValid)
            {
                ViewBag.NextId = _svc.GenerateId();
                return View(student);
            }

            var (ok, msg) = _svc.Add(student);
            TempData[ok ? "Success" : "Error"] = msg;
            return ok ? RedirectToAction(nameof(Index)) : View(student);
        }

        // GET /Students/Edit/STU1001
        public IActionResult Edit(string id)
        {
            var s = _svc.GetById(id);
            if (s == null) return NotFound();
            ViewBag.SubjectsRaw = string.Join(", ", s.Subjects);
            return View(s);
        }

        // POST /Students/Edit/STU1001
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Student student, string subjectsRaw)
        {
            if (!string.IsNullOrWhiteSpace(subjectsRaw))
                student.Subjects = subjectsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

            if (!ModelState.IsValid)
            {
                ViewBag.SubjectsRaw = subjectsRaw;
                return View(student);
            }

            var (ok, msg) = _svc.Update(student);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Index));
        }

        // POST /Students/Delete/STU1001
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(string id)
        {
            var (ok, msg) = _svc.Delete(id);
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Index));
        }

        // GET /Students/ExportCsv
        public IActionResult ExportCsv()
        {
            var bytes = _svc.ExportToCsvBytes();
            if (bytes.Length == 0)
            {
                TempData["Error"] = "Failed to export CSV.";
                return RedirectToAction(nameof(Index));
            }

            return File(bytes, "text/csv", $"students_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        // GET /Students/GetAll (API for JS)
        [HttpGet]
        public IActionResult GetAll()
        {
            return Json(_svc.GetAll());
        }

        // GET /Students/GetById/STU1001 (API for edit drawer)
        [HttpGet]
        public IActionResult GetById(string id)
        {
            var s = _svc.GetById(id);
            if (s == null) return NotFound();
            return Json(s);
        }
    }
}

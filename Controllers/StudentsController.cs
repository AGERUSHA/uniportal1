using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniPortal.Domain;
using UniPortal.Infrastructure;
using UniPortal.Persistence;
using UniPortal.ViewModels;

namespace UniPortal.Controllers;

/// <summary>
/// Студенттер: тізім (іздеу + беттеу), профиль, қосу/өзгерту/жою.
/// Көру — кез келген кірген пайдаланушы; өзгерту — тек Admin (тексеру серверде).
/// </summary>
[Authorize]
public class StudentsController : Controller
{
    private const int PageSize = 5;
    private const long UploadRequestLimit = 10 * 1024 * 1024; // сұраныс шегі; сурет шегі (2 МБ) бөлек тексеріледі

    private readonly UniPortalDbContext _db;
    private readonly IAvatarStore _avatars;
    private readonly ILogger<StudentsController> _log;

    public StudentsController(UniPortalDbContext db, IAvatarStore avatars, ILogger<StudentsController> log)
    {
        _db = db;
        _avatars = avatars;
        _log = log;
    }

    // GET /Students?q=...&page=2
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        IQueryable<Student> query = _db.Students.AsNoTracking();

        var term = q?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var key = term.ToLowerInvariant();
            query = query.Where(s => s.SearchKey.Contains(key)); // аты + тегі + мамандығы
        }

        // Тұрақты рет: алдымен тегі, тегі бірдей болса Id бойынша
        var result = await query.OrderBy(s => s.LastName).ThenBy(s => s.Id).ToPagedAsync(page, PageSize);
        return View(new StudentListViewModel { Result = result, Q = term });
    }

    public async Task<IActionResult> Details(int id)
    {
        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = Roles.Admin)]
    public IActionResult Create() => View("Form", new StudentFormInput());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    [RequestSizeLimit(UploadRequestLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadRequestLimit)]
    public async Task<IActionResult> Create(StudentFormInput input)
    {
        CheckAvatar(input);
        if (!ModelState.IsValid) return View("Form", input); // қате болса студент сақталмайды

        var student = new Student();
        input.ApplyTo(student);
        if (input.Avatar is not null)
            student.ProfileImagePath = await _avatars.SaveAsync(input.Avatar);

        _db.Students.Add(student);
        await _db.SaveChangesAsync();
        TempData["Flash"] = $"{student.DisplayName} тізімге қосылды.";
        return RedirectToAction(nameof(Details), new { id = student.Id });
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await _db.Students.FindAsync(id);
        return student is null ? NotFound() : View("Form", StudentFormInput.From(student));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    [RequestSizeLimit(UploadRequestLimit), RequestFormLimits(MultipartBodyLengthLimit = UploadRequestLimit)]
    public async Task<IActionResult> Edit(int id, StudentFormInput input)
    {
        var student = await _db.Students.FindAsync(id);
        if (student is null) return NotFound();

        CheckAvatar(input);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            input.CurrentImagePath = student.ProfileImagePath;
            return View("Form", input);
        }

        input.ApplyTo(student);
        if (input.Avatar is not null)
        {
            var old = student.ProfileImagePath;
            student.ProfileImagePath = await _avatars.SaveAsync(input.Avatar);
            _avatars.Remove(old);
        }

        await _db.SaveChangesAsync();
        TempData["Flash"] = "Өзгерістер сақталды.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        return student is null ? NotFound() : View(student);
    }

    [HttpPost, ActionName(nameof(Delete)), ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> DeletePost(int id)
    {
        var student = await _db.Students.FindAsync(id);
        if (student is not null)
        {
            _db.Students.Remove(student);
            await _db.SaveChangesAsync();
            _avatars.Remove(student.ProfileImagePath);
            TempData["Flash"] = $"{student.DisplayName} өшірілді.";
        }
        return RedirectToAction(nameof(Index));
    }

    private void CheckAvatar(StudentFormInput input)
    {
        if (input.Avatar is null) return;
        var error = _avatars.Validate(input.Avatar);
        if (error is null) return;

        ModelState.AddModelError(nameof(StudentFormInput.Avatar), error);
        _log.LogWarning("Аватар қабылданбады: {Name} ({Size} байт) — {Error}", input.Avatar.FileName, input.Avatar.Length, error);
    }
}

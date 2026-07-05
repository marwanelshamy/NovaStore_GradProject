using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NovaStore.Data;
using NovaStore.Models;
using NovaStore.ViewModels.Admin;

namespace NovaStore.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    public class AdminCollectionController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _environment;
        public AdminCollectionController(
    ApplicationDbContext db,
    IWebHostEnvironment environment)
        {
            _db = db;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var collections = await _db.Collections
                .OrderByDescending(c => c.Year)
                .Select(c => new
                {
                    c.Id,
                    c.Name,
                    c.Season,
                    c.Year,
                    c.IsActive,
                    c.IsCurrent,
                    ProductCount = c.Products.Count
                })
                .ToListAsync();

            return View(collections);
        }

        public IActionResult Create()
        {
            return View(new AdminCollectionFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCollectionFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Save uploaded image
            string? imageName = null;

            if (model.CoverImage != null)
            {
                imageName = Guid.NewGuid().ToString() +
                            Path.GetExtension(model.CoverImage.FileName);

                var folder = Path.Combine(_environment.WebRootPath, "images", "collections");

                Directory.CreateDirectory(folder);

                var filePath = Path.Combine(folder, imageName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await model.CoverImage.CopyToAsync(stream);
            }

            // If this one is marked "Current", un-mark any other current collection first
            if (model.IsCurrent)
            {
                var currentOnes = await _db.Collections.Where(c => c.IsCurrent).ToListAsync();
                foreach (var c in currentOnes)
                    c.IsCurrent = false;
            }

            _db.Collections.Add(new Collection
            {
                Name = model.Name,
                Slug = model.Slug,
                Season = model.Season,
                Year = model.Year,
                Description = model.Description,

                // Save the uploaded image filename
                CoverImageFileName = imageName,

                IsActive = model.IsActive,
                IsCurrent = model.IsCurrent
            });

            await _db.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(int id)
        {
            var collection = await _db.Collections.FindAsync(id);
            if (collection == null) return NotFound();

            return View(new AdminCollectionFormViewModel
            {
                Id = collection.Id,
                Name = collection.Name,
                Slug = collection.Slug,
                Season = collection.Season,
                Year = collection.Year,
                Description = collection.Description,
                CoverImageFileName = collection.CoverImageFileName,
                IsActive = collection.IsActive,
                IsCurrent = collection.IsCurrent
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminCollectionFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var collection = await _db.Collections.FindAsync(model.Id);

            if (collection == null)
                return NotFound();

            // Upload new image if selected
            if (model.CoverImage != null)
            {
                string imageName = Guid.NewGuid().ToString() +
                                   Path.GetExtension(model.CoverImage.FileName);

                var folder = Path.Combine(_environment.WebRootPath, "images", "collections");

                Directory.CreateDirectory(folder);

                var filePath = Path.Combine(folder, imageName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.CoverImage.CopyToAsync(stream);
                }

                // Delete old image (optional)
                if (!string.IsNullOrEmpty(collection.CoverImageFileName))
                {
                    var oldImage = Path.Combine(folder, collection.CoverImageFileName);

                    if (System.IO.File.Exists(oldImage))
                        System.IO.File.Delete(oldImage);
                }

                collection.CoverImageFileName = imageName;
            }

            if (model.IsCurrent && !collection.IsCurrent)
            {
                var currentOnes = await _db.Collections
                    .Where(c => c.IsCurrent && c.Id != model.Id)
                    .ToListAsync();

                foreach (var c in currentOnes)
                    c.IsCurrent = false;
            }

            collection.Name = model.Name;
            collection.Slug = model.Slug;
            collection.Season = model.Season;
            collection.Year = model.Year;
            collection.Description = model.Description;
            collection.IsActive = model.IsActive;
            collection.IsCurrent = model.IsCurrent;

            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hasProducts = await _db.Products.AnyAsync(p => p.CollectionId == id);
            if (hasProducts)
            {
                TempData["Error"] = "Cannot delete a collection that still has products. Move or delete those products first.";
                return RedirectToAction("Index");
            }

            var collection = await _db.Collections.FindAsync(id);
            if (collection != null)
            {
                _db.Collections.Remove(collection);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction("Index");
        }
    }
}
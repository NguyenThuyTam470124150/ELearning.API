using System.Text.RegularExpressions;
using ELearning.API.Data;
using ELearning.API.Models.DTOs;
using ELearning.API.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _context.Categories
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                CourseCount = c.Courses.Count(course => course.Status == "Published")
            })
            .OrderBy(c => c.Name)
            .ToListAsync();

        return Ok(categories);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateCategoryDto dto)
    {
        var slug = GenerateSlug(dto.Name);
        if (await _context.Categories.AnyAsync(c => c.Slug == slug))
            slug = $"{slug}-{Random.Shared.Next(100, 999)}";

        var category = new Category
        {
            Name = dto.Name.Trim(),
            Slug = slug,
            Description = dto.Description.Trim()
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
        return StatusCode(201, category);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateCategoryDto dto)
    {
        var category = await _context.Categories.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy danh mục.");

        category.Name = dto.Name.Trim();
        category.Description = dto.Description.Trim();
        await _context.SaveChangesAsync();
        return Ok(category);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories
            .Include(c => c.Courses)
            .FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new KeyNotFoundException("Không tìm thấy danh mục.");

        if (category.Courses.Any())
            return BadRequest(new { message = "Không thể xóa danh mục đang có khóa học." });

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        return Ok(new { message = "Đã xóa danh mục thành công." });
    }

    private static string GenerateSlug(string text)
    {
        var slug = text.ToLowerInvariant().Trim();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        return string.IsNullOrWhiteSpace(slug) ? $"cat-{Guid.NewGuid():N}"[..12] : slug;
    }
}

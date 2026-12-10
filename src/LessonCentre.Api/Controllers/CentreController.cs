using LessonCentre.Api.Contracts;
using LessonCentre.Api.Data;
using LessonCentre.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/centre")]
public class CentreController : ControllerBase
{
    private readonly AppDbContext _db;

    public CentreController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<CentreDto>> Get()
    {
        var centre = await _db.Centres
            .Include(c => c.FeatureFlags)
            .FirstOrDefaultAsync(c => c.Id == _db.CurrentCentreId);

        if (centre is null)
        {
            return NotFound();
        }

        return ToDto(centre);
    }

    private static CentreDto ToDto(Centre c) => new(
        c.Id,
        c.Name,
        c.Slug,
        c.Phone,
        c.Address,
        c.Currency,
        DateOnly.FromDateTime(DateTime.Today),
        c.FeatureFlags
            .OrderBy(f => f.Id)
            .Select(f => new FeatureFlagDto(f.Key, f.Label, f.Enabled))
            .ToList());
}

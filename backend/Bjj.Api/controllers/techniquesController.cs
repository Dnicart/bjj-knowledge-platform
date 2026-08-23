using Bjj.Api.Data;
using Bjj.Api.Messaging;
using Bjj.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bjj.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TechniquesController : ControllerBase
{
    private const int MaxPageSize = 100;

    private readonly BjjDbContext _context;
    private readonly IEventPublisher _events;

    public TechniquesController(BjjDbContext context, IEventPublisher events)
    {
        _context = context;
        _events = events;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Technique>>> GetTechniques(
        [FromQuery] string? category,
        [FromQuery] string? giType,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken cancellationToken = default)
    {
        skip = Math.Max(skip, 0);
        take = Math.Clamp(take, 1, MaxPageSize);

        var query = _context.Techniques.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(t => t.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(giType))
        {
            query = query.Where(t => t.GiType == giType);
        }

        var techniques = await query
            .OrderBy(t => t.Name)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        // #region agent log
        try
        {
            System.IO.File.AppendAllText(
                @"F:\moveSet_Project\debug-2d38ba.log",
                System.Text.Json.JsonSerializer.Serialize(new
                {
                    sessionId = "2d38ba",
                    hypothesisId = "H4",
                    location = "TechniquesController.cs:GetTechniques",
                    message = "Techniques query executed",
                    data = new { category, giType, skip, take, count = techniques.Count },
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                }) + Environment.NewLine);
        }
        catch { }
        // #endregion

        return Ok(techniques);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Technique>> GetTechnique(int id, CancellationToken cancellationToken)
    {
        var technique = await _context.Techniques
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        return technique is null ? NotFound() : Ok(technique);
    }

    [HttpPost]
    public async Task<ActionResult<Technique>> CreateTechnique(
        Technique technique,
        CancellationToken cancellationToken)
    {
        technique.Id = 0;
        technique.CreatedAt = DateTime.UtcNow;

        // Writes must be tracked even though list queries use NoTracking by default.
        _context.Techniques.Add(technique);
        await _context.SaveChangesAsync(cancellationToken);

        await _events.PublishAsync(
            new TechniqueChangedEvent("Created", technique.Id, technique.Name, DateTime.UtcNow),
            cancellationToken);

        return CreatedAtAction(nameof(GetTechnique), new { id = technique.Id }, technique);
    }
}

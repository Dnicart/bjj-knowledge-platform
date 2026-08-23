namespace Bjj.Api.Models;

public class Technique
{
    public int Id { get; set; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public required string Category { get; set; }

    public required string StartingPosition { get; set; }

    public string? EndingPosition { get; set; }

    public required string GiType { get; set; }

    public string? Difficulty { get; set; }

    public string? VideoUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
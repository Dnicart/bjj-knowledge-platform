using Bjj.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Bjj.Api.Data;

public class BjjDbContext : DbContext
{
    public BjjDbContext(DbContextOptions<BjjDbContext> options)
        : base(options)
    {
    }

    public DbSet<Technique> Techniques => Set<Technique>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Technique>(entity =>
        {
            entity.Property(t => t.Name).HasMaxLength(200);
            entity.Property(t => t.Category).HasMaxLength(64);
            entity.Property(t => t.StartingPosition).HasMaxLength(100);
            entity.Property(t => t.EndingPosition).HasMaxLength(100);
            entity.Property(t => t.GiType).HasMaxLength(32);
            entity.Property(t => t.Difficulty).HasMaxLength(32);
            entity.Property(t => t.VideoUrl).HasMaxLength(500);
            entity.Property(t => t.CreatedAt).HasDefaultValueSql("now() AT TIME ZONE 'utc'");

            entity.HasIndex(t => t.Name);
            entity.HasIndex(t => t.Category);
            entity.HasIndex(t => t.GiType);
            entity.HasIndex(t => t.StartingPosition);
        });
    }
}

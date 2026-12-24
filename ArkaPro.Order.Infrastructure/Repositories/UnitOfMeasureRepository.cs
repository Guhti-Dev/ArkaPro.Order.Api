using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.UnitOfMeasure;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class UnitOfMeasureRepository : IUnitOfMeasureRepository
{
    private readonly AppDbContext _context;

    public UnitOfMeasureRepository(AppDbContext context) => _context = context;

    public async Task<List<UnitOfMeasure>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _context.UnitsOfMeasure.OrderBy(u => u.Name).ToListAsync(cancellationToken);

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.UnitsOfMeasure.AnyAsync(u => u.Id == id, cancellationToken);
}

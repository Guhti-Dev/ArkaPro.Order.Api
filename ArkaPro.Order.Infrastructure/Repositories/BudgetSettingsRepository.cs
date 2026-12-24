using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class BudgetSettingsRepository : IBudgetSettingsRepository
{
    private readonly AppDbContext _context;

    public BudgetSettingsRepository(AppDbContext context) => _context = context;

    public async Task<BudgetSettings?> GetSettingsAsync(Guid businessId, CancellationToken cancellationToken = default)
        => await _context.BudgetSettings.FirstOrDefaultAsync(s => s.BusinessId == businessId, cancellationToken);

    public async Task<CommercialTerms?> GetTermsAsync(Guid businessId, CancellationToken cancellationToken = default)
        => await _context.CommercialTerms.FirstOrDefaultAsync(t => t.BusinessId == businessId, cancellationToken);

    public async Task AddAsync(BudgetSettings settings, CancellationToken cancellationToken = default)
        => await _context.BudgetSettings.AddAsync(settings, cancellationToken);

    public async Task AddAsync(CommercialTerms terms, CancellationToken cancellationToken = default)
        => await _context.CommercialTerms.AddAsync(terms, cancellationToken);
}

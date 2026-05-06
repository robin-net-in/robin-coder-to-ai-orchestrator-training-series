using System.Linq.Expressions;
using MealPlanner.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MealPlanner.Api.Repositories;

public class Repository<T> : IRepository<T> where T : class
{
    private readonly PlannerDbContext _db;
    private readonly DbSet<T> _set;

    public Repository(PlannerDbContext db)
    {
        _db = db;
        _set = db.Set<T>();
    }

    public IQueryable<T> Query() => _set.AsQueryable();

    public Task<T?> GetAsync(params object[] keys) => _set.FindAsync(keys).AsTask();

    public async Task<IReadOnlyList<T>> ListAsync(
        Expression<Func<T, bool>>? predicate = null,
        CancellationToken ct = default)
    {
        var q = predicate is null ? _set.AsQueryable() : _set.Where(predicate);
        return await q.ToListAsync(ct);
    }

    public Task AddAsync(T entity, CancellationToken ct = default) =>
        _set.AddAsync(entity, ct).AsTask();

    public void Update(T entity) => _set.Update(entity);

    public void Remove(T entity) => _set.Remove(entity);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => _db.SaveChangesAsync(ct);
}

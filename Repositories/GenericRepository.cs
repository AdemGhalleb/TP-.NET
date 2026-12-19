using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace TP1.Repositories;

public class GenericRepository<T, TContext> : IGenericRepository<T, TContext>
    where T : class
    where TContext : DbContext
{
    protected readonly TContext Context;
    protected readonly DbSet<T> Set;

    public GenericRepository(TContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();
    public Task<T?> GetByIdAsync(object id) => Set.FindAsync(id).AsTask();
    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        Set.AsNoTracking().Where(predicate).ToListAsync();
    public async Task AddAsync(T entity) => await Set.AddAsync(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);
    public IQueryable<T> Query() => Set;
    public Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
}

using System.Linq.Expressions;
using MediaVault.Data.Models.Contracts;
using MediaVault.Data.Repository.Contracts;
using Microsoft.EntityFrameworkCore;

namespace MediaVault.Data.Repository;

public class EfRepository<T> : IRepository<T> where T : class
{
    public EfRepository(ApplicationDbContext dbContext)
    {
        this.DbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        this.DbSet = this.DbContext.Set<T>();
    }

    protected ApplicationDbContext DbContext { get; }

    protected DbSet<T> DbSet { get; }

    public virtual IQueryable<T> GetAll()
        => this.DbSet.AsNoTracking();

    public virtual IQueryable<T> GetAllAttached()
        => this.DbSet;

    public virtual async Task<T?> GetByIdAsync(object id)
        => await this.DbSet.FindAsync(id);

    public virtual async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        => await this.DbSet.FirstOrDefaultAsync(predicate);

    public virtual async Task AddAsync(T entity)
        => await this.DbSet.AddAsync(entity);

    public virtual async Task AddRangeAsync(IEnumerable<T> entities)
        => await this.DbSet.AddRangeAsync(entities);

    public virtual void Update(T entity)
    {
        var entry = this.DbContext.Entry(entity);
        if (entry.State == EntityState.Detached)
        {
            this.DbSet.Attach(entity);
        }

        entry.State = EntityState.Modified;
    }

    public virtual void Delete(T entity)
        => this.DbSet.Remove(entity);

    public virtual void DeleteLogical(T entity)
    {
        if (entity is not IDeletableEntity deletableEntity)
        {
            throw new InvalidOperationException(
                $"Entity type '{typeof(T).Name}' does not implement {nameof(IDeletableEntity)} and cannot be soft-deleted.");
        }

        deletableEntity.IsDeleted = true;
        this.Update(entity);
    }

    public virtual Task<int> SaveChangesAsync()
        => this.DbContext.SaveChangesAsync();
}
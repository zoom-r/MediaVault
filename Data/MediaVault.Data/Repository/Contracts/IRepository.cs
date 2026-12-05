using System.Linq.Expressions;

namespace MediaVault.Data.Repository.Contracts;

public interface IRepository<T> where T : class
{
    IQueryable<T> GetAll();

    IQueryable<T> GetAllAttached();

    Task<T?> GetByIdAsync(object id);

    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate);

    Task AddAsync(T entity);

    Task AddRangeAsync(IEnumerable<T> entities);

    void Update(T entity);

    void Delete(T entity);

    void DeleteLogical(T entity);

    Task<int> SaveChangesAsync();
}
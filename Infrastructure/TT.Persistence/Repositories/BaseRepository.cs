using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TT.Contract.Repositories;
using TT.Domain.Entities.Common;
using TT.Domain.Enums;
using TT.Domain.Utilities;
using TT.Persistence.ContextClasses;

namespace TT.Persistence.Repositories
{
    public class BaseRepository<T> : IRepository<T> where T : class, IEntity
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public BaseRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public virtual async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FirstOrDefaultAsync(x => x.Id == id);
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet.AsNoTracking().ToListAsync();
        }

        public virtual async Task<IPagedResult<T>> GetAllAsync(int page, int pageSize)
        {
            IQueryable<T> query = _dbSet.AsNoTracking();

            int totalCount = await query.CountAsync();

            List<T> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<T>(items, totalCount, page, pageSize);
        }

        public virtual async Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AsNoTracking().Where(predicate).ToListAsync();
        }

        public virtual async Task<IPagedResult<T>> GetPagedAsync(int page, int pageSize, Expression<Func<T, bool>>? filter = null)
        {
            IQueryable<T> query = _dbSet.AsNoTracking();

            if (filter != null)
                query = query.Where(filter);

            int totalCount = await query.CountAsync();

            List<T> items = await query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<T>(items, totalCount, page, pageSize);
        }

        public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.FirstOrDefaultAsync(predicate);
        }

        public async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AnyAsync(predicate);
        }

        public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        {
            IQueryable<T> query = _dbSet;
            if (predicate != null)
                query = query.Where(predicate);
            return await query.CountAsync();
        }

        public async Task AddAsync(T entity)
        {
            entity.CreatedDate = TTDateTime.Now;
            entity.Status = DataStatus.Inserted;
            await _dbSet.AddAsync(entity);
        }

        public void Update(T entity)
        {
            entity.UpdatedDate = TTDateTime.Now;
            entity.Status = DataStatus.Updated;
            _dbSet.Update(entity);
        }

        public void Delete(T entity)
        {
            entity.PassiveDate = TTDateTime.Now;
            entity.Status = DataStatus.Passive;
            _dbSet.Update(entity);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Domain.Entities;

namespace TT.Contract.Repositories
{
    public interface ITenantRepository:IRepository<Tenant>
    {
        Task<string?> GetSlugAsync(int tenantId);
    }
}

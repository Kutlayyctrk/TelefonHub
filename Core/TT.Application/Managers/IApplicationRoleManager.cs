using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.ApplicationRole;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IApplicationRoleManager:IManager<ApplicationRole,ApplicationRoleCreateDto,ApplicationRoleUpdateDto,ApplicationRoleDeleteDto,ApplicationRoleReadDto>
    {
    }
}

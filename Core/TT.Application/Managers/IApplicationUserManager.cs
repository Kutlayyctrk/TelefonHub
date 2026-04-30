using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.ApplicationUser;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IApplicationUserManager:IManager<ApplicationUser,ApplicationUserCreateDto,ApplicationUserUpdateDto,ApplicationUserDeleteDto,ApplicationUserReadDto>
    {
    }
}

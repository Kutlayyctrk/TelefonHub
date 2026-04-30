using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.PartCategory;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IPartCategoryManager:IManager<PartCategory,PartCategoryCreateDto,PartCategoryUpdateDto,PartCategoryDeleteDto,PartCategoryReadDto>
    {
    }
}

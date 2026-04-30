using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.DeviceBrand;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IDeviceBrandManager:IManager<DeviceBrand,DeviceBrandCreateDto,DeviceBrandUpdateDto,DeviceBrandDeleteDto,DeviceBrandReadDto>
    {
    }
}

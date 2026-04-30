using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TT.Application.DTOs.DeviceModel;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface IDeviceModelManager:IManager<DeviceModel,DeviceModelCreateDto,DeviceModelUpdateDto,DeviceModelDeleteDto,DeviceModelReadDto>
    {
    }
}

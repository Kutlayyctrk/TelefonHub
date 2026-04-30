namespace TT.Application.DTOs.Device
{
    public static class DeviceReadDtoExtensions
    {
        /// <summary>
        /// Maps all properties from DeviceReadDto to DeviceUpdateDto.
        /// Callers can override specific properties after calling this method.
        /// </summary>
        public static DeviceUpdateDto ToUpdateDto(this DeviceReadDto source)
        {
            return new DeviceUpdateDto
            {
                Id = source.Id,
                BrandId = source.BrandId,
                ModelId = source.ModelId,
                IMEI = source.IMEI,
                Condition = source.Condition,
                Category = source.Category,
                CustomModelName = source.CustomModelName,
                PurchasePrice = source.PurchasePrice,
                SalePrice = source.SalePrice,
                IsSold = source.IsSold,
                IsSecondHand = source.IsSecondHand,
                SoldDate = source.SoldDate,
                BuyerName = source.BuyerName,
                BuyerPhone = source.BuyerPhone,
                SellerName = source.SellerName,
                SellerAddress = source.SellerAddress,
                IdentityFrontPhotoUrl = source.IdentityFrontPhotoUrl,
                IdentityBackPhotoUrl = source.IdentityBackPhotoUrl,
                HasInvoice = source.HasInvoice,
                Storage = source.Storage,
                BatteryPercentage = source.BatteryPercentage,
                HasBox = source.HasBox,
                Color = source.Color,
                HasWarranty = source.HasWarranty,
                WarrantyEndDate = source.WarrantyEndDate,
                Origin = source.Origin,
                DevicePhoto1Url = source.DevicePhoto1Url,
                DevicePhoto2Url = source.DevicePhoto2Url,
                BarcodeNumber = source.BarcodeNumber,
                PaymentType = source.PaymentType,
                VatPercent = source.VatPercent,
                CommissionPercent = source.CommissionPercent,
                VatAmount = source.VatAmount,
                CommissionAmount = source.CommissionAmount,
                AdditionalCost = source.AdditionalCost,
                Notes = source.Notes
            };
        }
    }
}

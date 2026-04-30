using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TT.Application.DTOs.Label;
using TT.Application.Enums;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class LabelService : ILabelService
    {
        private const int ColumnsPerPage = 3;
        private const int RowsPerPage = 6;
        private const int LabelsPerPage = 18;

        // Label size in mm
        private const float LabelWidthMm = 63.5f;
        private const float LabelHeightMm = 46.6f;

        // A4 margins to center the label grid
        private const float PageMarginLeftMm = 7.2f;
        private const float PageMarginTopMm = 15.1f;
        private const float ColumnGapMm = 2.5f;
        private const float RowGapMm = 0f;

        private readonly IBarcodeService _barcodeService;

        public LabelService(IBarcodeService barcodeService)
        {
            _barcodeService = barcodeService;
        }

        public byte[] GenerateLabelPdf(LabelDataDto labelData, int quantity)
        {
            if (quantity < 1) quantity = 1;

            var code128Bytes = _barcodeService.GenerateCode128Image(labelData.BarcodeNumber, 600, 150);

            var document = Document.Create(container =>
            {
                int totalPages = (int)Math.Ceiling((double)quantity / LabelsPerPage);

                for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
                {
                    int labelsOnThisPage = Math.Min(LabelsPerPage, quantity - (pageIndex * LabelsPerPage));

                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.MarginLeft(PageMarginLeftMm, Unit.Millimetre);
                        page.MarginTop(PageMarginTopMm, Unit.Millimetre);
                        page.MarginRight(0);
                        page.MarginBottom(0);

                        page.Content().Column(column =>
                        {
                            int labelIndex = 0;
                            for (int row = 0; row < RowsPerPage && labelIndex < labelsOnThisPage; row++)
                            {
                                if (row > 0 && RowGapMm > 0)
                                    column.Item().Height(RowGapMm, Unit.Millimetre);

                                column.Item().Row(rowContainer =>
                                {
                                    for (int col = 0; col < ColumnsPerPage && labelIndex < labelsOnThisPage; col++)
                                    {
                                        if (col > 0)
                                            rowContainer.ConstantItem(ColumnGapMm, Unit.Millimetre);

                                        rowContainer.ConstantItem(LabelWidthMm, Unit.Millimetre)
                                            .Height(LabelHeightMm, Unit.Millimetre)
                                            .Border(0.1f)
                                            .BorderColor(Colors.Grey.Lighten3)
                                            .Padding(1.5f, Unit.Millimetre)
                                            .Element(c => RenderLabel(c, labelData, code128Bytes));

                                        labelIndex++;
                                    }
                                });
                            }
                        });
                    });
                }
            });

            return document.GeneratePdf();
        }

        private static void RenderLabel(
            IContainer container,
            LabelDataDto data,
            byte[] code128Bytes)
        {
            container.Column(col =>
            {
                col.Spacing(0.5f, Unit.Millimetre);

                // TOP SECTION: Code 128 barcode + barcode number text
                col.Item().AlignCenter().Height(12, Unit.Millimetre)
                    .Image(code128Bytes).FitArea();

                col.Item().AlignCenter()
                    .Text(data.BarcodeNumber)
                    .FontSize(5.5f).FontFamily("Lato");

                // MIDDLE SECTION: Product-specific info
                col.Item().Element(c => RenderProductInfo(c, data));

                // BOTTOM SECTION: branding
                string brandingText = !string.IsNullOrWhiteSpace(data.CompanyName) ? data.CompanyName : "yourdomain.com";
                col.Item().AlignCenter().PaddingTop(1, Unit.Millimetre)
                    .Text(brandingText)
                    .FontSize(6).FontFamily("Lato").Bold();
            });
        }

        private static void RenderProductInfo(IContainer container, LabelDataDto data)
        {
            container.PaddingVertical(0.3f, Unit.Millimetre).Column(col =>
            {
                col.Spacing(0.2f, Unit.Millimetre);

                switch (data.ProductType)
                {
                    case LabelProductType.SifirCihaz:
                        RenderLine(col, $"{data.BrandName} {data.ModelName}");
                        RenderLine(col, data.Category ?? "");
                        RenderPriceLine(col, data.SalePrice);
                        RenderLine(col, "Durum: Sifir");
                        break;

                    case LabelProductType.IkinciElCihaz:
                        RenderLine(col, $"{data.BrandName} {data.ModelName}");
                        RenderLine(col, $"Durum: {data.Condition}");
                        RenderPriceLine(col, data.SalePrice);
                        string warrantyA4 = data.WarrantyEndDate.HasValue
                            ? $"Garanti: {data.WarrantyEndDate.Value:dd.MM.yyyy}"
                            : "Garanti: Yok";
                        RenderLine(col, $"Fatura: {(data.HasInvoice ? "Var" : "Yok")}  {warrantyA4}");
                        break;

                    case LabelProductType.Aksesuar:
                        RenderLine(col, data.ProductName ?? "");
                        RenderLine(col, data.CategoryName ?? "");
                        RenderPriceLine(col, data.SalePrice);
                        RenderLine(col, $"Stok Kodu: {data.BarcodeNumber}");
                        break;

                    case LabelProductType.YedekParca:
                        RenderLine(col, data.ProductName ?? "");
                        RenderLine(col, data.CategoryName ?? "");
                        RenderPriceLine(col, data.SalePrice);
                        RenderLine(col, $"Stok Kodu: {data.BarcodeNumber}");
                        break;

                    case LabelProductType.Tamir:
                        RenderLine(col, $"{data.BrandName} {data.ModelName}");
                        var customerLineA4 = string.IsNullOrWhiteSpace(data.CustomerPhone)
                            ? $"Musteri: {data.CustomerName}"
                            : $"Musteri: {data.CustomerName} - {data.CustomerPhone}";
                        RenderLine(col, customerLineA4);
                        var faultText = data.FaultDescription ?? "";
                        var faultLine1 = faultText.Length > 40 ? faultText[..40] : faultText;
                        var faultLine2 = faultText.Length > 40 ? faultText[40..Math.Min(80, faultText.Length)] : "";
                        RenderLine(col, $"Ariza: {faultLine1}");
                        if (!string.IsNullOrEmpty(faultLine2))
                            RenderLine(col, $"       {faultLine2}");
                        RenderLine(col, $"Ucret: {data.SalePrice:N2} TL");
                        break;
                }
            });
        }

        private static void RenderLine(ColumnDescriptor col, string text)
        {
            col.Item().Text(text).FontSize(5.5f).FontFamily("Lato");
        }

        private static void RenderPriceLine(ColumnDescriptor col, decimal price)
        {
            col.Item().Text($"Fiyat: {price:N2} TL").FontSize(6).Bold().FontFamily("Lato");
        }

        #region Thermal Format

        public byte[] GenerateLabelPdf(LabelDataDto labelData, int quantity, LabelFormat format)
        {
            if (format == LabelFormat.A4)
                return GenerateLabelPdf(labelData, quantity);

            if (quantity < 1) quantity = 1;

            float pageWidthMm = format == LabelFormat.Thermal58mm ? 48f : 72f;
            float barcodeHeightMm = format == LabelFormat.Thermal58mm ? 13f : 15f;
            float fontSize = format == LabelFormat.Thermal58mm ? 7f : 8f;
            float fontSizeSmall = format == LabelFormat.Thermal58mm ? 6f : 7f;
            float priceFontSize = format == LabelFormat.Thermal58mm ? 8f : 9.5f;
            float paddingMm = format == LabelFormat.Thermal58mm ? 2f : 2.5f;

            // Page height must be larger than width for portrait orientation on thermal printers.
            // Use continuous-style tall page so content sits at the top with no leading whitespace.
            float pageHeightMm = format == LabelFormat.Thermal58mm ? 55f : 65f;

            var code128Bytes = _barcodeService.GenerateCode128Image(labelData.BarcodeNumber, 600, 200);

            var document = Document.Create(container =>
            {
                for (int i = 0; i < quantity; i++)
                {
                    container.Page(page =>
                    {
                        page.Size(pageWidthMm, pageHeightMm, Unit.Millimetre);
                        page.MarginLeft(paddingMm, Unit.Millimetre);
                        page.MarginRight(paddingMm, Unit.Millimetre);
                        page.MarginTop(paddingMm, Unit.Millimetre);
                        page.MarginBottom(0, Unit.Millimetre);

                        page.Content().Column(col =>
                        {
                            col.Spacing(1f, Unit.Millimetre);

                            // Barcode
                            col.Item().AlignCenter().Height(barcodeHeightMm, Unit.Millimetre)
                                .Image(code128Bytes).FitArea();

                            col.Item().AlignCenter()
                                .Text(labelData.BarcodeNumber)
                                .FontSize(fontSizeSmall).FontFamily("Lato");

                            // Product info
                            col.Item().Element(c => RenderThermalProductInfo(c, labelData, fontSize, fontSizeSmall, priceFontSize));

                            // Branding
                            string thermalBrandingText = !string.IsNullOrWhiteSpace(labelData.CompanyName) ? labelData.CompanyName : "yourdomain.com";
                            col.Item().AlignCenter().PaddingTop(1, Unit.Millimetre)
                                .Text(thermalBrandingText)
                                .FontSize(fontSize).FontFamily("Lato").Bold();

                            // Separator between labels
                            col.Item().PaddingTop(1, Unit.Millimetre)
                                .LineHorizontal(0.3f).LineColor(Colors.Grey.Lighten2);
                        });
                    });
                }
            });

            return document.GeneratePdf();
        }

        private static void RenderThermalProductInfo(
            IContainer container, LabelDataDto data,
            float fontSize, float fontSizeSmall, float priceFontSize)
        {
            container.PaddingVertical(0.3f, Unit.Millimetre).Column(col =>
            {
                col.Spacing(0.2f, Unit.Millimetre);

                switch (data.ProductType)
                {
                    case LabelProductType.SifirCihaz:
                        col.Item().Text($"{data.BrandName} {data.ModelName}").FontSize(fontSize).FontFamily("Lato");
                        col.Item().Text(data.Category ?? "").FontSize(fontSizeSmall).FontFamily("Lato");
                        col.Item().Text($"Fiyat: {data.SalePrice:N2} TL").FontSize(priceFontSize).Bold().FontFamily("Lato");
                        col.Item().Text("Durum: Sifir").FontSize(fontSizeSmall).FontFamily("Lato");
                        break;

                    case LabelProductType.IkinciElCihaz:
                        col.Item().Text($"{data.BrandName} {data.ModelName}").FontSize(fontSize).FontFamily("Lato");
                        col.Item().Text($"Durum: {data.Condition}").FontSize(fontSizeSmall).FontFamily("Lato");
                        col.Item().Text($"Fiyat: {data.SalePrice:N2} TL").FontSize(priceFontSize).Bold().FontFamily("Lato");
                        string warrantyThermal = data.WarrantyEndDate.HasValue
                            ? $"Garanti: {data.WarrantyEndDate.Value:dd.MM.yyyy}"
                            : "Garanti: Yok";
                        col.Item().Text($"Fatura: {(data.HasInvoice ? "Var" : "Yok")}  {warrantyThermal}").FontSize(fontSizeSmall).FontFamily("Lato");
                        break;

                    case LabelProductType.Aksesuar:
                    case LabelProductType.YedekParca:
                        col.Item().Text(data.ProductName ?? "").FontSize(fontSize).FontFamily("Lato");
                        col.Item().Text(data.CategoryName ?? "").FontSize(fontSizeSmall).FontFamily("Lato");
                        col.Item().Text($"Fiyat: {data.SalePrice:N2} TL").FontSize(priceFontSize).Bold().FontFamily("Lato");
                        break;

                    case LabelProductType.Tamir:
                        col.Item().Text($"{data.BrandName} {data.ModelName}").FontSize(fontSize).FontFamily("Lato");
                        var customerLineThermal = string.IsNullOrWhiteSpace(data.CustomerPhone)
                            ? $"Musteri: {data.CustomerName}"
                            : $"Musteri: {data.CustomerName} - {data.CustomerPhone}";
                        col.Item().Text(customerLineThermal).FontSize(fontSizeSmall).FontFamily("Lato");
                        var thermalFaultText = data.FaultDescription ?? "";
                        var thermalFaultLine1 = thermalFaultText.Length > 40 ? thermalFaultText[..40] : thermalFaultText;
                        var thermalFaultLine2 = thermalFaultText.Length > 40 ? thermalFaultText[40..Math.Min(80, thermalFaultText.Length)] : "";
                        col.Item().Text($"Ariza: {thermalFaultLine1}").FontSize(fontSizeSmall).FontFamily("Lato");
                        if (!string.IsNullOrEmpty(thermalFaultLine2))
                            col.Item().Text($"       {thermalFaultLine2}").FontSize(fontSizeSmall).FontFamily("Lato");
                        col.Item().Text($"Ucret: {data.SalePrice:N2} TL").FontSize(priceFontSize).Bold().FontFamily("Lato");
                        break;
                }
            });
        }

        #endregion
    }
}

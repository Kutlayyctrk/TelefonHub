using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TT.Application.DTOs.Device;
using TT.Application.Services;

namespace TT.InnerInfrastructure.Services
{
    public class DeviceCatalogPdfService : IDeviceCatalogPdfService
    {
        // Brand colors
        private const string HeaderBg = "#6366f1";
        private const string AccentStripe = "#8b5cf6";
        private const string AccentColor = "#6366f1";

        // Condition badge colors
        private const string ConditionAPlusColor = "#059669";
        private const string ConditionAColor = "#3b82f6";
        private const string ConditionBColor = "#f59e0b";
        private const string ConditionCColor = "#ef4444";

        // Neutral palette
        private const string CardBg = "#ffffff";
        private const string PageBg = "#f1f5f9";
        private const string SurfaceBg = "#f8fafc";
        private const string BorderColor = "#e2e8f0";
        private const string TextPrimary = "#0f172a";
        private const string TextSecondary = "#475569";
        private const string TextMuted = "#94a3b8";

        // Feature colors
        private const string BatteryGreen = "#22c55e";
        private const string BatteryYellow = "#eab308";
        private const string BatteryRed = "#ef4444";
        private const string InvoiceColor = "#3b82f6";
        private const string BoxColor = "#8b5cf6";
        private const string StorageColor = "#6366f1";

        // Fixed dimensions (points) — these guarantee content fits on page
        private const float SinglePhotoHeight = 380;
        private const float CatalogPhotoHeight = 150;
        private const int DevicesPerPage = 2;

        private readonly IBarcodeService _barcodeService;

        public DeviceCatalogPdfService(IBarcodeService barcodeService)
        {
            _barcodeService = barcodeService;
        }

        public byte[] GenerateSingleDevicePdf(DeviceReadDto device, string companyName, string? webRootPath)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(0);

                    page.Header().Element(c => RenderHeader(c, companyName));
                    page.Content().Background(PageBg).PaddingHorizontal(28).PaddingTop(16).PaddingBottom(10)
                        .Element(c => RenderSingleDeviceCard(c, device, webRootPath));
                    page.Footer().Element(c => RenderFooter(c, companyName, null, null));
                });
            });

            return document.GeneratePdf();
        }

        public byte[] GenerateCatalogPdf(IEnumerable<DeviceReadDto> devices, string companyName, string? webRootPath)
        {
            List<DeviceReadDto> deviceList = devices.ToList();
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)deviceList.Count / DevicesPerPage));

            var document = Document.Create(container =>
            {
                for (int pageIdx = 0; pageIdx < totalPages; pageIdx++)
                {
                    int capturedIdx = pageIdx;
                    int capturedTotal = totalPages;
                    int capturedDeviceCount = deviceList.Count;

                    List<DeviceReadDto> pageDevices = deviceList
                        .Skip(capturedIdx * DevicesPerPage)
                        .Take(DevicesPerPage)
                        .ToList();

                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(0);

                        page.Header().Element(c => RenderHeader(c, companyName));

                        page.Content().Background(PageBg).PaddingHorizontal(28).PaddingTop(12).PaddingBottom(8)
                            .Column(col =>
                            {
                                col.Spacing(14);

                                col.Item().AlignRight()
                                    .Text($"{capturedDeviceCount} cihaz listeleniyor")
                                    .FontSize(8).FontColor(TextMuted).Italic();

                                foreach (DeviceReadDto dev in pageDevices)
                                {
                                    col.Item().Element(c => RenderCatalogCard(c, dev, webRootPath));
                                }
                            });

                        page.Footer().Element(c => RenderFooter(c, companyName, capturedIdx + 1, capturedTotal));
                    });
                }
            });

            return document.GeneratePdf();
        }

        #region Header & Footer

        private static void RenderHeader(IContainer container, string companyName)
        {
            container.Column(col =>
            {
                col.Item().Background(HeaderBg).PaddingHorizontal(28).PaddingVertical(14).Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(companyName).FontSize(16).Bold().FontColor(Colors.White);
                        c.Item().PaddingTop(2).Text("2. El Cihaz Katalogu").FontSize(9).FontColor("#c7d2fe");
                    });
                    row.ConstantItem(130).AlignRight().AlignMiddle()
                        .Text(DateTime.Now.ToString("dd MMMM yyyy", new System.Globalization.CultureInfo("tr-TR")))
                        .FontSize(8).FontColor("#e0e7ff");
                });
                col.Item().Height(3).Background(AccentStripe);
            });
        }

        private static void RenderFooter(IContainer container, string companyName, int? currentPage, int? totalPages)
        {
            container.Column(footerCol =>
            {
                // Gradient accent stripe
                footerCol.Item().Height(3).Background(AccentStripe);

                // Footer content
                footerCol.Item().Background("#f8fafc").PaddingHorizontal(28).PaddingVertical(10).Row(row =>
                {
                    // Left: Brand block
                    row.RelativeItem().AlignLeft().AlignMiddle().Column(left =>
                    {
                        left.Item().Text(text =>
                        {
                            text.Span("TelefonHub").FontSize(9).Bold().FontColor(HeaderBg);
                            text.Span("  ·  ").FontSize(8).FontColor("#cbd5e1");
                            text.Span(companyName).FontSize(7.5f).FontColor(TextSecondary);
                        });
                        left.Item().PaddingTop(2).Text(text =>
                        {
                            text.Span("yourdomain.com").FontSize(10).Bold().FontColor(AccentColor).Italic();
                            text.Span("  |  ").FontSize(8).FontColor("#e2e8f0");
                            text.Span("TelefonHub uygulamasi ile olusturuldu").FontSize(8.5f).Bold().FontColor(TextMuted);
                        });
                    });

                    // Center: Page number
                    if (currentPage.HasValue && totalPages.HasValue)
                    {
                        row.ConstantItem(90).AlignCenter().AlignMiddle()
                            .Text(text =>
                            { 
                                text.Span("Sayfa ").FontSize(7).FontColor(TextMuted);
                                text.Span($"{currentPage.Value}").FontSize(8).Bold().FontColor(TextSecondary);
                                text.Span($" / {totalPages.Value}").FontSize(7).FontColor(TextMuted);
                            });
                    }

                    // Right: Date
                    row.ConstantItem(110).AlignRight().AlignMiddle()
                        .Text(DateTime.Now.ToString("dd.MM.yyyy HH:mm"))
                        .FontSize(7).FontColor(TextMuted);
                });
            });
        }

        #endregion

        #region Single Device (Full-Page Hero)

        private void RenderSingleDeviceCard(IContainer container, DeviceReadDto device, string? webRootPath)
        {
            string brandModel = BuildBrandModel(device);
            string conditionColor = GetConditionColor(device.Condition);

            container.Border(1).BorderColor(BorderColor).Background(CardBg).Column(card =>
            {
                // Accent stripe
                card.Item().Height(4).Background(AccentColor);

                // Title + badges
                card.Item().PaddingHorizontal(20).PaddingTop(16).PaddingBottom(8).Column(titleCol =>
                {
                    titleCol.Item().Text(brandModel).FontSize(22).Bold().FontColor(TextPrimary);

                    titleCol.Item().PaddingTop(6).Row(tagRow =>
                    {
                        tagRow.ConstantItem(90).Height(22).Background(conditionColor)
                            .PaddingHorizontal(10).AlignCenter().AlignMiddle()
                            .Text(GetConditionLabel(device.Condition))
                            .FontSize(9).Bold().FontColor(Colors.White);
                        tagRow.ConstantItem(8);
                        if (device.IsSecondHand)
                        {
                            tagRow.ConstantItem(55).Height(22).Background("#7c3aed")
                                .PaddingHorizontal(8).AlignCenter().AlignMiddle()
                                .Text("2. El").FontSize(9).Bold().FontColor(Colors.White);
                        }
                        tagRow.RelativeItem();
                    });
                });

                // Photos — fixed height, side by side
                byte[]? photo1 = TryLoadPhoto(device.DevicePhoto1Url, webRootPath);
                byte[]? photo2 = TryLoadPhoto(device.DevicePhoto2Url, webRootPath);

                if (photo1 != null || photo2 != null)
                {
                    card.Item().PaddingHorizontal(20).Height(SinglePhotoHeight).Row(photoRow =>
                    {
                        if (photo1 != null && photo2 != null)
                        {
                            photoRow.RelativeItem()
                                .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(6)
                                .Image(photo1).FitArea();
                            photoRow.ConstantItem(10);
                            photoRow.RelativeItem()
                                .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(6)
                                .Image(photo2).FitArea();
                        }
                        else
                        {
                            byte[] singlePhoto = (photo1 ?? photo2)!;
                            photoRow.RelativeItem()
                                .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(6)
                                .Image(singlePhoto).FitArea();
                            photoRow.RelativeItem();
                        }
                    });
                }

                // Divider
                card.Item().PaddingHorizontal(20).PaddingTop(12).Height(1).Background(BorderColor);

                // Details section — two-column layout
                card.Item().PaddingHorizontal(20).PaddingTop(12).PaddingBottom(14).Row(bodyRow =>
                {
                    // Left: text details
                    bodyRow.RelativeItem().Column(left =>
                    {
                        left.Spacing(7);
                        RenderDetailLine(left, "Marka", device.BrandName ?? "-");
                        RenderDetailLine(left, "Model", device.ModelName ?? device.CustomModelName ?? "-");
                        RenderStorageLine(left, device.Storage);
                        if (!string.IsNullOrEmpty(device.Color))
                            RenderDetailLine(left, "Renk", device.Color);
                        RenderDetailLine(left, "Durum", device.Condition ?? "-");
                    });

                    bodyRow.ConstantItem(24);

                    // Right: feature indicators + QR
                    bodyRow.RelativeItem().Column(right =>
                    {
                        right.Spacing(8);

                        RenderFeatureIndicator(right, "Pil Sagligi",
                            device.BatteryPercentage.HasValue ? $"%{device.BatteryPercentage}" : "Bilinmiyor",
                            GetBatteryColor(device.BatteryPercentage));
                        RenderFeatureIndicator(right, "Fatura",
                            device.HasInvoice ? "Var" : "Yok",
                            device.HasInvoice ? InvoiceColor : "#cbd5e1");
                        RenderFeatureIndicator(right, "Kutu",
                            device.HasBox ? "Var" : "Yok",
                            device.HasBox ? BoxColor : "#cbd5e1");
                        
                        string warrantyText = device.HasWarranty ? "Var" : "Yok";
                        if (device.HasWarranty && device.WarrantyEndDate.HasValue)
                        {
                            warrantyText += $" ({device.WarrantyEndDate.Value.ToString("dd.MM.yyyy")})";
                        }
                        RenderFeatureIndicator(right, "Garanti", warrantyText, device.HasWarranty ? "#10b981" : "#cbd5e1");

                        // QR code inline
                        right.Item().PaddingTop(4).Element(c => RenderQrBlock(c, device));
                    });
                });
            });
        }

        #endregion

        #region Catalog Card (Bulk — 2 per page)

        private void RenderCatalogCard(IContainer container, DeviceReadDto device, string? webRootPath)
        {
            string brandModel = BuildBrandModel(device);
            string conditionColor = GetConditionColor(device.Condition);

            container.Border(1).BorderColor(BorderColor).Background(CardBg).Column(card =>
            {
                // Accent stripe
                card.Item().Height(3).Background(AccentColor);

                card.Item().Padding(12).Row(row =>
                {
                    // Photo column — fixed width & height
                    byte[]? photo1 = TryLoadPhoto(device.DevicePhoto1Url, webRootPath);
                    byte[]? photo2 = TryLoadPhoto(device.DevicePhoto2Url, webRootPath);
                    bool hasPhotos = photo1 != null || photo2 != null;

                    if (hasPhotos)
                    {
                        row.ConstantItem(200).Height(CatalogPhotoHeight).Row(photoRow =>
                        {
                            if (photo1 != null && photo2 != null)
                            {
                                photoRow.RelativeItem()
                                    .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(3)
                                    .Image(photo1).FitArea();
                                photoRow.ConstantItem(4);
                                photoRow.RelativeItem()
                                    .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(3)
                                    .Image(photo2).FitArea();
                            }
                            else
                            {
                                byte[] singlePhoto = (photo1 ?? photo2)!;
                                photoRow.RelativeItem()
                                    .Border(1).BorderColor(BorderColor).Background(SurfaceBg).Padding(3)
                                    .Image(singlePhoto).FitArea();
                            }
                        });
                        row.ConstantItem(12);
                    }

                    // Info column
                    row.RelativeItem().Column(info =>
                    {
                        info.Spacing(4);

                        // Title
                        info.Item().Text(brandModel).FontSize(13).Bold().FontColor(TextPrimary);

                        // Condition badge + Storage
                        info.Item().PaddingTop(2).Row(tagRow =>
                        {
                            tagRow.ConstantItem(75).Height(18).Background(conditionColor)
                                .PaddingHorizontal(8).AlignCenter().AlignMiddle()
                                .Text(GetConditionLabel(device.Condition))
                                .FontSize(7.5f).Bold().FontColor(Colors.White);

                            if (!string.IsNullOrEmpty(device.Storage))
                            {
                                tagRow.ConstantItem(6);
                                tagRow.ConstantItem(65).Height(18).Background(StorageColor)
                                    .PaddingHorizontal(6).AlignCenter().AlignMiddle()
                                    .Text(device.Storage)
                                    .FontSize(7.5f).Bold().FontColor(Colors.White);
                            }

                            tagRow.RelativeItem();
                        });

                        // Separator
                        info.Item().PaddingTop(4).PaddingBottom(2).Height(1).Background(BorderColor);

                        // Feature grid — 2 columns
                        info.Item().Row(featRow =>
                        {
                            featRow.RelativeItem().Column(c =>
                            {
                                RenderFeatureDot(c, "Pil",
                                    device.BatteryPercentage.HasValue ? $"%{device.BatteryPercentage}" : "-",
                                    GetBatteryColor(device.BatteryPercentage));
                                RenderFeatureDot(c, "Fatura",
                                    device.HasInvoice ? "Var" : "Yok",
                                    device.HasInvoice ? InvoiceColor : "#cbd5e1");
                                RenderFeatureDot(c, "Renk", device.Color ?? "-", "#94a3b8");
                            });
                            featRow.RelativeItem().Column(c =>
                            {
                                RenderFeatureDot(c, "Kutu",
                                    device.HasBox ? "Var" : "Yok",
                                    device.HasBox ? BoxColor : "#cbd5e1");
                                
                                string warrantyTxt = device.HasWarranty ? (device.WarrantyEndDate.HasValue ? $"Var ({device.WarrantyEndDate.Value.ToString("dd.MM.yyyy")})" : "Var") : "Yok";
                                RenderFeatureDot(c, "Garanti", warrantyTxt, device.HasWarranty ? "#10b981" : "#cbd5e1");
                            });
                        });
                    });

                    // QR column
                    row.ConstantItem(65).AlignCenter().AlignMiddle()
                        .Element(c => RenderQrBlock(c, device));
                });
            });
        }

        #endregion

        #region Rendering Helpers

        private void RenderQrBlock(IContainer container, DeviceReadDto device)
        {
            string? qrData = device.BarcodeNumber;
            if (string.IsNullOrEmpty(qrData)) return;

            container.Column(col =>
            {
                col.Spacing(2);
                try
                {
                    byte[] qrBytes = _barcodeService.GenerateQRCodeImage(qrData, 4);
                    col.Item().AlignCenter().Width(52).Height(52).Image(qrBytes).FitArea();
                }
                catch { }
                col.Item().AlignCenter().Text(qrData).FontSize(5).FontColor(TextMuted);
            });
        }

        private static void RenderDetailLine(ColumnDescriptor col, string label, string value)
        {
            col.Item().Row(row =>
            {
                row.ConstantItem(100).Text(label).FontSize(9.5f).FontColor(TextSecondary);
                row.RelativeItem().Text(value).FontSize(9.5f).Bold().FontColor(TextPrimary);
            });
        }

        private static void RenderStorageLine(ColumnDescriptor col, string? storage)
        {
            col.Item().Row(row =>
            {
                row.ConstantItem(100).AlignMiddle().Text("Hafiza").FontSize(9.5f).FontColor(TextSecondary);
                if (!string.IsNullOrEmpty(storage))
                {
                    row.ConstantItem(10).AlignMiddle().Height(10).Width(10).Background(StorageColor);
                    row.ConstantItem(5);
                    row.RelativeItem().AlignMiddle().Text(storage).FontSize(9.5f).Bold().FontColor(TextPrimary);
                }
                else
                {
                    row.RelativeItem().AlignMiddle().Text("-").FontSize(9.5f).Bold().FontColor(TextMuted);
                }
            });
        }

        private static void RenderFeatureIndicator(ColumnDescriptor col, string label, string value, string dotColor)
        {
            col.Item().Row(r =>
            {
                r.ConstantItem(10).AlignMiddle().Height(10).Width(10).Background(dotColor);
                r.ConstantItem(6);
                r.RelativeItem().AlignMiddle().Text(text =>
                {
                    text.Span($"{label}: ").FontSize(9).FontColor(TextSecondary);
                    text.Span(value).FontSize(9).Bold().FontColor(TextPrimary);
                });
            });
        }

        private static void RenderFeatureDot(ColumnDescriptor col, string label, string value, string dotColor)
        {
            col.Item().PaddingBottom(3).Row(r =>
            {
                r.ConstantItem(7).AlignMiddle().Height(7).Width(7).Background(dotColor);
                r.ConstantItem(4);
                r.RelativeItem().AlignMiddle().Text(text =>
                {
                    text.Span($"{label}: ").FontSize(7.5f).FontColor(TextSecondary);
                    text.Span(value).FontSize(7.5f).Bold().FontColor(TextPrimary);
                });
            });
        }

        #endregion

        #region Utility Helpers

        private static string BuildBrandModel(DeviceReadDto device)
        {
            string result = $"{device.BrandName ?? ""} {device.ModelName ?? device.CustomModelName ?? ""}".Trim();
            return string.IsNullOrEmpty(result) ? "Cihaz" : result;
        }

        private static string GetConditionLabel(string? condition) => condition switch
        {
            "A+" => "A+ Kusursuz",
            "A" => "A Iyi",
            "B" => "B Orta",
            "C" => "C Yipranmis",
            _ => condition ?? "Belirtilmemis"
        };

        private static string GetConditionColor(string? condition) => condition switch
        {
            "A+" => ConditionAPlusColor,
            "A" => ConditionAColor,
            "B" => ConditionBColor,
            "C" => ConditionCColor,
            _ => "#64748b"
        };

        private static string GetBatteryColor(int? percentage)
        {
            if (!percentage.HasValue) return "#cbd5e1";
            return percentage.Value >= 80 ? BatteryGreen : percentage.Value >= 50 ? BatteryYellow : BatteryRed;
        }

        private static byte[]? TryLoadPhoto(string? photoUrl, string? webRootPath)
        {
            if (string.IsNullOrEmpty(photoUrl) || string.IsNullOrEmpty(webRootPath))
                return null;

            try
            {
                string relativePath = photoUrl.TrimStart('/');
                string fullPath = Path.Combine(webRootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

                if (File.Exists(fullPath))
                    return File.ReadAllBytes(fullPath);
            }
            catch { }

            return null;
        }

        #endregion
    }
}

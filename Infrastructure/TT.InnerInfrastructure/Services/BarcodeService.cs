    using Microsoft.Extensions.Logging;
    using System.Text;
    using QRCoder;
    using SkiaSharp;
    using TT.Application.DTOs.Label;
    using TT.Application.Enums;
    using TT.Application.Services;
    using TT.Contract.Repositories;
    using ZXing;
    using ZXing.Common;
    using ZXing.SkiaSharp;

    namespace TT.InnerInfrastructure.Services
    {
        public class BarcodeService : IBarcodeService
        {
            private readonly IBarcodeSequenceRepository _sequenceRepository;
            private readonly ITenantResolver _tenantResolver;
            private readonly ILogger<BarcodeService> _logger;

            public BarcodeService(
                IBarcodeSequenceRepository sequenceRepository,
                ITenantResolver tenantResolver,
                ILogger<BarcodeService> logger)
            {
                _sequenceRepository = sequenceRepository;
                _tenantResolver = tenantResolver;
                _logger = logger;
            }

            public async Task<string> GenerateBarcodeNumberAsync()
            {
                int sequenceNumber = await _sequenceRepository.GetNextBarcodeNumberAsync();
                int tenantId = _tenantResolver.GetCurrentTenantId();
            
                // Format: 00010000010 (11 chars � shorter value produces thicker Code128 bars on 40mm labels)
                string barcodeNumber = $"{tenantId:D4}{sequenceNumber:D7}";
            
                _logger.LogInformation("Generated tenant-based barcode: {BarcodeNumber}", barcodeNumber);
                return barcodeNumber;
            }

            public byte[] GenerateCode128Image(string barcodeNumber, int width = 600, int height = 150)
            {
                // Encode a digits-only, even-length variant so ZXing can switch to
                // Code 128 Subset C (2 digits per symbol). This roughly halves the
                // module count vs. Subset B (which is forced when the value contains
                // a dash such as "02009-0000067"), producing thicker bars at the
                // same physical width and dramatically improving phone-camera
                // scannability. A larger quiet-zone (margin 10 modules) further
                // helps consumer scanners locate the symbol.
                string encoded = ToScannableBarcode(barcodeNumber);

                var writer = new BarcodeWriter
                {
                    Format = BarcodeFormat.CODE_128,
                    Options = new EncodingOptions
                    {
                        Width = width,
                        Height = height,
                        Margin = 10,
                        PureBarcode = true
                    }
                };

                using var bitmap = writer.Write(encoded);
                using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
                return data.ToArray();
            }

            public byte[] GenerateQRCodeImage(string url, int pixelsPerModule = 10)
            {
                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.M);
                using var qrCode = new PngByteQRCode(qrCodeData);
                return qrCode.GetGraphic(pixelsPerModule);
            }

            public string GenerateTSPLCommand(LabelDataDto data, int copies = 1)
            {
                if (copies < 1) copies = 1;

                const int labelWidth = 320;
                const int labelHeight = 240;
                const int sideMargin = 4;

                string barcodeDisplayValue = data.BarcodeNumber ?? "";
                string barcodeEncodedValue = ToScannableBarcode(barcodeDisplayValue);
                string priceText = $"{data.SalePrice:N2} TL";
                string companyText = data.CompanyName ?? "";

                var sb = new StringBuilder(512);

                sb.AppendLine("SIZE 40 mm, 30 mm");
                sb.AppendLine("GAP 3 mm, 0 mm");
                sb.AppendLine("DIRECTION 1,0");
                sb.AppendLine("REFERENCE 0,0");
                sb.AppendLine("DENSITY 10");
                sb.AppendLine("SPEED 3");
                sb.AppendLine("CLS");

                if (data.IncludeBarcode)
                {
                    int digitPairs = Math.Max(1, barcodeEncodedValue.Length / 2);
                    int modules = 11 * (digitPairs + 2) + 13;
                    int narrow, wide;
                    if ((modules + 20) * 3 <= labelWidth)      { narrow = 3; wide = 6; }
                    else if ((modules + 20) * 2 <= labelWidth) { narrow = 2; wide = 4; }
                    else                                        { narrow = 2; wide = 4; }

                    int barcodeWidth = modules * narrow;
                    int barcodeHeight = 100;
                    int barcodeX = Math.Max(10 * narrow, (labelWidth - barcodeWidth) / 2);

                    sb.AppendLine($"BARCODE {barcodeX},4,\"128\",{barcodeHeight},0,0,{narrow},{wide},\"{EscapeTSPL(barcodeEncodedValue)}\"");

                    string hrText = Truncate(NormalizeForPrinter(barcodeDisplayValue), 39);
                    if (!string.IsNullOrEmpty(hrText))
                    {
                        int hrWidth = hrText.Length * 8;
                        int hrX = Math.Max(sideMargin, (labelWidth - hrWidth) / 2);
                        sb.AppendLine($"TEXT {hrX},108,\"1\",0,1,1,\"{EscapeTSPL(hrText)}\"");
                    }

                    if (data.ProductType == LabelProductType.Aksesuar || data.ProductType == LabelProductType.YedekParca)
                    {
                        // Aksesuar / Yedek Parca: urun adini yazdir, uzunsa alt satira sar
                        string productName = NormalizeForPrinter(data.ProductName ?? "");
                        if (!string.IsNullOrEmpty(productName))
                        {
                            var nameLines = WrapText(productName, 39, 4);
                            int y = 122;
                            foreach (var line in nameLines)
                            {
                                sb.AppendLine($"TEXT {sideMargin},{y},\"1\",0,1,1,\"{EscapeTSPL(line)}\"");
                                y += 14;
                            }
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(data.BrandName))
                        {
                            string safeBrand = Truncate(NormalizeForPrinter(data.BrandName), 39);
                            sb.AppendLine($"TEXT {sideMargin},122,\"1\",0,1,1,\"{EscapeTSPL(safeBrand)}\"");
                        }

                        if (!string.IsNullOrEmpty(data.ModelName))
                        {
                            string safeModel = Truncate(NormalizeForPrinter(data.ModelName), 39);
                            sb.AppendLine($"TEXT {sideMargin},136,\"1\",0,1,1,\"{EscapeTSPL(safeModel)}\"");
                        }

                        if (data.BatteryPercentage.HasValue)
                        {
                            string batteryText = Truncate(NormalizeForPrinter($"Batarya: %{data.BatteryPercentage.Value}"), 39);
                            sb.AppendLine($"TEXT {sideMargin},152,\"1\",0,1,1,\"{EscapeTSPL(batteryText)}\"");
                        }

                        if (data.WarrantyEndDate.HasValue)
                        {
                            string warrantyText = Truncate(NormalizeForPrinter($"Garanti: {data.WarrantyEndDate.Value:dd.MM.yy}"), 39);
                            sb.AppendLine($"TEXT {sideMargin},166,\"1\",0,1,1,\"{EscapeTSPL(warrantyText)}\"");
                        }
                        else if (data.WarrantyMonths.HasValue)
                        {
                            string warrantyText = Truncate(NormalizeForPrinter($"Garanti: {data.WarrantyMonths.Value} Ay"), 39);
                            sb.AppendLine($"TEXT {sideMargin},166,\"1\",0,1,1,\"{EscapeTSPL(warrantyText)}\"");
                        }
                    }

                    string safePrice = Truncate(NormalizeForPrinter(priceText), 31);
                    int priceWidth = safePrice.Length * 10;
                    int priceX = Math.Max(sideMargin, (labelWidth - priceWidth) / 2);
                    sb.AppendLine($"TEXT {priceX},192,\"2\",0,1,1,\"{EscapeTSPL(safePrice)}\"");

                    if (!string.IsNullOrEmpty(companyText))
                    {
                        string safeCompany = Truncate(NormalizeForPrinter(companyText), 36);
                        int companyWidth = safeCompany.Length * 8;
                        int companyX = Math.Max(sideMargin, (labelWidth - companyWidth) / 2);
                        sb.AppendLine($"TEXT {companyX},220,\"1\",0,1,1,\"{EscapeTSPL(safeCompany)}\"");
                    }


                }
                else
                {
                    string hrText = Truncate(NormalizeForPrinter(barcodeDisplayValue), 31);
                    if (!string.IsNullOrEmpty(hrText))
                    {
                        int hrWidth = hrText.Length * 10;
                        int hrX = Math.Max(sideMargin, (labelWidth - hrWidth) / 2);
                        sb.AppendLine($"TEXT {hrX},10,\"2\",0,1,1,\"{EscapeTSPL(hrText)}\"");
                    }

                    if (data.ProductType == LabelProductType.Aksesuar || data.ProductType == LabelProductType.YedekParca)
                    {
                        // Aksesuar / Yedek Parca: urun adini yazdir, uzunsa alt satira sar
                        string productName = NormalizeForPrinter(data.ProductName ?? "");
                        if (!string.IsNullOrEmpty(productName))
                        {
                            var nameLines = WrapText(productName, 31, 4);
                            int y = 34;
                            foreach (var line in nameLines)
                            {
                                sb.AppendLine($"TEXT {sideMargin},{y},\"2\",0,1,1,\"{EscapeTSPL(line)}\"");
                                y += 24;
                            }
                        }
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(data.BrandName))
                        {
                            string safeBrand = Truncate(NormalizeForPrinter(data.BrandName), 31);
                            sb.AppendLine($"TEXT {sideMargin},34,\"2\",0,1,1,\"{EscapeTSPL(safeBrand)}\"");
                        }

                        if (!string.IsNullOrEmpty(data.ModelName))
                        {
                            string safeModel = Truncate(NormalizeForPrinter(data.ModelName), 31);
                            sb.AppendLine($"TEXT {sideMargin},58,\"2\",0,1,1,\"{EscapeTSPL(safeModel)}\"");
                        }

                        if (data.BatteryPercentage.HasValue)
                        {
                            string batteryText = Truncate(NormalizeForPrinter($"Batarya: %{data.BatteryPercentage.Value}"), 31);
                            sb.AppendLine($"TEXT {sideMargin},84,\"2\",0,1,1,\"{EscapeTSPL(batteryText)}\"");
                        }

                        if (data.WarrantyEndDate.HasValue)
                        {
                            string warrantyText = Truncate(NormalizeForPrinter($"Garanti: {data.WarrantyEndDate.Value:dd.MM.yy}"), 31);
                            sb.AppendLine($"TEXT {sideMargin},108,\"2\",0,1,1,\"{EscapeTSPL(warrantyText)}\"");
                        }
                        else if (data.WarrantyMonths.HasValue)
                        {
                            string warrantyText = Truncate(NormalizeForPrinter($"Garanti: {data.WarrantyMonths.Value} Ay"), 31);
                            sb.AppendLine($"TEXT {sideMargin},108,\"2\",0,1,1,\"{EscapeTSPL(warrantyText)}\"");
                        }
                    }

                    string safePrice = Truncate(NormalizeForPrinter(priceText), 26);
                    int priceWidth = safePrice.Length * 12;
                    int priceX = Math.Max(sideMargin, (labelWidth - priceWidth) / 2);
                    sb.AppendLine($"TEXT {priceX},148,\"3\",0,1,1,\"{EscapeTSPL(safePrice)}\"");

                    if (!string.IsNullOrEmpty(companyText))
                    {
                        string safeCompany = Truncate(NormalizeForPrinter(companyText), 28);
                        int companyWidth = safeCompany.Length * 10;
                        int companyX = Math.Max(sideMargin, (labelWidth - companyWidth) / 2);
                        sb.AppendLine($"TEXT {companyX},210,\"2\",0,1,1,\"{EscapeTSPL(safeCompany)}\"");
                    }


                }

                sb.AppendLine($"PRINT {copies}");

                return NormalizeTsplLineEndings(sb.ToString());
            }

            public string GenerateEscPosCommand(LabelDataDto data)
            {
                // ESC/POS for 58mm thermal printer (384 dots width)
                var sb = new StringBuilder(1024);

                // Initialize printer
                sb.Append("\x1B\x40");          // ESC @ � initialize
                sb.Append("\x1B\x61\x01");      // ESC a 1 � center align

                // Company name � double height+width
                sb.Append("\x1D\x21\x11");      // GS ! 0x11 � double width+height
                sb.Append(EscPosText(data.CompanyName ?? ""));
                sb.Append('\n');
                sb.Append("\x1D\x21\x00");      // GS ! 0x00 � normal size

                // Subtitle
                sb.Append("TAMIR FISI\n");
                sb.Append("--------------------------------\n");

                // Left align for details
                sb.Append("\x1B\x61\x00");      // ESC a 0 � left align

                // Tracking number � bold
                sb.Append("\x1B\x45\x01");      // ESC E 1 � bold on
                sb.Append($"Takip No: {EscPosText(data.RepairTrackingNumber ?? data.BarcodeNumber)}\n");
                sb.Append("\x1B\x45\x00");      // ESC E 0 � bold off

                // Date
                sb.Append($"Tarih   : {DateTime.Now:dd.MM.yyyy HH:mm}\n");

                sb.Append("--------------------------------\n");

                // Customer
                if (!string.IsNullOrEmpty(data.CustomerName))
                    sb.Append($"Musteri : {EscPosText(Truncate(data.CustomerName, 22))}\n");
                if (!string.IsNullOrEmpty(data.CustomerPhone))
                    sb.Append($"Telefon : {EscPosText(data.CustomerPhone)}\n");

                sb.Append("--------------------------------\n");

                // Device info
                string deviceInfo = "";
                if (!string.IsNullOrEmpty(data.BrandName))
                    deviceInfo = data.BrandName;
                if (!string.IsNullOrEmpty(data.ModelName))
                    deviceInfo = string.IsNullOrEmpty(deviceInfo) ? data.ModelName : $"{deviceInfo} {data.ModelName}";
                if (!string.IsNullOrEmpty(deviceInfo))
                    sb.Append($"Cihaz   : {EscPosText(Truncate(deviceInfo, 22))}\n");

                // Fault description
                if (!string.IsNullOrEmpty(data.FaultDescription))
                {
                    string fault = Truncate(data.FaultDescription, 64);
                    sb.Append($"Ariza   : {EscPosText(fault)}\n");
                }

                sb.Append("--------------------------------\n");

                // Price � bold, double height
                sb.Append("\x1B\x61\x02");      // ESC a 2 � right align
                sb.Append("\x1B\x45\x01");      // bold on
                sb.Append("\x1D\x21\x01");      // double height
                sb.Append($"TUTAR: {data.SalePrice:N2} TL\n");
                sb.Append("\x1D\x21\x00");      // normal size
                sb.Append("\x1B\x45\x00");      // bold off

                // Footer
                sb.Append("\x1B\x61\x01");      // center
                sb.Append("--------------------------------\n");
                sb.Append("Bizi tercih ettiginiz icin\n");
                sb.Append("tesekkur ederiz.\n");
                sb.Append('\n');

                // Feed and cut
                sb.Append("\x1B\x64\x04");      // ESC d 4 � feed 4 lines
                sb.Append("\x1D\x56\x41\x03");  // GS V A 3 � partial cut

                return sb.ToString();
            }

            public string GenerateRepairTSPLCommand(LabelDataDto data, int copies = 1)
            {
                if (copies < 1) copies = 1;
                // Xprinter XP-429B: 203 DPI, 40mm x 30mm label, 3mm gap
                // Label area: 40mm = 320 dots wide, 30mm = 240 dots tall
                // Standard unified layout (used for Tamir).
                // TSPL bitmap fonts (W x H dots):
                //   "1" = 8x12   "2" = 10x20   "3" = 12x24   "4" = 14x32   "5" = 32x48
                const int labelWidth = 320;
                const int labelHeight = 240;
                const int sideMargin = 4; // minimal margin to maximize barcode width

                string trackingDisplay = data.RepairTrackingNumber ?? data.BarcodeNumber ?? "";
                string trackingEncoded = ToScannableBarcode(trackingDisplay);

                var sb = new StringBuilder(1024);

                sb.AppendLine("SIZE 40 mm, 30 mm");
                sb.AppendLine("GAP 3 mm, 0 mm");
                sb.AppendLine("DIRECTION 1,0");
                sb.AppendLine("REFERENCE 0,0");
                sb.AppendLine("DENSITY 10");
                sb.AppendLine("SPEED 3");
                sb.AppendLine("CLS");

                // --- Build device info string (shared by both scenarios) ----------------
                string deviceInfo = "";
                if (!string.IsNullOrEmpty(data.BrandName))
                    deviceInfo = data.BrandName;
                if (!string.IsNullOrEmpty(data.ModelName) &&
                    !deviceInfo.Contains(data.ModelName, StringComparison.OrdinalIgnoreCase))
                    deviceInfo = string.IsNullOrEmpty(deviceInfo) ? data.ModelName : $"{deviceInfo} {data.ModelName}";

                // --- Build customer line (shared by both scenarios) ---------------------
                string customerLine = "";
                if (!string.IsNullOrEmpty(data.CustomerName))
                    customerLine = data.CustomerName;
                if (!string.IsNullOrEmpty(data.CustomerPhone))
                    customerLine = string.IsNullOrEmpty(customerLine)
                        ? data.CustomerPhone
                        : $"{customerLine} {data.CustomerPhone}";

                if (data.IncludeBarcode)
                {
                    // ══════════════════════════════════════════════════════════════
                    // BARKODLU SENARYO — sabit Y koordinatlari
                    // ══════════════════════════════════════════════════════════════

                    // --- Code 128 Subset C barcode (dinamik hesap korunuyor) ----
                    int digitPairs = Math.Max(1, trackingEncoded.Length / 2);
                    int modules = 11 * (digitPairs + 2) + 13;
                    int narrow, wide;
                    if ((modules + 20) * 3 <= labelWidth)      { narrow = 3; wide = 6; }
                    else if ((modules + 20) * 2 <= labelWidth) { narrow = 2; wide = 4; }
                    else                                        { narrow = 2; wide = 4; }

                    int barcodeWidth = modules * narrow;
                    int barcodeHeight = 100;
                    int barcodeX = Math.Max(10 * narrow, (labelWidth - barcodeWidth) / 2);

                    sb.AppendLine($"BARCODE {barcodeX},4,\"128\",{barcodeHeight},0,0,{narrow},{wide},\"{EscapeTSPL(trackingEncoded)}\"");

                    // Human-readable tracking number (font "1"), centered, Y=108
                    string hrText = Truncate(NormalizeForPrinter(trackingDisplay), 39);
                    if (!string.IsNullOrEmpty(hrText))
                    {
                        int hrWidth = hrText.Length * 8;
                        int hrX = Math.Max(sideMargin, (labelWidth - hrWidth) / 2);
                        sb.AppendLine($"TEXT {hrX},108,\"1\",0,1,1,\"{EscapeTSPL(hrText)}\"");
                    }

                    // Device info (font "1", left-aligned), Y=124
                    if (!string.IsNullOrEmpty(deviceInfo))
                    {
                        string safeDevice = Truncate(NormalizeForPrinter(deviceInfo), 39);
                        sb.AppendLine($"TEXT {sideMargin},124,\"1\",0,1,1,\"{EscapeTSPL(safeDevice)}\"");
                    }

                    // Customer (font "1", left-aligned), Y=138
                    if (!string.IsNullOrEmpty(customerLine))
                    {
                        string line = Truncate(NormalizeForPrinter(customerLine), 39);
                        sb.AppendLine($"TEXT {sideMargin},138,\"1\",0,1,1,\"{EscapeTSPL(line)}\"");
                    }

                    // Fault (font "1", left-aligned), Y=152
                    if (!string.IsNullOrEmpty(data.FaultDescription))
                    {
                        string line = Truncate(NormalizeForPrinter($"Ariza: {data.FaultDescription}"), 39);
                        sb.AppendLine($"TEXT {sideMargin},152,\"1\",0,1,1,\"{EscapeTSPL(line)}\"");
                    }

                    // Price (font "2", centered), fixed Y=172
                    string priceText = Truncate($"{data.SalePrice:N2} TL", 30);
                    int priceWidth = priceText.Length * 10;
                    int priceX = Math.Max(sideMargin, (labelWidth - priceWidth) / 2);
                    sb.AppendLine($"TEXT {priceX},172,\"2\",0,1,1,\"{EscapeTSPL(priceText)}\"");

                    // Company name (font "1", centered), fixed Y=224
                    string tenant = Truncate(NormalizeForPrinter(data.CompanyName ?? ""), 39);
                    if (!string.IsNullOrEmpty(tenant))
                    {
                        int tenantWidth = tenant.Length * 8;
                        int tenantX = Math.Max(sideMargin, (labelWidth - tenantWidth) / 2);
                        sb.AppendLine($"TEXT {tenantX},224,\"1\",0,1,1,\"{EscapeTSPL(tenant)}\"");
                    }
                }
                else
                {
                    // ══════════════════════════════════════════════════════════════
                    // BARKODSUZ SENARYO — dikey ortalama, font "2" baslik
                    // ══════════════════════════════════════════════════════════════

                    // Tracking number (font "2", centered), Y=10
                    string hrText = Truncate(NormalizeForPrinter(trackingDisplay), 31);
                    if (!string.IsNullOrEmpty(hrText))
                    {
                        int hrWidth = hrText.Length * 10;
                        int hrX = Math.Max(sideMargin, (labelWidth - hrWidth) / 2);
                        sb.AppendLine($"TEXT {hrX},10,\"2\",0,1,1,\"{EscapeTSPL(hrText)}\"");
                    }

                    // Device info (font "1", left-aligned), Y=34
                    if (!string.IsNullOrEmpty(deviceInfo))
                    {
                        string safeDevice = Truncate(NormalizeForPrinter(deviceInfo), 39);
                        sb.AppendLine($"TEXT {sideMargin},34,\"1\",0,1,1,\"{EscapeTSPL(safeDevice)}\"");
                    }

                    // Customer (font "1", left-aligned), Y=48
                    if (!string.IsNullOrEmpty(customerLine))
                    {
                        string line = Truncate(NormalizeForPrinter(customerLine), 39);
                        sb.AppendLine($"TEXT {sideMargin},48,\"1\",0,1,1,\"{EscapeTSPL(line)}\"");
                    }

                    // Fault (font "1", left-aligned), Y=62
                    if (!string.IsNullOrEmpty(data.FaultDescription))
                    {
                        string line = Truncate(NormalizeForPrinter($"Ariza: {data.FaultDescription}"), 39);
                        sb.AppendLine($"TEXT {sideMargin},62,\"1\",0,1,1,\"{EscapeTSPL(line)}\"");
                    }

                    // Price (font "2", centered), fixed Y=140
                    string priceText = Truncate($"{data.SalePrice:N2} TL", 30);
                    int priceWidth = priceText.Length * 10;
                    int priceX = Math.Max(sideMargin, (labelWidth - priceWidth) / 2);
                    sb.AppendLine($"TEXT {priceX},140,\"2\",0,1,1,\"{EscapeTSPL(priceText)}\"");

                    // Company name (font "1", centered), fixed Y=210
                    string tenant = Truncate(NormalizeForPrinter(data.CompanyName ?? ""), 39);
                    if (!string.IsNullOrEmpty(tenant))
                    {
                        int tenantWidth = tenant.Length * 8;
                        int tenantX = Math.Max(sideMargin, (labelWidth - tenantWidth) / 2);
                        sb.AppendLine($"TEXT {tenantX},210,\"1\",0,1,1,\"{EscapeTSPL(tenant)}\"");
                    }
                }

                sb.AppendLine($"PRINT {copies}");

                return NormalizeTsplLineEndings(sb.ToString());
            }

            private static string NormalizeTsplLineEndings(string value)
            {
                // TSPL printers (XP-429B) expect CRLF line terminators. On Linux/Docker hosts
                // StringBuilder.AppendLine emits LF only, which can cause some firmware revisions
                // to merge or drop commands. Force CRLF deterministically.
                if (string.IsNullOrEmpty(value)) return string.Empty;
                return value.Replace("\r\n", "\n").Replace("\n", "\r\n");
            }

            private static string EscapeTSPL(string value)
            {
                // Always normalize to printer-safe ASCII first to avoid UTF-8 mojibake on
                // XP-429B (which interprets bytes as its native code page, not UTF-8).
                string ascii = NormalizeForPrinter(value);
                return ascii.Replace("\\", "\\\\").Replace("\"", "\\\"");
            }

            private static string NormalizeForPrinter(string? value)
            {
                if (string.IsNullOrEmpty(value)) return string.Empty;
                var sb = new StringBuilder(value.Length);
                foreach (char c in value)
                {
                    switch (c)
                    {
                        case '\u015F': sb.Append('s'); break; // �
                        case '\u015E': sb.Append('S'); break; // �
                        case '\u0131': sb.Append('i'); break; // �
                        case '\u0130': sb.Append('I'); break; // �
                        case '\u011F': sb.Append('g'); break; // �
                        case '\u011E': sb.Append('G'); break; // �
                        case '\u00FC': sb.Append('u'); break; // �
                        case '\u00DC': sb.Append('U'); break; // �
                        case '\u00F6': sb.Append('o'); break; // �
                        case '\u00D6': sb.Append('O'); break; // �
                        case '\u00E7': sb.Append('c'); break; // �
                        case '\u00C7': sb.Append('C'); break; // �
                        case '\u20AC': sb.Append('E'); break; // Euro sign
                        case '\u00A3': sb.Append('L'); break; // Pound sign
                        case '\u2013':
                        case '\u2014': sb.Append('-'); break; // en/em dash
                        case '\u2018':
                        case '\u2019': sb.Append('\''); break; // smart single quotes
                        case '\u201C':
                        case '\u201D': sb.Append('"'); break;  // smart double quotes
                        default:
                            if (c == '\n' || c == '\r' || c == '\t') sb.Append(' ');
                            else if (c < 32 || c > 126) sb.Append('?');
                            else sb.Append(c);
                            break;
                    }
                }
                return sb.ToString();
            }

            private static string EscPosText(string value)
            {
                // Replace Turkish characters with ASCII equivalents for thermal printers
                // that typically only support code page 437/850
                return value
                    .Replace('\u0131', 'i').Replace('\u0130', 'I')
                    .Replace('\u011F', 'g').Replace('\u011E', 'G')
                    .Replace('\u00FC', 'u').Replace('\u00DC', 'U')
                    .Replace('\u015F', 's').Replace('\u015E', 'S')
                    .Replace('\u00F6', 'o').Replace('\u00D6', 'O')
                    .Replace('\u00E7', 'c').Replace('\u00C7', 'C');
            }

            private static string Truncate(string value, int maxLength)
            {
                if (string.IsNullOrEmpty(value)) return string.Empty;
                return value.Length <= maxLength ? value : value[..maxLength];
            }

            /// <summary>
            /// Splits text into multiple lines with word-wrapping.
            /// If a single word exceeds maxCharsPerLine it is hard-broken.
            /// Returns at most maxLines lines.
            /// </summary>
            private static List<string> WrapText(string text, int maxCharsPerLine, int maxLines)
            {
                var lines = new List<string>();
                if (string.IsNullOrEmpty(text) || maxLines <= 0) return lines;

                while (text.Length > 0 && lines.Count < maxLines)
                {
                    if (text.Length <= maxCharsPerLine)
                    {
                        lines.Add(text);
                        break;
                    }

                    int breakAt = text.LastIndexOf(' ', maxCharsPerLine - 1);
                    if (breakAt <= 0) breakAt = maxCharsPerLine;

                    lines.Add(text[..breakAt].TrimEnd());
                    text = text[breakAt..].TrimStart();
                }

                return lines;
            }

            /// <summary>
            /// Normalizes a barcode value for Code 128 encoding by stripping all
            /// non-digit characters (e.g. the dash in "02009-0000067") and padding
            /// an odd-length result with a leading zero. The resulting even-length
            /// numeric string lets the encoder switch to Subset C which packs two
            /// digits per symbol - roughly halving the bar count at the same label
            /// width. If the input has no digits, the original value is returned
            /// so alphanumeric identifiers still work.
            /// </summary>
            private static string ToScannableBarcode(string? value)
            {
                if (string.IsNullOrEmpty(value)) return string.Empty;
                var sb = new StringBuilder(value.Length);
                foreach (char c in value)
                {
                    if (c >= '0' && c <= '9') sb.Append(c);
                }
                if (sb.Length == 0) return value;
                if ((sb.Length & 1) == 1) sb.Insert(0, '0');
                return sb.ToString();
            }
        }
    }

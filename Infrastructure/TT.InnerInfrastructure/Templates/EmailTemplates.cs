namespace TT.InnerInfrastructure.Templates
{
    public static class EmailTemplates
    {
        private static string BaseLayout(string headerBgContent, string bodyContent, string footerContent)
        {
            return $@" 
<!DOCTYPE html>
<html lang=""tr"">
<head>
<meta charset=""utf-8"">
<meta http-equiv=""Content-Type"" content=""text/html; charset=utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
<title>TelefonHub</title>
</head>
<body style=""margin:0;padding:0;background-color:#f0f0f5;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;"">

<!-- Wrapper -->
<table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f0f0f5;padding:30px 0;"">
<tr>
<td align=""center"">

    <!-- Logo -->
    <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;"">
    <tr>
        <td align=""center"" style=""padding:20px 0 25px 0;"">
            <span style=""font-size:24px;font-weight:700;color:#1a1a2e;letter-spacing:-0.5px;"">
                &#128241; Telefon<span style=""color:#8b5cf6;"">Hub</span>
            </span>
        </td>
    </tr>
    </table>

    <!-- Main Card -->
    <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;border-radius:16px;overflow:hidden;box-shadow:0 4px 24px rgba(0,0,0,.08);"">
    
    <!-- Header Section with gradient -->
    <tr>
        <td style=""background:linear-gradient(135deg,#1a1a2e 0%,#16213e 50%,#1a1a2e 100%);padding:40px 40px 35px 40px;text-align:center;"">
            <!-- Decorative top border -->
            <div style=""height:4px;background:linear-gradient(90deg,#8b5cf6,#a855f7,#c084fc,#a855f7,#8b5cf6);border-radius:2px;margin:-40px -40px 30px -40px;""></div>
            {headerBgContent}
        </td>
    </tr>

    <!-- Body Section -->
    <tr>
        <td style=""background-color:#ffffff;padding:35px 40px;"">
            {bodyContent}
        </td>
    </tr>

    <!-- Footer Section -->
    <tr>
        <td style=""background-color:#ffffff;padding:0 40px 35px 40px;border-top:1px solid #f0f0f5;"">
            {footerContent}
        </td>
    </tr>

    </table>

    <!-- Bottom disclaimer -->
    <table role=""presentation"" width=""600"" cellpadding=""0"" cellspacing=""0"" style=""max-width:600px;width:100%;"">
    <tr>
        <td align=""center"" style=""padding:25px 20px;color:#94a3b8;font-size:12px;line-height:1.5;"">
            Bu emaili TelefonHub&#39;a kay&#305;t oldu&#287;unuz i&#231;in ald&#305;n&#305;z.<br>
            &#169; {DateTime.Now.Year} TelefonHub. T&#252;m haklar&#305; sakl&#305;d&#305;r.
        </td>
    </tr>
    </table>

</td>
</tr>
</table>

</body>
</html>";
        }

        public static string ActivationEmail(string confirmationLink)
        {
            var header = @"
                <h1 style=""margin:0 0 6px 0;font-size:26px;font-weight:700;color:#ffffff;"">Ho&#351; Geldiniz!</h1>
                <p style=""margin:0 0 20px 0;font-size:16px;color:#c084fc;font-weight:500;"">D&#252;kkan&#305;n&#305;z art&#305;k dijitalde.</p>
                <p style=""margin:0 0 28px 0;font-size:14px;color:#94a3b8;line-height:1.6;"">
                    TelefonHub&#39;a kay&#305;t oldu&#287;unuz i&#231;in te&#351;ekk&#252;rler. Hesab&#305;n&#305;z&#305; aktifle&#351;tirmek i&#231;in a&#351;a&#287;&#305;daki butona t&#305;klay&#305;n &#8212; 2 dakikada haz&#305;rs&#305;n&#305;z.
                </p>

                <!-- CTA Button -->
                <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 auto;"">
                <tr>
                    <td align=""center"" style=""border-radius:10px;background:linear-gradient(135deg,#7c3aed,#8b5cf6);"">
                        <a href=""" + confirmationLink + @""" target=""_blank"" 
                           style=""display:inline-block;padding:14px 36px;font-size:15px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;"">
                            &#9989; Hesab&#305;m&#305; Aktifle&#351;tir
                        </a>
                    </td>
                </tr>
                </table>

                <p style=""margin:18px 0 0 0;font-size:12px;color:#64748b;"">Bu link 24 saat ge&#231;erlidir.</p>";

            var body = @"
                <!-- Features Section -->
                <p style=""margin:0 0 20px 0;font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">HESABINIZDA NELER VAR?</p>

                <!-- Feature 1 -->
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:18px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(139,92,246,.1);text-align:center;line-height:36px;font-size:16px;"">&#128295;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">Tamir Takip Sistemi</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">Barkodlu takip numaras&#305;, durum g&#252;ncelleme ve teslim s&#252;resi uyar&#305;lar&#305;.</span>
                    </td>
                </tr>
                </table>

                <!-- Feature 2 -->
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:18px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(236,72,153,.1);text-align:center;line-height:36px;font-size:16px;"">&#128179;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">Barkodlu Sat&#305;&#351;</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">Saniyeler i&#231;inde sat&#305;&#351; yap&#305;n, stok otomatik d&#252;&#351;s&#252;n, etiket an&#305;nda bas&#305;n.</span>
                    </td>
                </tr>
                </table>

                <!-- Feature 3 -->
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:18px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(59,130,246,.1);text-align:center;line-height:36px;font-size:16px;"">&#128241;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">2. El Cihaz Al&#305;m &amp; Sat&#305;m</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">IMEI, foto&#287;raf, kimlik kayd&#305; ile g&#252;venli 2. el al&#305;m. Vadeli takip dahil.</span>
                    </td>
                </tr>
                </table>

                <!-- Feature 4 -->
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:8px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(16,185,129,.1);text-align:center;line-height:36px;font-size:16px;"">&#128202;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">Detayl&#305; Raporlar</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">G&#252;nl&#252;k gelir, k&#226;r analizi, gider takibi &#8212; 8 farkl&#305; rapor tek ekranda.</span>
                    </td>
                </tr>
                </table>

                <div style=""margin-top:22px;padding:14px 18px;background:rgba(139,92,246,.06);border-radius:10px;text-align:center;"">
                    <span style=""font-size:13px;color:#7c3aed;"">&#9200; <strong>7 g&#252;nl&#252;k deneme s&#252;reniz ba&#351;lad&#305;.</strong></span>
                </div>";

            var footer = @"
                <div style=""text-align:center;padding-top:25px;"">
                    <p style=""margin:0 0 14px 0;font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">SORUNUZ MU VAR? B&#304;ZE ULA&#350;IN</p>
                    
                    <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 auto;"">
                    <tr>
                        <td style=""padding:5px;"">
                            <a href=""mailto:info@yourdomain.com"" style=""display:inline-block;padding:8px 18px;border:1px solid #e2e8f0;border-radius:8px;font-size:13px;color:#64748b;text-decoration:none;"">
                                &#9993; info@yourdomain.com
                            </a>
                        </td>
                    </tr>
                    <tr>
                        <td style=""padding:5px;"">
                            <a href=""tel:+905379185594"" style=""display:inline-block;padding:8px 18px;border:1px solid #e2e8f0;border-radius:8px;font-size:13px;color:#64748b;text-decoration:none;"">
                                &#9742; 0537 918 55 94
                            </a>
                        </td>
                    </tr>
                    </table>
                </div>";

            return BaseLayout(header, body, footer);
        }

        public static string PasswordResetEmail(string resetLink)
        {
            var header = @"
                <div style=""font-size:36px;margin-bottom:16px;"">&#128274;</div>
                <h1 style=""margin:0 0 6px 0;font-size:26px;font-weight:700;color:#ffffff;"">&#350;ifre S&#305;f&#305;rlama</h1>
                <p style=""margin:0 0 20px 0;font-size:16px;color:#c084fc;font-weight:500;"">Hesab&#305;n&#305;za yeniden eri&#351;in.</p>
                <p style=""margin:0 0 28px 0;font-size:14px;color:#94a3b8;line-height:1.6;"">
                    &#350;ifre s&#305;f&#305;rlama talebinde bulundunuz. Yeni &#351;ifrenizi belirlemek i&#231;in a&#351;a&#287;&#305;daki butona t&#305;klay&#305;n.
                </p>

                <!-- CTA Button -->
                <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 auto;"">
                <tr>
                    <td align=""center"" style=""border-radius:10px;background:linear-gradient(135deg,#7c3aed,#8b5cf6);"">
                        <a href=""" + resetLink + @""" target=""_blank"" 
                           style=""display:inline-block;padding:14px 36px;font-size:15px;font-weight:600;color:#ffffff;text-decoration:none;border-radius:10px;"">
                            &#128273; &#350;ifremi S&#305;f&#305;rla
                        </a>
                    </td>
                </tr>
                </table>

                <p style=""margin:18px 0 0 0;font-size:12px;color:#64748b;"">Bu link 24 saat ge&#231;erlidir.</p>";

            var body = @"
                <!-- Security Info -->
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:20px;"">
                <tr>
                    <td style=""padding:18px;background:rgba(245,158,11,.06);border-radius:10px;border-left:4px solid #f59e0b;"">
                        <strong style=""font-size:14px;color:#92400e;"">&#9888;&#65039; G&#252;venlik Uyar&#305;s&#305;</strong><br>
                        <span style=""font-size:13px;color:#78716c;line-height:1.6;"">
                            E&#287;er bu &#351;ifre s&#305;f&#305;rlama talebini siz yapmad&#305;ysan&#305;z, bu e-postay&#305; dikkate almay&#305;n. Hesab&#305;n&#305;z g&#252;vende kalacakt&#305;r.
                        </span>
                    </td>
                </tr>
                </table>

                <!-- Tips Section -->
                <p style=""margin:0 0 16px 0;font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">G&#220;VENL&#304; &#350;&#304;FRE &#304;PU&#199;LARI</p>

                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:14px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(16,185,129,.1);text-align:center;line-height:36px;font-size:16px;"">&#9989;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">En az 8 karakter kullan&#305;n</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">B&#252;y&#252;k harf, k&#252;&#231;&#252;k harf, rakam ve &#246;zel karakter i&#231;ermeli.</span>
                    </td>
                </tr>
                </table>

                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:14px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(59,130,246,.1);text-align:center;line-height:36px;font-size:16px;"">&#128274;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">Benzersiz &#351;ifre tercih edin</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">Di&#287;er hesaplar&#305;n&#305;zla ayn&#305; &#351;ifreyi kullanmaktan ka&#231;&#305;n&#305;n.</span>
                    </td>
                </tr>
                </table>

                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:8px;"">
                <tr>
                    <td width=""40"" valign=""top"">
                        <div style=""width:36px;height:36px;border-radius:10px;background:rgba(139,92,246,.1);text-align:center;line-height:36px;font-size:16px;"">&#128683;</div>
                    </td>
                    <td style=""padding-left:12px;"">
                        <strong style=""font-size:14px;color:#1a1a2e;"">Ki&#351;isel bilgi kullanmay&#305;n</strong><br>
                        <span style=""font-size:13px;color:#64748b;"">&#304;sim, do&#287;um tarihi veya telefon numaras&#305; gibi bilgileri &#351;ifrenizde kullanmay&#305;n.</span>
                    </td>
                </tr>
                </table>";

            var footer = @"
                <div style=""text-align:center;padding-top:25px;"">
                    <p style=""margin:0 0 14px 0;font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">SORUNUZ MU VAR? B&#304;ZE ULA&#350;IN</p>
                    
                    <table role=""presentation"" cellpadding=""0"" cellspacing=""0"" style=""margin:0 auto;"">
                    <tr>
                        <td style=""padding:5px;"">
                            <a href=""mailto:info@yourdomain.com"" style=""display:inline-block;padding:8px 18px;border:1px solid #e2e8f0;border-radius:8px;font-size:13px;color:#64748b;text-decoration:none;"">
                                &#9993; info@yourdomain.com
                            </a>
                        </td>
                    </tr>
                    <tr>
                        <td style=""padding:5px;"">
                            <a href=""tel:+905379185594"" style=""display:inline-block;padding:8px 18px;border:1px solid #e2e8f0;border-radius:8px;font-size:13px;color:#64748b;text-decoration:none;"">
                                &#9742; 0537 918 55 94
                            </a>
                        </td>
                    </tr>
                    </table>
                </div>";

            return BaseLayout(header, body, footer);
        }

        public static string SupportNotificationEmail(string tenantName, string subject, string messagePreview, string conversationType)
        {
            var header = @"
                <div style=""font-size:36px;margin-bottom:16px;"">&#128172;</div>
                <h1 style=""margin:0 0 6px 0;font-size:26px;font-weight:700;color:#ffffff;"">" + conversationType + @"</h1>
                <p style=""margin:0 0 20px 0;font-size:16px;color:#c084fc;font-weight:500;"">Canl&#305; destek hatt&#305;nda yeni bir mesaj var.</p>";

            var body = $@"
                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:20px;"">
                <tr>
                    <td style=""padding:18px;background:rgba(139,92,246,.06);border-radius:10px;border-left:4px solid #8b5cf6;"">
                        <strong style=""font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">M&#220;&#350;TER&#304;</strong><br>
                        <span style=""font-size:15px;color:#1a1a2e;font-weight:600;"">{System.Net.WebUtility.HtmlEncode(tenantName)}</span>
                    </td>
                </tr>
                </table>

                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:20px;"">
                <tr>
                    <td style=""padding:18px;background:rgba(59,130,246,.06);border-radius:10px;border-left:4px solid #3b82f6;"">
                        <strong style=""font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">KONU</strong><br>
                        <span style=""font-size:15px;color:#1a1a2e;font-weight:600;"">{System.Net.WebUtility.HtmlEncode(subject)}</span>
                    </td>
                </tr>
                </table>

                <table role=""presentation"" width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""margin-bottom:20px;"">
                <tr>
                    <td style=""padding:18px;background:rgba(16,185,129,.06);border-radius:10px;border-left:4px solid #10b981;"">
                        <strong style=""font-size:11px;font-weight:600;color:#94a3b8;letter-spacing:2px;text-transform:uppercase;"">MESAJ</strong><br>
                        <span style=""font-size:14px;color:#374151;line-height:1.6;"">{System.Net.WebUtility.HtmlEncode(messagePreview)}</span>
                    </td>
                </tr>
                </table>

                <div style=""text-align:center;margin-top:24px;"">
                    <span style=""font-size:13px;color:#64748b;"">Admin panelinden yan&#305;t verebilirsiniz.</span>
                </div>";

            var footer = @"
                <div style=""text-align:center;padding-top:25px;"">
                    <p style=""margin:0;font-size:12px;color:#94a3b8;"">Bu bildirim TelefonHub canl&#305; destek sistemi taraf&#305;ndan otomatik g&#246;nderilmi&#351;tir.</p>
                </div>";

            return BaseLayout(header, body, footer);
        }
    }
}

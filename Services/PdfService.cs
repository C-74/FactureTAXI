using System;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using FactureTAXI.Models;

namespace FactureTAXI.Services
{
    public class PdfService
    {
        static PdfService()
        {
            // QuestPDF Community License Setup
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public void GenerateInvoicePdf(Facture invoice, CompanyInfo company, string filePath)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10.5f).FontColor(Colors.Grey.Darken3));

                    // Header: Logo on left, "Facture" text on right
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            if (!string.IsNullOrEmpty(company.LogoPath) && File.Exists(company.LogoPath))
                            {
                                try
                                {
                                    col.Item().Height(60).Image(company.LogoPath);
                                }
                                catch
                                {
                                    RenderTextLogo(col, company.Nom);
                                }
                            }
                            else
                            {
                                RenderTextLogo(col, company.Nom);
                            }
                        });

                        row.RelativeItem().AlignRight().AlignMiddle().Column(col =>
                        {
                            col.Item().Text("Facture")
                                .FontFamily("Segoe UI")
                                .FontSize(36)
                                .ExtraBold()
                                .FontColor("#3B5F7F"); // Dark slate blue matching the image
                        });
                    });

                    // Main Content
                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(col =>
                    {
                        // Issuer details (left) & Invoice metadata (right)
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text(company.Nom).Bold().FontSize(13).FontColor("#3B5F7F");
                                c.Item().Text(company.Adresse).LineHeight(1.2f);
                                c.Item().Text(company.Telephone);
                                if (!string.IsNullOrEmpty(company.Email)) c.Item().Text(company.Email);
                                c.Item().Text($"N°SIRET : {company.Siret}").FontSize(9.5f).FontColor(Colors.Grey.Darken2);
                            });

                            row.RelativeItem().AlignRight().Column(c =>
                            {
                                // We parse the date to format it as long date if possible
                                string formattedDate = invoice.Date;
                                if (DateTime.TryParseExact(invoice.Date, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt) ||
                                    DateTime.TryParse(invoice.Date, out dt))
                                {
                                    formattedDate = dt.ToString("d MMMM yyyy", new System.Globalization.CultureInfo("fr-FR"));
                                }

                                c.Item().Text($"Date : {formattedDate}").Bold();
                                c.Item().Text($"N° de facture : {invoice.Numero}").Bold();
                            });
                        });

                        // Accent line divider
                        col.Item().PaddingVertical(10).Height(1.5f).Background("#3B5F7F");

                        // Client billing info block
                        col.Item().PaddingBottom(20).Row(row =>
                        {
                            row.RelativeItem(1.2f).PaddingLeft(20).Column(c =>
                            {
                                c.Item().Text("À :").Bold().FontColor("#3B5F7F");
                                if (invoice.Client != null)
                                {
                                    c.Item().Text(invoice.Client.Nom).Bold().FontSize(11);
                                    c.Item().Text(invoice.Client.Adresse).LineHeight(1.2f);
                                    if (!string.IsNullOrEmpty(invoice.Client.Telephone)) c.Item().Text(invoice.Client.Telephone);
                                }
                                else
                                {
                                    c.Item().Text("Client non renseigné");
                                }
                            });

                            row.RelativeItem(0.8f).AlignRight().Column(c =>
                            {
                                if (invoice.Client != null)
                                {
                                    if (!string.IsNullOrEmpty(invoice.Client.Siret))
                                        c.Item().Text($"N°SIRET : {invoice.Client.Siret}").FontSize(9.5f);
                                    
                                    if (!string.IsNullOrEmpty(invoice.Client.CodeEngagement))
                                        c.Item().Text($"Code engagement : {invoice.Client.CodeEngagement}").FontSize(9.5f);

                                    if (!string.IsNullOrEmpty(invoice.Client.CodeService))
                                        c.Item().Text($"Code service : {invoice.Client.CodeService}").FontSize(9.5f);
                                }
                            });
                        });

                        // Invoice Details Grid Table
                        col.Item().Table(table =>
                        {
                            // Define columns
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(50);   // Qté
                                columns.RelativeColumn(3);    // Description
                                columns.ConstantColumn(100);  // Prix unitaire
                                columns.ConstantColumn(120);  // Total de la ligne
                            });

                            // Table Header
                            table.Header(header =>
                            {
                                header.Cell().Background("#3B5F7F").Padding(6).AlignCenter().Text("Qté").Bold().FontColor(Colors.White);
                                header.Cell().Background("#3B5F7F").Padding(6).Text("Description").Bold().FontColor(Colors.White);
                                header.Cell().Background("#3B5F7F").Padding(6).AlignRight().Text("Prix unitaire").Bold().FontColor(Colors.White);
                                header.Cell().Background("#3B5F7F").Padding(6).AlignRight().Text("Total de la ligne").Bold().FontColor(Colors.White);
                            });

                            // Subheader row (Period / Student info) if provided
                            bool hasPeriod = !string.IsNullOrEmpty(invoice.PeriodStart) && !string.IsNullOrEmpty(invoice.PeriodEnd);
                            bool hasStudent = !string.IsNullOrEmpty(invoice.StudentName);
                            if (hasPeriod || hasStudent)
                            {
                                table.Cell().ColumnSpan(4).Background("#E9EEF4").PaddingHorizontal(10).PaddingVertical(6).Column(c =>
                                {
                                    string text = "";
                                    if (hasStudent)
                                    {
                                        var names = invoice.StudentName.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                                                                       .Select(n => n.Trim())
                                                                       .ToList();
                                        if (names.Count > 1)
                                        {
                                            text += $"Prises en charge élèves : {string.Join(", ", names)}";
                                        }
                                        else
                                        {
                                            text += $"Prise en charge élève {names.FirstOrDefault()}";
                                        }
                                    }
                                    if (hasPeriod) text += $" (période du {invoice.PeriodStart} au {invoice.PeriodEnd})";
                                    c.Item().Text(text).Bold().FontColor("#3B5F7F").FontSize(10);
                                });
                            }

                            // Items rows
                            int rowIndex = 0;
                            foreach (var line in invoice.Lignes)
                            {
                                string bgColor = rowIndex % 2 == 0 ? "#F8FAFC" : "#E9EEF4";

                                table.Cell().Background(bgColor).Padding(6).AlignCenter().Text($"{line.Quantite}");
                                table.Cell().Background(bgColor).Padding(6).Text(line.Libelle);
                                table.Cell().Background(bgColor).Padding(6).AlignRight().Text($"{line.PrixApplique:N2}");
                                table.Cell().Background(bgColor).Padding(6).AlignRight().Text($"{line.TotalLigne:N2}");

                                rowIndex++;
                            }

                            // Empty decorative rows to mimic the excel grid look if fewer items are added
                            for (int i = rowIndex; i < 10; i++)
                            {
                                string bgColor = i % 2 == 0 ? "#F8FAFC" : "#E9EEF4";

                                table.Cell().Background(bgColor).Padding(6).Text("");
                                table.Cell().Background(bgColor).Padding(6).Text("");
                                table.Cell().Background(bgColor).Padding(6).Text("");
                                table.Cell().Background(bgColor).Padding(6).Text("");
                            }
                        });

                        col.Item().PaddingTop(15).Row(row =>
                        {
                            row.RelativeItem();
                            row.ConstantItem(250).Column(totalsCol =>
                            {
                                totalsCol.Item().Row(r =>
                                {
                                    r.RelativeItem().Text("Sous-total").Bold();
                                    r.ConstantItem(100).AlignRight().Text($"{invoice.SousTotal:N2} €");
                                });

                                totalsCol.Item().Row(r =>
                                {
                                    r.RelativeItem().Text("T.V.A.").FontColor(Colors.Grey.Darken1);
                                    r.ConstantItem(100).AlignRight().Text(invoice.Tva > 0 ? $"{invoice.Tva:N2} €" : "");
                                });

                                totalsCol.Item().PaddingTop(5).Row(r =>
                                {
                                    r.RelativeItem().Text("Total").Bold().FontSize(13).FontColor("#3B5F7F");
                                    r.ConstantItem(100).AlignRight().Text($"{invoice.Total:N2} €").Bold().FontSize(13).FontColor("#3B5F7F");
                                });
                            });
                        });
                    });

                    // Footer: Thank you & Bank Details
                    page.Footer().Column(col =>
                    {
                        col.Item().AlignCenter().Text("Nous vous remercions de votre confiance!")
                            .FontFamily("Segoe UI")
                            .FontSize(12)
                            .Bold()
                            .Italic()
                            .FontColor("#3B5F7F");

                        col.Item().PaddingTop(5).AlignCenter().Text($"{company.Nom} | {company.Adresse.Replace("\n", ", ")} | Tél: {company.Telephone} | {company.Email}")
                            .FontSize(8.5f)
                            .FontColor(Colors.Grey.Darken2);

                        col.Item().AlignCenter().Text($"SIRET : {company.Siret}  |  IBAN : {company.Iban}  |  BIC : {company.Bic}")
                            .FontSize(8.5f)
                            .Bold()
                            .FontColor(Colors.Grey.Darken2);
                    });
                });
            }).GeneratePdf(filePath);
        }

        public void GenerateProximitiPdf(ProximitiSession session, CompanyInfo company, string filePath)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontFamily("Segoe UI").FontSize(10).FontColor(Colors.Grey.Darken3));

                    // Header: Logo and Title
                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            if (!string.IsNullOrEmpty(company.LogoPath) && File.Exists(company.LogoPath))
                            {
                                try
                                {
                                    col.Item().Height(50).Image(company.LogoPath);
                                }
                                catch
                                {
                                    RenderTextLogo(col, company.Nom);
                                }
                            }
                            else
                            {
                                RenderTextLogo(col, company.Nom);
                            }
                        });

                        row.RelativeItem().AlignRight().AlignMiddle().Column(col =>
                        {
                            col.Item().Text("Fiche Proximiti")
                                .FontFamily("Segoe UI")
                                .FontSize(24)
                                .ExtraBold()
                                .FontColor("#2A8071"); // Nice dark green/teal accent for Proximiti

                            col.Item().Text("Compteur de courses taxi")
                                .FontSize(11)
                                .Italic()
                                .FontColor(Colors.Grey.Darken2);
                        });
                    });

                    // Content
                    page.Content().PaddingVertical(0.8f, Unit.Centimetre).Column(col =>
                    {
                        // Details Info Box
                        col.Item().Background(Colors.Grey.Lighten4).Padding(10).Row(row =>
                        {
                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("Prestataire :").Bold().FontColor("#2A8071");
                                c.Item().Text(company.Nom).Bold();
                                c.Item().Text($"Siret: {company.Siret}");
                                c.Item().Text($"Tél: {company.Telephone}");
                            });

                            row.RelativeItem().Column(c =>
                            {
                                c.Item().Text("Détails Session :").Bold().FontColor("#2A8071");
                                c.Item().Text($"Nom: {session.Nom}").Bold();
                                c.Item().Text($"Date d'édition: {session.DateCreation}");
                                if (session.Client != null)
                                {
                                    c.Item().Text($"Client: {session.Client.Nom}");
                                }
                            });
                        });

                        col.Item().PaddingTop(15).Table(table =>
                        {
                            // Columns
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(40);  // N° de course
                                columns.ConstantColumn(80);  // Date
                                columns.ConstantColumn(80);  // Heure prise en charge
                                columns.RelativeColumn(1);   // Lieu départ
                                columns.RelativeColumn(1);   // Lieu arrivée
                                columns.ConstantColumn(100); // Prise en charge (OUI/NON)
                            });

                            // Table Header
                            table.Header(header =>
                            {
                                header.Cell().Background("#2A8071").Padding(5).AlignCenter().Text("N°").Bold().FontColor(Colors.White);
                                header.Cell().Background("#2A8071").Padding(5).AlignCenter().Text("Date").Bold().FontColor(Colors.White);
                                header.Cell().Background("#2A8071").Padding(5).AlignCenter().Text("Heure").Bold().FontColor(Colors.White);
                                header.Cell().Background("#2A8071").Padding(5).Text("Lieu de départ").Bold().FontColor(Colors.White);
                                header.Cell().Background("#2A8071").Padding(5).Text("Lieu d'arrivée").Bold().FontColor(Colors.White);
                                header.Cell().Background("#2A8071").Padding(5).AlignCenter().Text("Prise en charge").Bold().FontColor(Colors.White);
                            });

                            // Rows
                            int rowIndex = 0;
                            foreach (var course in session.Courses)
                            {
                                string bgColor = rowIndex % 2 == 0 ? "#FFFFFF" : "#F4F9F8";

                                table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).AlignCenter().Text($"{course.NumCourse}");
                                table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).AlignCenter().Text(course.Date);
                                table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).AlignCenter().Text(course.Heure);
                                table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Text(course.LieuDepart);
                                table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Text(course.LieuArrivee);
                                
                                var cell = table.Cell().Background(bgColor).Padding(5).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).AlignCenter();
                                if (course.IsPriseEnCharge)
                                    cell.Text("OUI").Bold().FontColor("#2A8071");
                                else
                                    cell.Text("ABSENT").Bold().FontColor(Colors.Grey.Darken1);

                                rowIndex++;
                            }

                            if (rowIndex == 0)
                            {
                                table.Cell().ColumnSpan(6).Padding(20).AlignCenter().Text("Aucune course enregistrée dans cette session.").Italic();
                            }
                        });

                        // Session summary info at bottom
                        int totalCourses = session.Courses.Count;
                        int totalPriseEnCharge = 0;
                        foreach (var c in session.Courses)
                            if (c.IsPriseEnCharge) totalPriseEnCharge++;

                        col.Item().PaddingTop(20).AlignRight().Column(summary =>
                        {
                            summary.Item().Text($"Nombre total de courses : {totalCourses}").Bold();
                            summary.Item().Text($"Nombre total de prises en charge (OUI) : {totalPriseEnCharge}").Bold().FontColor("#2A8071");
                        });
                    });

                    // Footer
                    page.Footer().Column(col =>
                    {
                        col.Item().Height(1).Background(Colors.Grey.Lighten2);
                        col.Item().PaddingTop(5).AlignCenter().Text($"{company.Nom} | {company.Adresse.Replace("\n", ", ")} | Tél: {company.Telephone} | {company.Email}")
                            .FontSize(8.5f)
                            .FontColor(Colors.Grey.Darken2);

                        col.Item().AlignCenter().Text($"SIRET : {company.Siret}  |  IBAN : {company.Iban}  |  BIC : {company.Bic}")
                            .FontSize(8.5f)
                            .Bold()
                            .FontColor(Colors.Grey.Darken2);
                    });
                });
            }).GeneratePdf(filePath);
        }

        private void RenderTextLogo(ColumnDescriptor col, string companyName)
        {
            col.Item().Row(r =>
            {
                // A decorative vector element representing a taxi light or simple pillar matching "TAXI de la colonne"
                r.ConstantItem(12).Width(4).Background("#3B5F7F");
                r.RelativeItem().PaddingLeft(5).Column(c =>
                {
                    c.Item().Text(companyName)
                        .FontFamily("Segoe UI")
                        .FontSize(20)
                        .ExtraBold()
                        .FontColor("#3B5F7F");
                    c.Item().Text("Transport de personnes")
                        .FontSize(9)
                        .Italic()
                        .FontColor(Colors.Grey.Darken1);
                });
            });
        }
    }
}

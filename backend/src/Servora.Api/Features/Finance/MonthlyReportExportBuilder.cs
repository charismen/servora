using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Servora.Api.Features.Settings;

namespace Servora.Api.Features.Finance;

public static class MonthlyReportExportBuilder
{
    private static readonly NumberFormatInfo CommaDecimalFormat = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = [3]
    };

    private static readonly NumberFormatInfo DotDecimalFormat = new()
    {
        NumberGroupSeparator = ",",
        NumberDecimalSeparator = ".",
        NumberGroupSizes = [3]
    };

    public static string FormatCurrency(decimal amount, string? currencyCode)
    {
        var meta = CurrencyCountryCatalog.GetCurrency(currencyCode);
        var dp = Math.Clamp(meta.DecimalPlaces, 0, 4);
        var sign = amount < 0m ? "-" : string.Empty;
        var abs = FinancialLedgerCalculator.RoundMoney(Math.Abs(amount), dp);

        string numPattern = dp switch
        {
            0 => "#,##0",
            3 => "#,##0.000",
            _ => "#,##0.00"
        };

        var nfi = meta.Code is "IDR" or "VND" ? CommaDecimalFormat : DotDecimalFormat;
        var formatted = abs.ToString(numPattern, nfi);
        return $"{sign}{meta.Symbol} {formatted}";
    }

    public static byte[] BuildCsv(
        MonthlyFinancialReportDto report,
        MonthlyDistributionDto? distribution,
        ShopProfileSettings shopProfile,
        string preparedByName,
        DateTimeOffset generatedAtLocal,
        string locale)
    {
        var isId = string.Equals(locale, "id", StringComparison.OrdinalIgnoreCase);
        var currencyMeta = CurrencyCountryCatalog.GetCurrency(shopProfile.CurrencyCode);
        var currency = currencyMeta.Code;
        string Fmt(decimal val) => Csv(FormatCurrency(val, currency));

        var sb = new StringBuilder();
        var shopTitle = string.IsNullOrWhiteSpace(shopProfile.ShopName) ? "SERVORA" : shopProfile.ShopName.Trim().ToUpperInvariant();
        sb.AppendLine(Csv(shopTitle));

        if (!string.IsNullOrWhiteSpace(shopProfile.Address))
        {
            sb.AppendLine(Csv(shopProfile.Address.Replace("\r\n", ", ").Replace('\n', ' ').Trim()));
        }

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(shopProfile.PhoneNumber)) contactParts.Add($"Tel: {shopProfile.PhoneNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(shopProfile.WhatsAppNumber)) contactParts.Add($"WA: {shopProfile.WhatsAppNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(shopProfile.Email)) contactParts.Add(shopProfile.Email.Trim());
        if (shopProfile.TaxEnabled && !string.IsNullOrWhiteSpace(shopProfile.TaxRegistrationNumber))
            contactParts.Add($"{(string.IsNullOrWhiteSpace(shopProfile.TaxLabel) ? "Tax" : shopProfile.TaxLabel.Trim())} ID: {shopProfile.TaxRegistrationNumber.Trim()}");

        if (contactParts.Count > 0)
        {
            sb.AppendLine(Csv(string.Join(" | ", contactParts)));
        }

        sb.AppendLine();
        sb.AppendLine(string.Join(',',
            Csv(isId ? "LAPORAN KEUANGAN BULANAN" : "MONTHLY FINANCIAL REPORT"),
            Csv(report.MonthLabel)));
        sb.AppendLine(string.Join(',',
            Csv(isId ? "Status Periode" : "Period Status"),
            Csv(report.IsClosed ? (isId ? "Ditutup & Dikunci" : "Closed & Locked") : (isId ? "Terbuka" : "Open")),
            Csv(isId ? "Mata Uang" : "Currency"),
            Csv(currency)));
        sb.AppendLine(string.Join(',',
            Csv(isId ? "Integritas Buku Kas" : "Ledger Integrity"),
            Csv(report.LedgerBalanced ? (isId ? "Seimbang" : "Balanced") : (isId ? "Tidak Seimbang" : "Out of Balance")),
            Csv(isId ? "Transfer Antar Akun" : "Inter-Account Transfers"),
            Csv(report.TransfersBalanced ? (isId ? "Seimbang (Net Nol)" : "Balanced (Net Zero)") : (isId ? "Selisih" : "Unbalanced"))));
        sb.AppendLine(string.Join(',',
            Csv(isId ? "Disiapkan Oleh" : "Prepared By"),
            Csv(preparedByName),
            Csv(isId ? "Tanggal Ekspor" : "Exported At"),
            Csv(generatedAtLocal.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))));

        sb.AppendLine();
        sb.AppendLine(Csv(isId ? "1. RINGKASAN EKSEKUTIF" : "1. EXECUTIVE SUMMARY"));
        sb.AppendLine(string.Join(',', Csv(isId ? "Metrik" : "Metric"), Csv(isId ? "Nilai" : "Amount")));
        sb.AppendLine(string.Join(',', Csv(isId ? "Pendapatan Bersih (Setelah Refund)" : "Net Revenue (After Refunds)"), Fmt(report.Pnl.NetRevenue)));
        sb.AppendLine(string.Join(',', Csv(isId ? "Total Pengeluaran Operasional" : "Total Operating Outflows"), Fmt(report.Pnl.TotalOperatingOutflows)));
        sb.AppendLine(string.Join(',', Csv(isId ? "Arus Kas Bersih Bulanan" : "Net Monthly Cashflow"), Fmt(report.Pnl.NetCashflow)));
        sb.AppendLine(string.Join(',', Csv(isId ? "Total Saldo Awal" : "Opening Total Balance"), Fmt(report.OpeningTotalBalance)));
        sb.AppendLine(string.Join(',', Csv(isId ? "Total Saldo Akhir" : "Closing Total Balance"), Fmt(report.ClosingTotalBalance)));

        sb.AppendLine();
        sb.AppendLine(Csv(isId ? "2. LABA RUGI & PENGAMAN AKRUAL" : "2. PROFIT & LOSS & ACCRUAL GUARDRAIL"));
        sb.AppendLine(string.Join(',', Csv(isId ? "Pos Keuangan" : "Line Item"), Csv(isId ? "Nominal" : "Amount")));
        foreach (var (label, amount) in GetPnlRows(report, isId))
        {
            sb.AppendLine(string.Join(',', Csv(label), Fmt(amount)));
        }

        sb.AppendLine();
        sb.AppendLine(Csv(isId ? "3. RINCIAN BIAYA PER KATEGORI" : "3. COSTS BY CATEGORY"));
        sb.AppendLine(string.Join(',',
            Csv(isId ? "Kategori" : "Category"),
            Csv(isId ? "Klasifikasi" : "Classification"),
            Csv(isId ? "Jumlah Transaksi" : "Transactions"),
            Csv(isId ? "Total" : "Total Amount")));
        foreach (var cat in report.CostsByCategory)
        {
            var kindLabel = cat.IsPostProfitAllocation
                ? (isId ? "Alokasi Pasca-Laba" : "Post-Profit Allocation")
                : (isId ? "Biaya Operasional" : "Operating Cost");
            sb.AppendLine(string.Join(',',
                Csv(cat.CategoryName),
                Csv(kindLabel),
                cat.TransactionCount.ToString(CultureInfo.InvariantCulture),
                Fmt(cat.TotalAmount)));
        }
        sb.AppendLine(string.Join(',',
            Csv(isId ? "TOTAL BIAYA TERKATEGORI" : "TOTAL CATEGORIZED COSTS"),
            "",
            report.CostsByCategory.Sum(c => c.TransactionCount).ToString(CultureInfo.InvariantCulture),
            Fmt(report.CostsByCategory.Sum(c => c.TotalAmount))));

        if (report.TaxSummary is not null)
        {
            sb.AppendLine();
            sb.AppendLine(Csv(isId ? "4. RINGKASAN PAJAK BULANAN" : "4. MONTHLY TAX SUMMARY"));
            sb.AppendLine(string.Join(',', Csv(isId ? "Metrik Pajak" : "Tax Metric"), Csv(isId ? "Nominal" : "Amount")));
            sb.AppendLine(string.Join(',', Csv(isId ? "Pajak Keluaran Dipungut" : "Output Tax Collected"), Fmt(report.TaxSummary.OutputTaxCollected)));
            sb.AppendLine(string.Join(',', Csv(isId ? "Pajak Keluaran Direfund" : "Output Tax Refunded"), Fmt(report.TaxSummary.OutputTaxRefunded)));
            sb.AppendLine(string.Join(',', Csv(isId ? "Pajak Keluaran Bersih" : "Net Output Tax"), Fmt(report.TaxSummary.NetOutputTax)));
            sb.AppendLine(string.Join(',', Csv(isId ? "Pajak Masukan Dibayar" : "Input Tax Paid"), Fmt(report.TaxSummary.InputTaxPaid)));
            sb.AppendLine(string.Join(',', Csv(isId ? "Pajak Terutang Bersih" : "Net Tax Payable"), Fmt(report.TaxSummary.NetTaxPayable)));

            if (report.TaxSummary.RatesBreakdown.Count > 0)
            {
                sb.AppendLine(string.Join(',',
                    Csv(isId ? "Tarif Pajak" : "Tax Rate"),
                    Csv(isId ? "Persentase" : "Rate %"),
                    Csv(isId ? "Cakupan" : "Scope"),
                    Csv(isId ? "Transaksi" : "Transactions"),
                    Csv(isId ? "Dasar Pengenaan Pajak" : "Taxable Base"),
                    Csv(isId ? "Nominal Pajak" : "Tax Amount")));
                foreach (var rate in report.TaxSummary.RatesBreakdown)
                {
                    sb.AppendLine(string.Join(',',
                        Csv(rate.TaxRateName),
                        Csv($"{rate.TaxRatePercent:0.##}%"),
                        Csv(rate.Scope),
                        rate.TransactionCount.ToString(CultureInfo.InvariantCulture),
                        Fmt(rate.NetTaxableAmount),
                        Fmt(rate.TaxAmount)));
                }
            }
        }

        sb.AppendLine();
        sb.AppendLine(Csv(isId ? "5. REKONSILIASI SALDO AKUN" : "5. ACCOUNT BALANCE RECONCILIATION"));
        sb.AppendLine(string.Join(',', GetPocketHeaders(isId).Select(Csv)));
        foreach (var row in report.PocketRows)
        {
            sb.AppendLine(string.Join(',',
                Csv(row.PocketName),
                Csv(row.PocketType),
                Fmt(row.OpeningBalance),
                Fmt(row.TicketSalesIn),
                Fmt(row.StandaloneSalesIn),
                Fmt(row.CapitalInjectionsIn),
                Fmt(row.TransfersIn),
                Fmt(row.TotalInflows),
                Fmt(row.PurchasesOut),
                Fmt(row.CostsOut),
                Fmt(row.PayrollOut),
                Fmt(row.RefundsOut),
                Fmt(row.DistributionAllocationsOut),
                Fmt(row.OwnerDrawsOut),
                Fmt(row.TransfersOut),
                Fmt(row.TotalOutflows),
                Fmt(row.NetChange),
                Fmt(row.ClosingBalance)));
        }
        sb.AppendLine(string.Join(',',
            Csv(isId ? "TOTAL KESELURUHAN" : "GRAND TOTAL"),
            "",
            Fmt(report.OpeningTotalBalance),
            Fmt(report.Pnl.TicketSalesRevenue),
            Fmt(report.Pnl.StandaloneSalesRevenue),
            Fmt(report.Pnl.CapitalInjectionsTotal),
            Fmt(report.TotalTransfersIn),
            Fmt(report.TotalInflows),
            Fmt(report.Pnl.PurchasesTotal),
            Fmt(report.Pnl.CostsTotal),
            Fmt(report.Pnl.PayrollPaidTotal),
            Fmt(report.Pnl.RefundsTotal),
            Fmt(report.Pnl.DistributionAllocationsTotal),
            Fmt(report.Pnl.OwnerDrawsTotal),
            Fmt(report.TotalTransfersOut),
            Fmt(report.TotalOutflows),
            Fmt(report.TotalInflows - report.TotalOutflows),
            Fmt(report.ClosingTotalBalance)));

        var distExport = ResolveExportDistribution(report, distribution);
        if (distExport is not null && distExport.Lines.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine(Csv(isId ? "6. DISTRIBUSI LABA BULANAN (WATERFALL)" : "6. MONTHLY PROFIT DISTRIBUTION (WATERFALL)"));
            sb.AppendLine(string.Join(',', Csv("Status"), Csv(distExport.Status), Csv(isId ? "Mode Basis" : "Base Mode"), Csv(distExport.BaseMode)));
            foreach (var (label, amount) in GetDistributionSummaryRows(distExport, isId))
            {
                sb.AppendLine(string.Join(',', Csv(label), Fmt(amount)));
            }

            sb.AppendLine();
            sb.AppendLine(string.Join(',', GetDistributionLineHeaders(isId).Select(Csv)));
            foreach (var line in distExport.Lines)
            {
                sb.AppendLine(string.Join(',',
                    Csv(line.Label),
                    Csv(line.LineKind),
                    Fmt(line.ComputedAmount),
                    Fmt(line.RoundingAdjustment),
                    Fmt(line.FinalAmount),
                    Csv(line.SourceName),
                    Csv(line.TargetOrCategoryName),
                    Csv(line.IsSkipped ? (isId ? "Dilewati" : "Skipped") : (isId ? "Aktif" : "Active"))));
            }
        }

        sb.AppendLine();
        if (report.Closure is not null)
        {
            sb.AppendLine(string.Join(',',
                Csv(isId ? "Ditutup Oleh" : "Closed By"),
                Csv(report.Closure.ClosedByName),
                Csv(isId ? "Catatan Penutupan" : "Closure Notes"),
                Csv(report.Closure.Notes ?? "—")));
        }
        sb.AppendLine(string.Join(',',
            Csv(isId ? "Disiapkan Oleh" : "Prepared By"),
            Csv(preparedByName),
            Csv(isId ? "Disetujui Oleh" : "Approved By"),
            Csv("________________________")));

        var preamble = Encoding.UTF8.GetPreamble();
        var bodyBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[preamble.Length + bodyBytes.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(bodyBytes, 0, result, preamble.Length, bodyBytes.Length);
        return result;
    }

    public static byte[] BuildXlsx(
        MonthlyFinancialReportDto report,
        MonthlyDistributionDto? distribution,
        ShopProfileSettings shopProfile,
        string preparedByName,
        DateTimeOffset generatedAtLocal,
        string locale)
    {
        var isId = string.Equals(locale, "id", StringComparison.OrdinalIgnoreCase);
        var currencyMeta = CurrencyCountryCatalog.GetCurrency(shopProfile.CurrencyCode);
        var currency = currencyMeta.Code;
        var distExport = ResolveExportDistribution(report, distribution);
        var includeDist = distExport is not null && (distExport.Lines.Count > 0 || distExport.IsExecutedOrDraft);

        var sheets = new List<(string Name, XDocument Xml)>
        {
            (SanitizeSheetName(isId ? "Ringkasan & Laba Rugi" : "Summary & P&L"), BuildSummarySheet(report, shopProfile, preparedByName, generatedAtLocal, isId)),
            (SanitizeSheetName(isId ? "Rekonsiliasi Akun" : "Account Reconciliation"), BuildPocketSheet(report, shopProfile, generatedAtLocal, isId))
        };

        if (includeDist && distExport is not null)
        {
            sheets.Add((SanitizeSheetName(isId ? "Distribusi Laba" : "Profit Distribution"), BuildDistributionSheet(distExport, shopProfile, generatedAtLocal, isId)));
        }

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXmlEntry(zip, "[Content_Types].xml", BuildContentTypesXml(sheets.Count));
            WriteXmlEntry(zip, "_rels/.rels", BuildRootRelsXml());
            WriteXmlEntry(zip, "xl/workbook.xml", BuildWorkbookXml(sheets.Select(s => s.Name).ToList()));
            WriteXmlEntry(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRelsXml(sheets.Count));
            WriteXmlEntry(zip, "xl/styles.xml", BuildStylesXml(currency));

            for (var i = 0; i < sheets.Count; i++)
            {
                WriteXmlEntry(zip, $"xl/worksheets/sheet{i + 1}.xml", sheets[i].Xml);
            }
        }

        return ms.ToArray();
    }

    private sealed record ExportDistributionLine(
        string Label,
        string LineKind,
        decimal ComputedAmount,
        decimal RoundingAdjustment,
        decimal FinalAmount,
        string SourceName,
        string TargetOrCategoryName,
        bool IsSkipped);

    private sealed record ExportDistributionData(
        string MonthLabel,
        string Status,
        string BaseMode,
        bool IsExecutedOrDraft,
        decimal DistributableBaseAmount,
        decimal AccrualProfitReference,
        decimal TotalAllocations,
        decimal TotalSavingsTransfers,
        decimal TotalFloatReplenishment,
        decimal StaffPayrollPaid,
        decimal StaffPayrollPending,
        decimal PayrollRoundingSweep,
        decimal OwnerPoolAmount,
        decimal TotalOwnerDraws,
        decimal RoundingRemainderAmount,
        decimal CapitalReinvestmentAmount,
        decimal UnallocatedFinalBalance,
        IReadOnlyList<ExportDistributionLine> Lines);

    private static ExportDistributionData? ResolveExportDistribution(
        MonthlyFinancialReportDto report,
        MonthlyDistributionDto? distribution)
    {
        if (distribution is null) return null;

        var pocketNames = report.PocketRows.ToDictionary(p => p.PocketId, p => p.PocketName);
        var categoryNames = report.CostsByCategory
            .Where(c => c.CategoryId.HasValue)
            .ToDictionary(c => c.CategoryId!.Value, c => c.CategoryName);

        if (distribution.CurrentRun is not null)
        {
            var run = distribution.CurrentRun;
            return new ExportDistributionData(
                distribution.MonthLabel,
                run.Status,
                run.BaseMode,
                true,
                run.DistributableBaseAmount,
                run.AccrualProfitReference,
                run.TotalAllocations,
                run.TotalSavingsTransfers,
                run.TotalFloatReplenishment,
                run.StaffPayrollPaid,
                run.StaffPayrollPending,
                run.PayrollRoundingSweep,
                run.OwnerPoolAmount,
                run.TotalOwnerDraws,
                run.RoundingRemainderAmount,
                run.CapitalReinvestmentAmount,
                run.UnallocatedFinalBalance,
                run.Lines.Select(l => new ExportDistributionLine(
                    l.Label,
                    l.LineKind,
                    l.ComputedAmount,
                    l.RoundingAdjustment,
                    l.FinalAmount,
                    l.SourcePocketName ?? "—",
                    l.TargetPocketName ?? l.CostCategoryName ?? "—",
                    l.IsSkipped)).ToList());
        }

        var prev = distribution.Preview;
        return new ExportDistributionData(
            distribution.MonthLabel,
            "Preview",
            distribution.BaseMode,
            false,
            prev.DistributableBaseAmount,
            distribution.AccrualOperatingProfitReference,
            prev.TotalAllocations,
            prev.TotalSavingsTransfers,
            prev.TotalFloatReplenishment,
            prev.StaffPayrollPaid,
            prev.StaffPayrollPending,
            prev.PayrollRoundingSweep,
            prev.OwnerPoolAmount,
            prev.TotalOwnerDraws,
            prev.RoundingRemainderAmount,
            prev.CapitalReinvestmentAmount,
            prev.UnallocatedFinalBalance,
            prev.Lines.Select(l => new ExportDistributionLine(
                l.Label,
                l.LineKind.ToString(),
                l.ComputedAmount,
                l.RoundingAdjustment,
                l.FinalAmount,
                l.SourcePocketId.HasValue ? pocketNames.GetValueOrDefault(l.SourcePocketId.Value, "—") : "—",
                l.TargetPocketId.HasValue
                    ? pocketNames.GetValueOrDefault(l.TargetPocketId.Value, "—")
                    : (l.CostCategoryId.HasValue ? categoryNames.GetValueOrDefault(l.CostCategoryId.Value, "—") : "—"),
                l.IsSkipped)).ToList());
    }

    // ─── Style Constants ───────────────────────────────────────────────────────
    private const int StyleBannerTitle = 1;
    private const int StyleBannerSub = 2;
    private const int StyleDocTitle = 3;
    private const int StyleSectionHeader = 4;
    private const int StyleMetaLabel = 5;
    private const int StyleMetaValue = 6;
    private const int StyleTableHeaderLeft = 7;
    private const int StyleTableHeaderRight = 8;
    private const int StyleText = 9;
    private const int StyleTextZebra = 10;
    private const int StyleCurrency = 11;
    private const int StyleCurrencyZebra = 12;
    private const int StyleInt = 13;
    private const int StyleIntZebra = 14;
    private const int StyleTotalLabel = 15;
    private const int StyleTotalCurrency = 16;
    private const int StylePositiveCurrency = 17;
    private const int StyleNegativeCurrency = 18;
    private const int StyleWarningText = 19;
    private const int StyleMuted = 20;

    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace CtNs = "http://schemas.openxmlformats.org/package/2006/content-types";

    private sealed record XlsxCell(int ColIndex, int StyleIndex, string? TextValue = null, decimal? NumericValue = null, bool IsInteger = false);

    private sealed class SheetBuilder
    {
        private readonly List<(int RowIndex, double? Height, List<XlsxCell> Cells)> _rows = [];
        private readonly List<string> _merges = [];
        private readonly double[] _colWidths;

        public SheetBuilder(double[] colWidths)
        {
            _colWidths = colWidths;
        }

        public int CurrentRow { get; private set; } = 1;

        public void AddBlankRow(double height = 10)
        {
            _rows.Add((CurrentRow, height, []));
            CurrentRow++;
        }

        public void AddMergedBanner(int startCol, int endCol, string text, int styleIndex, double height = 24)
        {
            var cells = new List<XlsxCell>();
            for (var c = startCol; c <= endCol; c++)
            {
                cells.Add(new XlsxCell(c, styleIndex, c == startCol ? text : string.Empty));
            }
            _rows.Add((CurrentRow, height, cells));
            if (endCol > startCol)
            {
                _merges.Add($"{ColLetter(startCol)}{CurrentRow}:{ColLetter(endCol)}{CurrentRow}");
            }
            CurrentRow++;
        }

        public void AddRow(IEnumerable<XlsxCell> cells, double? height = 19)
        {
            _rows.Add((CurrentRow, height, cells.OrderBy(c => c.ColIndex).ToList()));
            CurrentRow++;
        }

        public void AddMerge(int startCol, int startRow, int endCol, int endRow)
        {
            _merges.Add($"{ColLetter(startCol)}{startRow}:{ColLetter(endCol)}{endRow}");
        }

        public XDocument Build(bool landscape = true)
        {
            var colsEl = new XElement(MainNs + "cols",
                _colWidths.Select((w, idx) => new XElement(MainNs + "col",
                    new XAttribute("min", idx + 1),
                    new XAttribute("max", idx + 1),
                    new XAttribute("width", w.ToString("0.0", CultureInfo.InvariantCulture)),
                    new XAttribute("customWidth", "1"))));

            var sheetDataEl = new XElement(MainNs + "sheetData",
                _rows.Select(r =>
                {
                    var rowEl = new XElement(MainNs + "row", new XAttribute("r", r.RowIndex));
                    if (r.Height.HasValue)
                    {
                        rowEl.Add(
                            new XAttribute("ht", r.Height.Value.ToString("0.##", CultureInfo.InvariantCulture)),
                            new XAttribute("customHeight", "1"));
                    }
                    foreach (var c in r.Cells)
                    {
                        var cellRef = $"{ColLetter(c.ColIndex)}{r.RowIndex}";
                        var cellEl = new XElement(MainNs + "c",
                            new XAttribute("r", cellRef),
                            new XAttribute("s", c.StyleIndex));

                        if (c.NumericValue.HasValue)
                        {
                            cellEl.Add(new XElement(MainNs + "v",
                                c.IsInteger
                                    ? ((long)Math.Round(c.NumericValue.Value)).ToString(CultureInfo.InvariantCulture)
                                    : c.NumericValue.Value.ToString("0.####", CultureInfo.InvariantCulture)));
                        }
                        else
                        {
                            cellEl.Add(new XAttribute("t", "inlineStr"));
                            cellEl.Add(new XElement(MainNs + "is",
                                new XElement(MainNs + "t",
                                    new XAttribute(XNamespace.Xml + "space", "preserve"),
                                    SanitizeXmlText(c.TextValue ?? string.Empty))));
                        }

                        rowEl.Add(cellEl);
                    }
                    return rowEl;
                }));

            var root = new XElement(MainNs + "worksheet",
                new XElement(MainNs + "sheetPr",
                    new XElement(MainNs + "pageSetUpPr", new XAttribute("fitToPage", "1"))),
                new XElement(MainNs + "sheetViews",
                    new XElement(MainNs + "sheetView", new XAttribute("workbookViewId", "0"))),
                new XElement(MainNs + "sheetFormatPr", new XAttribute("defaultRowHeight", "18")),
                colsEl,
                sheetDataEl);

            if (_merges.Count > 0)
            {
                root.Add(new XElement(MainNs + "mergeCells",
                    new XAttribute("count", _merges.Count),
                    _merges.Select(m => new XElement(MainNs + "mergeCell", new XAttribute("ref", m)))));
            }

            root.Add(new XElement(MainNs + "pageMargins",
                new XAttribute("left", "0.4"),
                new XAttribute("right", "0.4"),
                new XAttribute("top", "0.5"),
                new XAttribute("bottom", "0.5"),
                new XAttribute("header", "0.25"),
                new XAttribute("footer", "0.25")));

            root.Add(new XElement(MainNs + "pageSetup",
                new XAttribute("paperSize", "9"),
                new XAttribute("orientation", landscape ? "landscape" : "portrait"),
                new XAttribute("fitToWidth", "1"),
                new XAttribute("fitToHeight", "0")));

            return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), root);
        }
    }

    private static XDocument BuildSummarySheet(
        MonthlyFinancialReportDto report,
        ShopProfileSettings shopProfile,
        string preparedByName,
        DateTimeOffset generatedAtLocal,
        bool isId)
    {
        var sheet = new SheetBuilder([38, 22, 22, 24]);
        AddCompanyBanner(sheet, shopProfile, 4,
            isId ? $"LAPORAN KEUANGAN BULANAN — {report.MonthLabel}" : $"MONTHLY FINANCIAL REPORT — {report.MonthLabel}",
            generatedAtLocal, isId);

        sheet.AddRow([
            new XlsxCell(1, StyleMetaLabel, isId ? "Status Periode" : "Period Status"),
            new XlsxCell(2, StyleMetaValue, report.IsClosed ? (isId ? "Ditutup & Dikunci" : "Closed & Locked") : (isId ? "Terbuka" : "Open")),
            new XlsxCell(3, StyleMetaLabel, isId ? "Disiapkan Oleh" : "Prepared By"),
            new XlsxCell(4, StyleMetaValue, preparedByName)
        ]);
        sheet.AddRow([
            new XlsxCell(1, StyleMetaLabel, isId ? "Integritas Buku Kas" : "Ledger Integrity"),
            new XlsxCell(2, StyleMetaValue, report.LedgerBalanced ? (isId ? "Seimbang" : "Balanced") : (isId ? "Tidak Seimbang" : "Out of Balance")),
            new XlsxCell(3, StyleMetaLabel, isId ? "Transfer Antar Akun" : "Inter-Account Transfers"),
            new XlsxCell(4, StyleMetaValue, report.TransfersBalanced ? (isId ? "Seimbang (Net Nol)" : "Balanced (Net Zero)") : (isId ? "Selisih" : "Unbalanced"))
        ]);

        // 1. Executive Summary
        sheet.AddBlankRow();
        sheet.AddMergedBanner(1, 4, isId ? "1. RINGKASAN EKSEKUTIF" : "1. EXECUTIVE SUMMARY", StyleSectionHeader, 22);
        sheet.AddRow([
            new XlsxCell(1, StyleTableHeaderLeft, isId ? "Indikator Utama" : "Key Financial Metric"),
            new XlsxCell(2, StyleTableHeaderRight, isId ? "Nominal" : "Amount"),
            new XlsxCell(3, StyleTableHeaderLeft, isId ? "Posisi Saldo" : "Balance Snapshot"),
            new XlsxCell(4, StyleTableHeaderRight, isId ? "Nominal" : "Amount")
        ], 21);
        sheet.AddRow([
            new XlsxCell(1, StyleText, isId ? "Pendapatan Bersih (Setelah Refund)" : "Net Revenue (After Refunds)"),
            new XlsxCell(2, StylePositiveCurrency, NumericValue: report.Pnl.NetRevenue),
            new XlsxCell(3, StyleText, isId ? "Total Saldo Awal" : "Opening Total Balance"),
            new XlsxCell(4, StyleCurrency, NumericValue: report.OpeningTotalBalance)
        ]);
        sheet.AddRow([
            new XlsxCell(1, StyleTextZebra, isId ? "Total Pengeluaran Operasional" : "Total Operating Outflows"),
            new XlsxCell(2, StyleNegativeCurrency, NumericValue: report.Pnl.TotalOperatingOutflows),
            new XlsxCell(3, StyleTextZebra, isId ? "Total Kas Masuk" : "Total Cash Inflows"),
            new XlsxCell(4, StyleCurrencyZebra, NumericValue: report.TotalInflows)
        ]);
        sheet.AddRow([
            new XlsxCell(1, StyleTotalLabel, isId ? "Arus Kas Bersih Bulanan" : "Net Monthly Cashflow"),
            new XlsxCell(2, report.Pnl.NetCashflow < 0m ? StyleNegativeCurrency : StylePositiveCurrency, NumericValue: report.Pnl.NetCashflow),
            new XlsxCell(3, StyleTotalLabel, isId ? "Total Saldo Akhir" : "Closing Total Balance"),
            new XlsxCell(4, StyleTotalCurrency, NumericValue: report.ClosingTotalBalance)
        ], 21);

        // 2. Profit & Loss
        sheet.AddBlankRow();
        sheet.AddMergedBanner(1, 4, isId ? "2. LABA RUGI & PENGAMAN AKRUAL (COGS)" : "2. PROFIT & LOSS & ACCRUAL COGS GUARDRAIL", StyleSectionHeader, 22);
        sheet.AddRow([
            new XlsxCell(1, StyleTableHeaderLeft, isId ? "Pos Keuangan" : "Line Item"),
            new XlsxCell(2, StyleTableHeaderRight, isId ? "Nominal" : "Amount"),
            new XlsxCell(3, StyleTableHeaderLeft, isId ? "Keterangan" : "Notes"),
            new XlsxCell(4, StyleTableHeaderLeft, "")
        ], 21);
        sheet.AddMerge(3, sheet.CurrentRow - 1, 4, sheet.CurrentRow - 1);

        var pnlRows = GetPnlRowsWithDescriptions(report, isId);
        for (var i = 0; i < pnlRows.Count; i++)
        {
            var (label, val, note, isHighlight) = pnlRows[i];
            var isZebra = i % 2 == 1;
            var labelStyle = isHighlight ? StyleTotalLabel : (isZebra ? StyleTextZebra : StyleText);
            var numStyle = isHighlight
                ? (val < 0m ? StyleNegativeCurrency : StylePositiveCurrency)
                : (isZebra ? StyleCurrencyZebra : StyleCurrency);
            var noteStyle = isZebra ? StyleTextZebra : StyleText;

            var rowIdx = sheet.CurrentRow;
            sheet.AddRow([
                new XlsxCell(1, labelStyle, label),
                new XlsxCell(2, numStyle, NumericValue: val),
                new XlsxCell(3, noteStyle, note),
                new XlsxCell(4, noteStyle, "")
            ]);
            sheet.AddMerge(3, rowIdx, 4, rowIdx);
        }

        if (report.Pnl.IsCashProfitAboveAccrual)
        {
            sheet.AddMergedBanner(1, 4,
                isId
                    ? "PERINGATAN: Surplus kas melebihi laba operasional akrual. Sebagian pendapatan berasal dari pemakaian stok lama."
                    : "WARNING: Cash-basis surplus exceeds accrual operating profit. Inventory from prior stock was consumed without matching purchases.",
                StyleWarningText, 24);
        }

        // 3. Costs by Category
        sheet.AddBlankRow();
        sheet.AddMergedBanner(1, 4, isId ? "3. RINCIAN BIAYA PER KATEGORI" : "3. COSTS BY CATEGORY", StyleSectionHeader, 22);
        sheet.AddRow([
            new XlsxCell(1, StyleTableHeaderLeft, isId ? "Kategori Biaya" : "Cost Category"),
            new XlsxCell(2, StyleTableHeaderLeft, isId ? "Klasifikasi" : "Classification"),
            new XlsxCell(3, StyleTableHeaderRight, isId ? "Jumlah Transaksi" : "Transactions"),
            new XlsxCell(4, StyleTableHeaderRight, isId ? "Total Biaya" : "Total Amount")
        ], 21);

        if (report.CostsByCategory.Count == 0)
        {
            sheet.AddMergedBanner(1, 4, isId ? "Belum ada biaya operasional tercatat pada bulan ini." : "No operating costs recorded in this month.", StyleMuted, 20);
        }
        else
        {
            for (var i = 0; i < report.CostsByCategory.Count; i++)
            {
                var cat = report.CostsByCategory[i];
                var isZebra = i % 2 == 1;
                var kindLabel = cat.IsPostProfitAllocation
                    ? (isId ? "Alokasi Pasca-Laba" : "Post-Profit Allocation")
                    : (isId ? "Biaya Operasional" : "Operating Cost");
                sheet.AddRow([
                    new XlsxCell(1, isZebra ? StyleTextZebra : StyleText, cat.CategoryName),
                    new XlsxCell(2, isZebra ? StyleTextZebra : StyleText, kindLabel),
                    new XlsxCell(3, isZebra ? StyleIntZebra : StyleInt, NumericValue: cat.TransactionCount, IsInteger: true),
                    new XlsxCell(4, isZebra ? StyleCurrencyZebra : StyleCurrency, NumericValue: cat.TotalAmount)
                ]);
            }

            sheet.AddRow([
                new XlsxCell(1, StyleTotalLabel, isId ? "TOTAL BIAYA TERKATEGORI" : "TOTAL CATEGORIZED COSTS"),
                new XlsxCell(2, StyleTotalLabel, ""),
                new XlsxCell(3, StyleTotalLabel, NumericValue: report.CostsByCategory.Sum(c => c.TransactionCount), IsInteger: true),
                new XlsxCell(4, StyleTotalCurrency, NumericValue: report.CostsByCategory.Sum(c => c.TotalAmount))
            ], 21);
        }

        // 4. Tax Summary
        if (report.TaxSummary is not null)
        {
            sheet.AddBlankRow();
            sheet.AddMergedBanner(1, 4, isId ? "4. RINGKASAN PAJAK BULANAN" : "4. MONTHLY TAX SUMMARY", StyleSectionHeader, 22);
            sheet.AddRow([
                new XlsxCell(1, StyleTableHeaderLeft, isId ? "Ringkasan Pajak" : "Tax Summary"),
                new XlsxCell(2, StyleTableHeaderRight, isId ? "Nominal" : "Amount"),
                new XlsxCell(3, StyleTableHeaderLeft, isId ? "Keterangan" : "Notes"),
                new XlsxCell(4, StyleTableHeaderLeft, "")
            ], 21);
            sheet.AddMerge(3, sheet.CurrentRow - 1, 4, sheet.CurrentRow - 1);

            var taxRows = new (string Label, decimal Value, string Note, bool Highlight)[]
            {
                (isId ? "Pajak Keluaran Dipungut" : "Output Tax Collected", report.TaxSummary.OutputTaxCollected, isId ? "Dari tiket servis & penjualan" : "Collected on sales & tickets", false),
                (isId ? "Pajak Keluaran Direfund" : "Output Tax Refunded", -report.TaxSummary.OutputTaxRefunded, isId ? "Pengembalian pajak ke pelanggan" : "Refunded to customers", false),
                (isId ? "Pajak Keluaran Bersih" : "Net Output Tax", report.TaxSummary.NetOutputTax, isId ? "Pajak keluaran neto" : "Net sales tax liability", false),
                (isId ? "Pajak Masukan Dibayar" : "Input Tax Paid", report.TaxSummary.InputTaxPaid, isId ? "Pajak pembelian & biaya" : "Tax paid on purchases & expenses", false),
                (isId ? "Pajak Terutang Bersih" : "Net Tax Payable", report.TaxSummary.NetTaxPayable, isId ? "Keluaran bersih dikurangi masukan" : "Net output tax minus input tax", true)
            };

            for (var i = 0; i < taxRows.Length; i++)
            {
                var (label, val, note, isHighlight) = taxRows[i];
                var isZebra = i % 2 == 1;
                var rowIdx = sheet.CurrentRow;
                sheet.AddRow([
                    new XlsxCell(1, isHighlight ? StyleTotalLabel : (isZebra ? StyleTextZebra : StyleText), label),
                    new XlsxCell(2, isHighlight ? StyleTotalCurrency : (isZebra ? StyleCurrencyZebra : StyleCurrency), NumericValue: val),
                    new XlsxCell(3, isZebra ? StyleTextZebra : StyleText, note),
                    new XlsxCell(4, isZebra ? StyleTextZebra : StyleText, "")
                ]);
                sheet.AddMerge(3, rowIdx, 4, rowIdx);
            }

            if (report.TaxSummary.RatesBreakdown.Count > 0)
            {
                sheet.AddBlankRow(6);
                sheet.AddRow([
                    new XlsxCell(1, StyleTableHeaderLeft, isId ? "Tarif Pajak (Cakupan)" : "Tax Rate (Scope)"),
                    new XlsxCell(2, StyleTableHeaderRight, isId ? "Tarif %" : "Rate %"),
                    new XlsxCell(3, StyleTableHeaderRight, isId ? "Dasar Pengenaan" : "Taxable Base"),
                    new XlsxCell(4, StyleTableHeaderRight, isId ? "Nominal Pajak" : "Tax Amount")
                ], 21);

                for (var i = 0; i < report.TaxSummary.RatesBreakdown.Count; i++)
                {
                    var r = report.TaxSummary.RatesBreakdown[i];
                    var isZebra = i % 2 == 1;
                    sheet.AddRow([
                        new XlsxCell(1, isZebra ? StyleTextZebra : StyleText, $"{r.TaxRateName} ({r.Scope}) · {r.TransactionCount} tx"),
                        new XlsxCell(2, isZebra ? StyleCurrencyZebra : StyleCurrency, $"{r.TaxRatePercent:0.##}%"),
                        new XlsxCell(3, isZebra ? StyleCurrencyZebra : StyleCurrency, NumericValue: r.NetTaxableAmount),
                        new XlsxCell(4, isZebra ? StyleCurrencyZebra : StyleCurrency, NumericValue: r.TaxAmount)
                    ]);
                }
            }
        }

        // Sign-off footer
        sheet.AddBlankRow();
        if (report.Closure is not null)
        {
            sheet.AddRow([
                new XlsxCell(1, StyleMetaLabel, isId ? "Ditutup Oleh" : "Closed By"),
                new XlsxCell(2, StyleMetaValue, $"{report.Closure.ClosedByName} ({report.Closure.ClosedAt:yyyy-MM-dd})"),
                new XlsxCell(3, StyleMetaLabel, isId ? "Catatan Penutupan" : "Closure Notes"),
                new XlsxCell(4, StyleMetaValue, report.Closure.Notes ?? "—")
            ]);
        }
        sheet.AddRow([
            new XlsxCell(1, StyleMetaLabel, isId ? "Disiapkan Oleh" : "Prepared By"),
            new XlsxCell(2, StyleMetaValue, preparedByName),
            new XlsxCell(3, StyleMetaLabel, isId ? "Disetujui Oleh" : "Approved By"),
            new XlsxCell(4, StyleMetaValue, "")
        ]);

        return sheet.Build(landscape: false);
    }

    private static XDocument BuildPocketSheet(
        MonthlyFinancialReportDto report,
        ShopProfileSettings shopProfile,
        DateTimeOffset generatedAtLocal,
        bool isId)
    {
        var sheet = new SheetBuilder([
            24, 14, 17, 17, 17, 17, 16, 17, 17, 16, 16, 15, 18, 17, 16, 17, 17, 18
        ]);
        AddCompanyBanner(sheet, shopProfile, 18,
            isId ? $"REKONSILIASI SALDO AKUN — {report.MonthLabel}" : $"ACCOUNT BALANCE RECONCILIATION — {report.MonthLabel}",
            generatedAtLocal, isId);

        var headers = GetPocketHeaders(isId);
        sheet.AddRow(headers.Select((h, idx) =>
            new XlsxCell(idx + 1, idx < 2 ? StyleTableHeaderLeft : StyleTableHeaderRight, h)), 24);

        for (var i = 0; i < report.PocketRows.Count; i++)
        {
            var row = report.PocketRows[i];
            var textStyle = i % 2 == 1 ? StyleTextZebra : StyleText;
            var curStyle = i % 2 == 1 ? StyleCurrencyZebra : StyleCurrency;
            sheet.AddRow([
                new XlsxCell(1, textStyle, row.PocketName),
                new XlsxCell(2, textStyle, row.PocketType),
                new XlsxCell(3, curStyle, NumericValue: row.OpeningBalance),
                new XlsxCell(4, curStyle, NumericValue: row.TicketSalesIn),
                new XlsxCell(5, curStyle, NumericValue: row.StandaloneSalesIn),
                new XlsxCell(6, curStyle, NumericValue: row.CapitalInjectionsIn),
                new XlsxCell(7, curStyle, NumericValue: row.TransfersIn),
                new XlsxCell(8, curStyle, NumericValue: row.TotalInflows),
                new XlsxCell(9, curStyle, NumericValue: row.PurchasesOut),
                new XlsxCell(10, curStyle, NumericValue: row.CostsOut),
                new XlsxCell(11, curStyle, NumericValue: row.PayrollOut),
                new XlsxCell(12, curStyle, NumericValue: row.RefundsOut),
                new XlsxCell(13, curStyle, NumericValue: row.DistributionAllocationsOut),
                new XlsxCell(14, curStyle, NumericValue: row.OwnerDrawsOut),
                new XlsxCell(15, curStyle, NumericValue: row.TransfersOut),
                new XlsxCell(16, curStyle, NumericValue: row.TotalOutflows),
                new XlsxCell(17, curStyle, NumericValue: row.NetChange),
                new XlsxCell(18, curStyle, NumericValue: row.ClosingBalance)
            ]);
        }

        sheet.AddRow([
            new XlsxCell(1, StyleTotalLabel, isId ? "TOTAL KESELURUHAN" : "GRAND TOTAL"),
            new XlsxCell(2, StyleTotalLabel, ""),
            new XlsxCell(3, StyleTotalCurrency, NumericValue: report.OpeningTotalBalance),
            new XlsxCell(4, StyleTotalCurrency, NumericValue: report.Pnl.TicketSalesRevenue),
            new XlsxCell(5, StyleTotalCurrency, NumericValue: report.Pnl.StandaloneSalesRevenue),
            new XlsxCell(6, StyleTotalCurrency, NumericValue: report.Pnl.CapitalInjectionsTotal),
            new XlsxCell(7, StyleTotalCurrency, NumericValue: report.TotalTransfersIn),
            new XlsxCell(8, StyleTotalCurrency, NumericValue: report.TotalInflows),
            new XlsxCell(9, StyleTotalCurrency, NumericValue: report.Pnl.PurchasesTotal),
            new XlsxCell(10, StyleTotalCurrency, NumericValue: report.Pnl.CostsTotal),
            new XlsxCell(11, StyleTotalCurrency, NumericValue: report.Pnl.PayrollPaidTotal),
            new XlsxCell(12, StyleTotalCurrency, NumericValue: report.Pnl.RefundsTotal),
            new XlsxCell(13, StyleTotalCurrency, NumericValue: report.Pnl.DistributionAllocationsTotal),
            new XlsxCell(14, StyleTotalCurrency, NumericValue: report.Pnl.OwnerDrawsTotal),
            new XlsxCell(15, StyleTotalCurrency, NumericValue: report.TotalTransfersOut),
            new XlsxCell(16, StyleTotalCurrency, NumericValue: report.TotalOutflows),
            new XlsxCell(17, StyleTotalCurrency, NumericValue: report.TotalInflows - report.TotalOutflows),
            new XlsxCell(18, StyleTotalCurrency, NumericValue: report.ClosingTotalBalance)
        ], 22);

        return sheet.Build(landscape: true);
    }

    private static XDocument BuildDistributionSheet(
        ExportDistributionData dist,
        ShopProfileSettings shopProfile,
        DateTimeOffset generatedAtLocal,
        bool isId)
    {
        var sheet = new SheetBuilder([30, 22, 18, 16, 18, 22, 24, 14]);
        AddCompanyBanner(sheet, shopProfile, 8,
            isId ? $"DISTRIBUSI LABA BULANAN — {dist.MonthLabel}" : $"MONTHLY PROFIT DISTRIBUTION — {dist.MonthLabel}",
            generatedAtLocal, isId);

        sheet.AddRow([
            new XlsxCell(1, StyleMetaLabel, "Status / Base"),
            new XlsxCell(2, StyleMetaValue, $"{dist.Status} ({dist.BaseMode})"),
            new XlsxCell(3, StyleMetaLabel, isId ? "Basis Siap Bagi" : "Distributable Base"),
            new XlsxCell(4, StylePositiveCurrency, NumericValue: dist.DistributableBaseAmount),
            new XlsxCell(5, StyleMetaLabel, isId ? "Pool Bersih Pemilik" : "Owner Pool"),
            new XlsxCell(6, StyleTotalCurrency, NumericValue: dist.OwnerPoolAmount),
            new XlsxCell(7, StyleMetaLabel, isId ? "Sisa Belum Dialokasikan" : "Unallocated Remainder"),
            new XlsxCell(8, StyleCurrency, NumericValue: dist.UnallocatedFinalBalance)
        ]);

        sheet.AddBlankRow();
        sheet.AddMergedBanner(1, 8, isId ? "RINGKASAN KALKULASI DISTRIBUSI" : "DISTRIBUTION SUMMARY", StyleSectionHeader, 22);
        foreach (var (label, amt) in GetDistributionSummaryRows(dist, isId))
        {
            sheet.AddRow([
                new XlsxCell(1, StyleText, label),
                new XlsxCell(2, StyleCurrency, NumericValue: amt)
            ]);
        }

        sheet.AddBlankRow();
        sheet.AddMergedBanner(1, 8, isId ? "RINCIAN BARIS WATERFALL" : "WATERFALL LINE ITEMS", StyleSectionHeader, 22);
        var lineHeaders = GetDistributionLineHeaders(isId);
        sheet.AddRow(lineHeaders.Select((h, idx) =>
            new XlsxCell(idx + 1, idx is >= 2 and <= 4 ? StyleTableHeaderRight : StyleTableHeaderLeft, h)), 22);

        for (var i = 0; i < dist.Lines.Count; i++)
        {
            var line = dist.Lines[i];
            var textStyle = i % 2 == 1 ? StyleTextZebra : StyleText;
            var curStyle = i % 2 == 1 ? StyleCurrencyZebra : StyleCurrency;
            sheet.AddRow([
                new XlsxCell(1, textStyle, line.Label),
                new XlsxCell(2, textStyle, line.LineKind),
                new XlsxCell(3, curStyle, NumericValue: line.ComputedAmount),
                new XlsxCell(4, curStyle, NumericValue: line.RoundingAdjustment),
                new XlsxCell(5, curStyle, NumericValue: line.FinalAmount),
                new XlsxCell(6, textStyle, line.SourceName),
                new XlsxCell(7, textStyle, line.TargetOrCategoryName),
                new XlsxCell(8, textStyle, line.IsSkipped ? (isId ? "Dilewati" : "Skipped") : (isId ? "Aktif" : "Active"))
            ]);
        }

        return sheet.Build(landscape: true);
    }

    private static void AddCompanyBanner(
        SheetBuilder sheet,
        ShopProfileSettings shopProfile,
        int spanCols,
        string docTitle,
        DateTimeOffset generatedAtLocal,
        bool isId)
    {
        var shopTitle = string.IsNullOrWhiteSpace(shopProfile.ShopName) ? "SERVORA" : shopProfile.ShopName.Trim().ToUpperInvariant();
        sheet.AddMergedBanner(1, spanCols, shopTitle, StyleBannerTitle, 28);

        var contactParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(shopProfile.Address)) contactParts.Add(shopProfile.Address.Replace("\r\n", ", ").Replace('\n', ' ').Trim());
        if (!string.IsNullOrWhiteSpace(shopProfile.PhoneNumber)) contactParts.Add($"Tel: {shopProfile.PhoneNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(shopProfile.WhatsAppNumber)) contactParts.Add($"WA: {shopProfile.WhatsAppNumber.Trim()}");
        if (!string.IsNullOrWhiteSpace(shopProfile.Email)) contactParts.Add(shopProfile.Email.Trim());
        if (shopProfile.TaxEnabled && !string.IsNullOrWhiteSpace(shopProfile.TaxRegistrationNumber))
            contactParts.Add($"{(string.IsNullOrWhiteSpace(shopProfile.TaxLabel) ? "Tax" : shopProfile.TaxLabel.Trim())} ID: {shopProfile.TaxRegistrationNumber.Trim()}");

        if (contactParts.Count > 0)
        {
            sheet.AddMergedBanner(1, spanCols, string.Join("  ·  ", contactParts), StyleBannerSub, 19);
        }

        var exportedText = isId ? $"Diekspor: {generatedAtLocal:dd MMM yyyy HH:mm}" : $"Exported: {generatedAtLocal:dd MMM yyyy HH:mm}";
        var currencyText = CurrencyCountryCatalog.GetCurrency(shopProfile.CurrencyCode).Code;
        sheet.AddMergedBanner(1, spanCols, $"{docTitle}   |   {currencyText}   |   {exportedText}", StyleDocTitle, 24);
        sheet.AddBlankRow(8);
    }

    private static List<(string Label, decimal Amount)> GetPnlRows(MonthlyFinancialReportDto report, bool isId)
        => GetPnlRowsWithDescriptions(report, isId).Select(r => (r.Label, r.Amount)).ToList();

    private static List<(string Label, decimal Amount, string Note, bool IsHighlight)> GetPnlRowsWithDescriptions(
        MonthlyFinancialReportDto report,
        bool isId) =>
    [
        (isId ? "Pendapatan Penjualan Tiket Servis (Net Pajak)" : "Ticket Sales Revenue (Excl. Tax)", report.Pnl.TicketSalesRevenue, isId ? "Pendapatan bersih pembayaran tiket" : "Net revenue from ticket payments", false),
        (isId ? "Pendapatan Penjualan Langsung (Net Pajak)" : "Standalone Sales Revenue (Excl. Tax)", report.Pnl.StandaloneSalesRevenue, isId ? "Penjualan barang & jasa langsung" : "Direct counter sales", false),
        (isId ? "Refund / Pengembalian Dana" : "Refunds Total", -report.Pnl.RefundsTotal, isId ? "Pengurangan pendapatan" : "Customer refunds issued", false),
        (isId ? "Pendapatan Bersih (Setelah Refund)" : "Net Revenue (After Refunds)", report.Pnl.NetRevenue, isId ? "Total pendapatan operasional bersih" : "Net operating sales revenue", true),
        (isId ? "Pembelian Inventori & Supplier (Net Pajak)" : "Inventory & Supplier Purchases (Excl. Tax)", -report.Pnl.PurchasesTotal, isId ? "Pembelian stok/perlengkapan bersih" : "Net stock/supplies purchases", false),
        (isId ? "Biaya Operasional (Net Pajak)" : "Operating Costs (Excl. Tax)", -report.Pnl.CostsTotal, isId ? "Biaya operasional pra-distribusi" : "Pre-distribution operating expenses", false),
        (isId ? "Payroll Dibayarkan" : "Payroll Disbursed", -report.Pnl.PayrollPaidTotal, isId ? "Gaji & bonus yang telah dibayar" : "Staff wages & bonuses paid", false),
        (isId ? "Estimasi Payroll Belum Dibayar" : "Pending Unpaid Payroll (Estimate)", -report.Pnl.PendingPayrollEstimate, isId ? "Kewajiban gaji tertunda" : "Estimated unpaid staff payroll", false),
        (isId ? "Arus Kas Bersih Bulanan" : "Net Monthly Cashflow", report.Pnl.NetCashflow, isId ? "Pendapatan bersih minus pengeluaran" : "Net revenue minus outflows", true),
        (isId ? "Basis Kas Siap Bagi (Pra-Payroll)" : "Distributable Cash Base (Pre-Payroll)", report.Pnl.DistributableBase, isId ? "Dasar perhitungan distribusi laba" : "Waterfall distributable profit base", true),
        (isId ? "HPP Penjualan Langsung" : "Standalone Sales COGS", -report.Pnl.StandaloneSalesCogs, isId ? "Harga pokok barang terjual langsung" : "Cost of goods for standalone sales", false),
        (isId ? "HPP Sparepart Tiket Servis" : "Service Ticket Parts COGS", -report.Pnl.TicketPartsCogs, isId ? "Harga pokok pemakaian sparepart" : "Cost of consumed ticket parts", false),
        (isId ? "Total HPP Akrual" : "Total Accrual COGS", -report.Pnl.TotalCogs, isId ? "Gabungan HPP akrual" : "Combined accrual COGS", false),
        (isId ? "Laba Kotor Akrual" : "Accrual Gross Profit", report.Pnl.AccrualGrossProfit, isId ? "Pendapatan bersih minus total HPP" : "Net revenue minus accrual COGS", false),
        (isId ? "Laba Operasional Akrual" : "Accrual Operating Profit", report.Pnl.AccrualOperatingProfit, isId ? "Setelah biaya operasional & payroll" : "After operating costs & payroll", true),
        (isId ? "Selisih Surplus Kas vs Akrual" : "Cash vs Accrual Difference", report.Pnl.CashVsAccrualDelta, isId ? "Positif jika menjual stok lama" : "Positive when selling prior stock", false),
        (isId ? "Alokasi Pasca-Laba" : "Post-Profit Allocations", -report.Pnl.DistributionAllocationsTotal, isId ? "mis. Dana Cadangan / Alokasi" : "e.g. Reserve / Post-profit allocations", false),
        (isId ? "Prive / Penarikan Pemilik" : "Owner Draws", -report.Pnl.OwnerDrawsTotal, isId ? "Distribusi & prive pemilik" : "Owner profit draws", false),
        (isId ? "Setoran Modal" : "Capital Injections", report.Pnl.CapitalInjectionsTotal, isId ? "Tambahan modal (non-pendapatan)" : "Owner capital injections", false)
    ];

    private static string[] GetPocketHeaders(bool isId) => isId
        ? ["Akun", "Jenis", "Saldo Awal", "Penj. Tiket", "Penj. Langsung", "Setor Modal", "Transfer Masuk", "Total Masuk", "Pembelian", "Biaya", "Payroll", "Refund", "Alokasi Laba", "Prive Pemilik", "Transfer Keluar", "Total Keluar", "Perubahan Bersih", "Saldo Akhir"]
        : ["Account", "Type", "Opening Balance", "Ticket Sales", "Direct Sales", "Capital Injections", "Transfers In", "Total Inflows", "Purchases", "Costs", "Payroll", "Refunds", "Post-Profit Alloc.", "Owner Draws", "Transfers Out", "Total Outflows", "Net Change", "Closing Balance"];

    private static List<(string Label, decimal Amount)> GetDistributionSummaryRows(ExportDistributionData dist, bool isId) =>
    [
        (isId ? "Basis Siap Bagi" : "Distributable Base", dist.DistributableBaseAmount),
        (isId ? "Referensi Laba Akrual" : "Accrual Operating Profit Reference", dist.AccrualProfitReference),
        (isId ? "Total Alokasi Pasca-Laba" : "Total Allocations", dist.TotalAllocations),
        (isId ? "Total Transfer Tabungan" : "Total Savings Transfers", dist.TotalSavingsTransfers),
        (isId ? "Isi Ulang Float Operasional" : "Float Replenishment", dist.TotalFloatReplenishment),
        (isId ? "Payroll Staf Dibayar" : "Staff Payroll Paid", dist.StaffPayrollPaid),
        (isId ? "Payroll Staf Tertunda" : "Staff Payroll Pending", dist.StaffPayrollPending),
        (isId ? "Sapu Pembulatan Payroll" : "Payroll Rounding Sweep", dist.PayrollRoundingSweep),
        (isId ? "Pool Bersih Pemilik" : "Owner Pool", dist.OwnerPoolAmount),
        (isId ? "Total Prive / Bagian Pemilik" : "Total Owner Draws", dist.TotalOwnerDraws),
        (isId ? "Sisa Pembulatan" : "Rounding Remainder", dist.RoundingRemainderAmount),
        (isId ? "Reinvestasi Modal" : "Capital Reinvestment", dist.CapitalReinvestmentAmount),
        (isId ? "Sisa Belum Dialokasikan" : "Unallocated Final Balance", dist.UnallocatedFinalBalance)
    ];

    private static string[] GetDistributionLineHeaders(bool isId) => isId
        ? ["Baris Distribusi", "Jenis", "Rumus", "Pembulatan", "Nominal Final", "Akun Sumber", "Akun Tujuan / Kategori", "Status"]
        : ["Line Item", "Kind", "Computed", "Rounding", "Final Amount", "Source Account", "Target / Category", "Status"];

    private static XDocument BuildStylesXml(string currencyCode)
    {
        var numFmtCode = CurrencyCountryCatalog.GetExcelCurrencyFormat(currencyCode);

        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(MainNs + "styleSheet",
                new XElement(MainNs + "numFmts",
                    new XAttribute("count", "2"),
                    new XElement(MainNs + "numFmt", new XAttribute("numFmtId", "164"), new XAttribute("formatCode", numFmtCode)),
                    new XElement(MainNs + "numFmt", new XAttribute("numFmtId", "165"), new XAttribute("formatCode", "#,##0"))),
                new XElement(MainNs + "fonts",
                    new XAttribute("count", "11"),
                    Font(10, "FF1C1815", false),                  // 0 Default
                    Font(14, "FFFFFFFF", true),                   // 1 Banner white
                    Font(9.5, "FFE6DFD5", false),                 // 2 Banner contact stone
                    Font(11.5, "FF1C1815", true),                 // 3 Doc title
                    Font(10, "FF1C1815", true),                   // 4 Bold Ink
                    Font(9.5, "FF1C1815", true),                  // 5 Header Bold Ink
                    Font(9.5, "FF6D6255", false),                 // 6 Muted
                    Font(10, "FF047857", true),                   // 7 Emerald Bold
                    Font(10, "FFBE123C", true),                   // 8 Rose Bold
                    Font(10.5, "FFB45039", true),                 // 9 Claytile Bold Section
                    Font(9.5, "FF92400E", true)),                 // 10 Amber Warning
                new XElement(MainNs + "fills",
                    new XAttribute("count", "8"),
                    PatternFill("none", null),                    // 0 Reserved none
                    PatternFill("gray125", null),                 // 1 Reserved gray125
                    PatternFill("solid", "FF1C1815"),             // 2 Warm Ink
                    PatternFill("solid", "FFF4F0EA"),             // 3 Ash
                    PatternFill("solid", "FFFAF8F5"),             // 4 Canvas Zebra
                    PatternFill("solid", "FFECFDF5"),             // 5 Emerald Tint
                    PatternFill("solid", "FFFFF1F2"),             // 6 Rose Tint
                    PatternFill("solid", "FFFFFBEB")),            // 7 Amber Tint
                new XElement(MainNs + "borders",
                    new XAttribute("count", "5"),
                    Border(null, null, null, null),               // 0 None
                    Border("thin", "FFE6DFD5", "thin", "FFE6DFD5"), // 1 Thin Stone grid
                    Border("thin", "FFE6DFD5", "medium", "FF1C1815"), // 2 Table header
                    Border("thin", "FF1C1815", "double", "FF1C1815"), // 3 Accounting Total
                    Border(null, null, "medium", "FFB45039")),    // 4 Claytile Section Bottom
                new XElement(MainNs + "cellStyleXfs",
                    new XAttribute("count", "1"),
                    new XElement(MainNs + "xf", new XAttribute("numFmtId", "0"), new XAttribute("fontId", "0"), new XAttribute("fillId", "0"), new XAttribute("borderId", "0"))),
                new XElement(MainNs + "cellXfs",
                    new XAttribute("count", "21"),
                    Xf(0, 0, 0, 0, "left"),                       // 0 Default
                    Xf(0, 1, 2, 0, "left"),                       // 1 StyleBannerTitle
                    Xf(0, 2, 2, 0, "left"),                       // 2 StyleBannerSub
                    Xf(0, 3, 3, 4, "left"),                       // 3 StyleDocTitle
                    Xf(0, 9, 0, 4, "left"),                       // 4 StyleSectionHeader
                    Xf(0, 6, 3, 1, "left"),                       // 5 StyleMetaLabel
                    Xf(0, 4, 0, 1, "left"),                       // 6 StyleMetaValue
                    Xf(0, 5, 3, 2, "left", wrap: true),           // 7 StyleTableHeaderLeft
                    Xf(0, 5, 3, 2, "right", wrap: true),          // 8 StyleTableHeaderRight
                    Xf(0, 0, 0, 1, "left"),                       // 9 StyleText
                    Xf(0, 0, 4, 1, "left"),                       // 10 StyleTextZebra
                    Xf(164, 0, 0, 1, "right"),                    // 11 StyleCurrency
                    Xf(164, 0, 4, 1, "right"),                    // 12 StyleCurrencyZebra
                    Xf(165, 0, 0, 1, "right"),                    // 13 StyleInt
                    Xf(165, 0, 4, 1, "right"),                    // 14 StyleIntZebra
                    Xf(0, 4, 3, 3, "left"),                       // 15 StyleTotalLabel
                    Xf(164, 4, 3, 3, "right"),                    // 16 StyleTotalCurrency
                    Xf(164, 7, 5, 3, "right"),                    // 17 StylePositiveCurrency
                    Xf(164, 8, 6, 3, "right"),                    // 18 StyleNegativeCurrency
                    Xf(0, 10, 7, 1, "left", wrap: true),          // 19 StyleWarningText
                    Xf(0, 6, 0, 0, "left"))));                    // 20 StyleMuted
    }

    private static XElement Font(double size, string rgb, bool bold)
    {
        var el = new XElement(MainNs + "font");
        if (bold) el.Add(new XElement(MainNs + "b"));
        el.Add(
            new XElement(MainNs + "sz", new XAttribute("val", size.ToString("0.#", CultureInfo.InvariantCulture))),
            new XElement(MainNs + "color", new XAttribute("rgb", rgb)),
            new XElement(MainNs + "name", new XAttribute("val", "Calibri")));
        return el;
    }

    private static XElement PatternFill(string patternType, string? rgb)
    {
        var pf = new XElement(MainNs + "patternFill", new XAttribute("patternType", patternType));
        if (rgb is not null)
        {
            pf.Add(new XElement(MainNs + "fgColor", new XAttribute("rgb", rgb)));
            pf.Add(new XElement(MainNs + "bgColor", new XAttribute("indexed", "64")));
        }
        return new XElement(MainNs + "fill", pf);
    }

    private static XElement Border(string? topStyle, string? topColor, string? bottomStyle, string? bottomColor)
    {
        var el = new XElement(MainNs + "border");
        if (topStyle == "thin" && topColor == "FFE6DFD5")
        {
            el.Add(SideBorder("left", "thin", "FFE6DFD5"), SideBorder("right", "thin", "FFE6DFD5"));
        }
        else if (bottomStyle == "double")
        {
            el.Add(SideBorder("left", "thin", "FFE6DFD5"), SideBorder("right", "thin", "FFE6DFD5"));
        }
        else if (bottomStyle == "medium" && bottomColor == "FF1C1815")
        {
            el.Add(SideBorder("left", "thin", "FFE6DFD5"), SideBorder("right", "thin", "FFE6DFD5"));
        }
        else
        {
            el.Add(new XElement(MainNs + "left"), new XElement(MainNs + "right"));
        }

        el.Add(topStyle is not null ? SideBorder("top", topStyle, topColor!) : new XElement(MainNs + "top"));
        el.Add(bottomStyle is not null ? SideBorder("bottom", bottomStyle, bottomColor!) : new XElement(MainNs + "bottom"));
        el.Add(new XElement(MainNs + "diagonal"));
        return el;
    }

    private static XElement SideBorder(string side, string style, string rgb) =>
        new(MainNs + side,
            new XAttribute("style", style),
            new XElement(MainNs + "color", new XAttribute("rgb", rgb)));

    private static XElement Xf(int numFmtId, int fontId, int fillId, int borderId, string horizontal, bool wrap = false)
    {
        var align = new XElement(MainNs + "alignment",
            new XAttribute("horizontal", horizontal),
            new XAttribute("vertical", "center"));
        if (wrap) align.Add(new XAttribute("wrapText", "1"));

        return new XElement(MainNs + "xf",
            new XAttribute("numFmtId", numFmtId),
            new XAttribute("fontId", fontId),
            new XAttribute("fillId", fillId),
            new XAttribute("borderId", borderId),
            new XAttribute("xfId", "0"),
            new XAttribute("applyNumberFormat", numFmtId > 0 ? "1" : "0"),
            new XAttribute("applyFont", "1"),
            new XAttribute("applyFill", fillId > 0 ? "1" : "0"),
            new XAttribute("applyBorder", borderId > 0 ? "1" : "0"),
            new XAttribute("applyAlignment", "1"),
            align);
    }

    private static XDocument BuildContentTypesXml(int sheetCount)
    {
        var overrides = new List<XElement>
        {
            new(CtNs + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
            new(CtNs + "Override", new XAttribute("PartName", "/xl/styles.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"))
        };
        for (var i = 1; i <= sheetCount; i++)
        {
            overrides.Add(new XElement(CtNs + "Override",
                new XAttribute("PartName", $"/xl/worksheets/sheet{i}.xml"),
                new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
        }

        return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(CtNs + "Types",
                new XElement(CtNs + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                new XElement(CtNs + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                overrides));
    }

    private static XDocument BuildRootRelsXml() =>
        new(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(PkgRelNs + "Relationships",
                new XElement(PkgRelNs + "Relationship",
                    new XAttribute("Id", "rId1"),
                    new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                    new XAttribute("Target", "xl/workbook.xml"))));

    private static XDocument BuildWorkbookXml(IReadOnlyList<string> sheetNames) =>
        new(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(MainNs + "workbook",
                new XAttribute(XNamespace.Xmlns + "r", RelNs.NamespaceName),
                new XElement(MainNs + "sheets",
                    sheetNames.Select((name, idx) => new XElement(MainNs + "sheet",
                        new XAttribute("name", name),
                        new XAttribute("sheetId", idx + 1),
                        new XAttribute(RelNs + "id", $"rId{idx + 1}"))))));

    private static XDocument BuildWorkbookRelsXml(int sheetCount)
    {
        var rels = new List<XElement>();
        for (var i = 1; i <= sheetCount; i++)
        {
            rels.Add(new XElement(PkgRelNs + "Relationship",
                new XAttribute("Id", $"rId{i}"),
                new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                new XAttribute("Target", $"worksheets/sheet{i}.xml")));
        }
        rels.Add(new XElement(PkgRelNs + "Relationship",
            new XAttribute("Id", $"rId{sheetCount + 1}"),
            new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
            new XAttribute("Target", "styles.xml")));

        return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(PkgRelNs + "Relationships", rels));
    }

    private static void WriteXmlEntry(ZipArchive zip, string path, XDocument doc)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        doc.Save(writer);
    }

    private static string SanitizeSheetName(string name)
    {
        var cleaned = new string(name.Where(ch => !":\\/?*[]".Contains(ch)).ToArray()).Trim();
        if (cleaned.Length > 31) cleaned = cleaned[..31].Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "Report" : cleaned;
    }

    private static string SanitizeXmlText(string input) =>
        new(input.Where(c => c == 0x9 || c == 0xA || c == 0xD || (c >= 0x20 && c <= 0xD7FF) || (c >= 0xE000 && c <= 0xFFFD)).ToArray());

    private static string ColLetter(int colIndex)
    {
        var dividend = colIndex;
        var name = string.Empty;
        while (dividend > 0)
        {
            var modulo = (dividend - 1) % 26;
            name = Convert.ToChar('A' + modulo) + name;
            dividend = (dividend - modulo) / 26;
        }
        return name;
    }

    private static string Csv(string? value)
    {
        var safe = (value ?? string.Empty).Replace("\"", "\"\"");
        return $"\"{safe}\"";
    }
}

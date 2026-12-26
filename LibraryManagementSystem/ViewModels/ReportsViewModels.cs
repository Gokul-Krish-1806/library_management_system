using System;
using System.Collections.Generic;

namespace LibraryManagementPortal.ViewModels;

public sealed class ReportFilterViewModel
{
    public string Range { get; set; } = "monthly";
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Search { get; set; }
    public string? Category { get; set; }
}

public sealed class ReportViewModel
{
    public string ReportType { get; set; } = "books";
    public string Title { get; set; } = "Book Reports";
    public ReportFilterViewModel Filter { get; set; } = new();
    public List<string> Categories { get; set; } = new();
    public List<ReportMetricViewModel> Metrics { get; set; } = new();
    public List<ReportRowViewModel> Rows { get; set; } = new();
    public List<ReportChartItemViewModel> Chart { get; set; } = new();
}

public sealed class ReportMetricViewModel
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Format { get; set; } = "number";
}

public sealed class ReportRowViewModel
{
    public Dictionary<string, string> Values { get; set; } = new();
}

public sealed class ReportChartItemViewModel
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

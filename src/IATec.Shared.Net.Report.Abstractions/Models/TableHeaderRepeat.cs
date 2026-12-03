namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Defines on which pages the table header repeats.</summary>
public enum TableHeaderRepeat
{
    /// <summary>Only on the first page.</summary>
    FirstPage = 0,

    /// <summary>On all pages.</summary>
    AllPages = 1,

    /// <summary>Never repeat.</summary>
    None = 2,
}

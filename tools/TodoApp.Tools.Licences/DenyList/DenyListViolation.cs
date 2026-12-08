using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.DenyList;

/// <summary>A package in the report that matches a deny-list entry.</summary>
internal sealed record DenyListViolation(PackageLicence Package, DeniedPackage Entry);

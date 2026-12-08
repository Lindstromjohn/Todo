using System.Text;
using TodoApp.Tools.Licences.Reports;

namespace TodoApp.Tools.Licences.Notices;

/// <summary>Writes the THIRD-PARTY-NOTICES document. Expects input that <see cref="NoticesCheck"/> found complete.</summary>
internal static class NoticesComposer
{
    public static string Compose(
        IReadOnlyList<PackageLicence> packages,
        IReadOnlyList<BundledComponent> components,
        IReadOnlyDictionary<string, string> licenceTexts)
    {
        // Sorted with ordinal comparison, so the same input always gives a byte-identical file on every OS.
        List<PackageLicence> sortedPackages = [.. packages.OrderBy(package => package.Id, StringComparer.OrdinalIgnoreCase)];
        List<BundledComponent> sortedComponents = [.. components.OrderBy(component => component.Component, StringComparer.Ordinal)];

        StringBuilder notices = new();
        AppendHeader(notices);
        AppendAcknowledgements(notices, sortedComponents);
        AppendPackages(notices, sortedPackages);
        AppendComponents(notices, sortedComponents);
        AppendLicenceTexts(notices, sortedPackages, sortedComponents, licenceTexts);
        return notices.ToString();
    }

    private static void AppendHeader(StringBuilder notices)
    {
        AppendLine(notices, "TodoApp third-party notices");
        AppendLine(notices, "");
        AppendLine(notices, "This application includes third-party software under the licences below.");
        AppendLine(notices, "");
    }

    // Attribution lines that a licence explicitly requires (FreeType, IJG, Adobe DNG).
    private static void AppendAcknowledgements(StringBuilder notices, List<BundledComponent> components)
    {
        AppendLine(notices, "== Acknowledgements ==");
        foreach (BundledComponent component in components)
        {
            if (component.Credit is not null)
            {
                AppendLine(notices, component.Credit);
            }
        }

        AppendLine(notices, "");
    }

    private static void AppendPackages(StringBuilder notices, List<PackageLicence> packages)
    {
        AppendLine(notices, "== Packages ==");
        foreach (PackageLicence package in packages)
        {
            AppendLine(notices, $"{package.Id} {package.Version} ({package.Licence})");
            AppendLine(notices, $"  {package.Copyright}");
        }

        AppendLine(notices, "");
    }

    private static void AppendComponents(StringBuilder notices, List<BundledComponent> components)
    {
        AppendLine(notices, "== Components bundled in native libraries ==");
        foreach (BundledComponent component in components)
        {
            string licences = string.Join(" AND ", component.Licences);
            string packages = string.Join(", ", component.BundledIn.Select(package => $"{package.Id} {package.Version}"));
            AppendLine(notices, $"{component.Component} ({licences}), in {packages}");

            foreach (string copyright in component.Copyright)
            {
                AppendLine(notices, $"  {copyright}");
            }
        }

        AppendLine(notices, "");
    }

    // Each licence text appears once, no matter how many packages and components use it.
    private static void AppendLicenceTexts(
        StringBuilder notices,
        List<PackageLicence> packages,
        List<BundledComponent> components,
        IReadOnlyDictionary<string, string> licenceTexts)
    {
        SortedSet<string> usedLicences = new(StringComparer.Ordinal);
        foreach (PackageLicence package in packages)
        {
            usedLicences.Add(package.Licence);
        }

        foreach (BundledComponent component in components)
        {
            usedLicences.UnionWith(component.Licences);
        }

        AppendLine(notices, "== Licence texts ==");
        foreach (string licence in usedLicences)
        {
            AppendLine(notices, "");
            AppendLine(notices, $"--- Licence: {licence} ---");
            AppendLine(notices, licenceTexts[licence].TrimEnd());
        }
    }

    // "\n" on every OS (not Environment.NewLine), so Windows and Linux runs produce the same bytes.
    private static void AppendLine(StringBuilder notices, string line)
    {
        notices.Append(line).Append('\n');
    }
}

using System.Globalization;
using BaptisteTellier.Plugin.VaultAdvisor.Estimating;
using BaptisteTellier.Plugin.VaultAdvisor.Storage;

namespace BaptisteTellier.Plugin.VaultAdvisor.Reports;

public enum ProposalLanguage
{
    English,
    French,
}

/// <summary>
/// The document for the tenant: what was found, what a copy in the vault would hold, and the price. It takes sale prices only, so
/// the cost and the margin of the provider cannot get into it.
/// </summary>
public static class Proposal
{
    /// <summary>More machines than this are counted and not named.</summary>
    public const int MaxListed = 40;

    public sealed record Month(int Number, long Bytes, long Price);

    public sealed record Content(
        string ProviderName, string TenantName, DateOnly Date, int TenantMachines, IReadOnlyList<(string Name, long SourceBytes)> Machines, int Measured, VaultEdition Edition, SizingProfile Profile, IReadOnlyList<Month> Months, string Currency);

    public static byte[] Create(Content content, ProposalLanguage language)
    {
        var french = language == ProposalLanguage.French;
        var culture = CultureInfo.GetCultureInfo(french ? "fr-FR" : "en-GB");
        string T(string english, string translated) => french ? translated : english;
        string Size(long bytes) => FormatSize(bytes, culture, french);
        string Money(long cents) => FormatMoney(cents, content.Currency, culture);

        var pdf = new PdfDocument();
        var title = T("Off-site backup proposal", "Proposition de sauvegarde hors site");
        if (content.ProviderName.Length > 0)
            pdf.Paragraph(content.ProviderName, 11, bold: true, PdfColor.Accent);
        pdf.Paragraph(title, 22, bold: true);
        pdf.Paragraph($"{content.TenantName}{(content.TenantName.Length > 0 ? ", " : "")}{content.Date.ToString("d MMMM yyyy", culture)}", 11, color: PdfColor.Muted);
        pdf.Space(8);
        pdf.Rule(PdfColor.Accent);
        pdf.Space(16);

        void Heading(string text)
        {
            pdf.Space(12);
            pdf.Need(60);
            pdf.Paragraph(text, 14, bold: true);
            pdf.Space(4);
        }

        Heading(T("What we found", "Ce que nous avons constaté"));
        var count = content.Machines.Count;
        pdf.Paragraph(T(
            $"This proposal covers {count} of your {content.TenantMachines} machines with a backup. They hold {Size(content.Machines.Sum(machine => machine.SourceBytes))} of data.",
            $"Cette proposition concerne {count} de vos {content.TenantMachines} machines sauvegardées. Elles contiennent {Size(content.Machines.Sum(machine => machine.SourceBytes))} de données."));
        pdf.Space(4);
        pdf.Paragraph(T(
            "When the only backup is lost together with the machine, for example in a fire or a ransomware attack, the data cannot be restored. A second copy in another place protects against that.",
            "Si la seule sauvegarde disparaît en même temps que la machine, par exemple lors d'un incendie ou d'une attaque par rançongiciel, les données ne peuvent plus être restaurées. Une seconde copie, dans un autre lieu, protège de ce risque."));

        Heading(T("What we propose", "Ce que nous proposons"));
        var edition = content.Edition == VaultEdition.Advanced ? "Advanced" : "Foundation";
        pdf.Paragraph(T(
            $"A copy of these backups in Veeam Data Cloud Vault, {edition} edition: cloud storage that is encrypted, and immutable for at least {Sizing.MinVaultDays} days, so that nobody can change or delete the copies before their time.",
            $"Une copie de ces sauvegardes dans Veeam Data Cloud Vault, édition {edition} : un stockage cloud chiffré et immuable pendant au moins {Sizing.MinVaultDays} jours, où personne ne peut modifier ni supprimer les copies avant leur échéance."));
        pdf.Space(4);
        pdf.Paragraph($"{T("Kept", "Conservation")}{T(":", " :")} {Retention(content.Profile, french)}.");

        if (content.Profile.RetentionDays < Sizing.MinVaultDays)
        {
            pdf.Paragraph(T(
                $"The volume counts {Sizing.MinVaultDays} days, because the vault does not release a copy earlier.",
                $"Le volume compte {Sizing.MinVaultDays} jours, car Vault ne libère aucune copie plus tôt."));
        }

        Heading(T("Volume and price", "Volume et prix"));
        var shown = content.Months.Where(month => month.Number == 1 || month.Number % 12 == 0).ToList();
        pdf.Table(
            [T("Month", "Mois"), T("Estimated volume", "Volume estimé"), T("Price per month", "Prix par mois")],
            shown.Select(month => (IReadOnlyList<string>)[month.Number.ToString(culture), Size(month.Bytes), Money(month.Price)]).ToList(),
            [140, 140]);
        pdf.Space(8);
        pdf.Paragraph(T(
            $"Total over {content.Months.Count} months: {Money(content.Months.Sum(month => month.Price))}, excluding taxes.",
            $"Total sur {content.Months.Count} mois : {Money(content.Months.Sum(month => month.Price))} hors taxes."), 11, bold: true);

        Heading(T("Machines", "Machines"));
        pdf.Table([T("Name", "Nom"), T("Data", "Données")], content.Machines.Take(MaxListed).Select(machine => (IReadOnlyList<string>)[machine.Name, Size(machine.SourceBytes)]).ToList(), [120]);
        if (count > MaxListed)
        {
            pdf.Space(6);
            pdf.Paragraph(T($"And {count - MaxListed} more.", $"Et {count - MaxListed} de plus."), color: PdfColor.Muted);
        }

        Heading(T("How this was estimated", "Comment ce volume est estimé"));
        var profile = content.Profile;
        if (content.Measured > 0)
        {
            pdf.Paragraph(T(
                $"For {content.Measured} of {count} machines, the volume starts from the size of their last full backup and of their recent daily backups.",
                $"Pour {content.Measured} machines sur {count}, le volume part de la taille de leur dernière sauvegarde complète et de leurs sauvegardes quotidiennes récentes."), 9, color: PdfColor.Muted);
        }

        if (content.Measured < count)
        {
            pdf.Paragraph(T(
                $"For {(content.Measured > 0 ? "the others" : "all machines")}, it assumes that compression and deduplication save {Percent(profile.ReductionPercent, culture)} of the data and that {Percent(profile.ChangePercent, culture)} changes each day.",
                $"Pour {(content.Measured > 0 ? "les autres" : "toutes les machines")}, il suppose que la compression et la déduplication économisent {Percent(profile.ReductionPercent, culture)} des données et que {Percent(profile.ChangePercent, culture)} changent chaque jour."), 9, color: PdfColor.Muted);
        }

        pdf.Paragraph(T(
            $"Older restore points only add the blocks that are new. The data is expected to grow by {Percent(profile.GrowthPercent, culture)} a year. All this is an estimate: the invoice follows the volume that is really stored.",
            $"Les points de restauration plus anciens n'ajoutent que les blocs nouveaux. Les données devraient augmenter de {Percent(profile.GrowthPercent, culture)} par an. Tout cela est une estimation : la facture suit le volume réellement stocké."), 9, color: PdfColor.Muted);

        return pdf.Save(title, string.Join(" - ", new[] { content.ProviderName, title, content.TenantName }.Where(part => part.Length > 0)));
    }

    private static string Retention(SizingProfile profile, bool french)
    {
        var parts = new List<string> { french ? $"{profile.RetentionDays} jours" : $"{profile.RetentionDays} days" };
        void Add(int count, string english, string translated)
        {
            if (count > 0)
                parts.Add($"{count} {(french ? translated : english)}");
        }

        Add(profile.Weekly, "weekly", profile.Weekly > 1 ? "hebdomadaires" : "hebdomadaire");
        Add(profile.Monthly, "monthly", profile.Monthly > 1 ? "mensuelles" : "mensuelle");
        Add(profile.Yearly, "yearly", profile.Yearly > 1 ? "annuelles" : "annuelle");
        return string.Join(", ", parts);
    }

    private static string Percent(double value, CultureInfo culture) => value.ToString("0.##", culture) + (culture.TwoLetterISOLanguageName == "fr" ? " %" : "%");

    private static string FormatSize(long bytes, CultureInfo culture, bool french)
    {
        var (value, unit) = bytes >= PriceBook.Terabyte ? (bytes / PriceBook.Terabyte, french ? "To" : "TB") : (bytes / (PriceBook.Terabyte / 1024), french ? "Go" : "GB");
        return $"{value.ToString(unit[0] == 'T' ? "0.00" : "0", culture)} {unit}";
    }

    private static string FormatMoney(long cents, string currency, CultureInfo culture) => $"{(cents / 100m).ToString("N2", culture)} {currency}";
}

using System.Collections.ObjectModel;
using ExamenVH.Core.Domain;
using System.Windows.Threading;

namespace ExamenVH.App.ViewModels;

/// <summary>Ligne consolidée des postes de surveillance d'une épreuve dans une salle.</summary>
public sealed record LigneSuiviEpreuve(
    string Date, string Horaire, string Epreuve, string Salle,
    string Surveillants, string Couverture, string Etat, int DebutTri);

internal static class DonneesSuiviEpreuves
{
    public static List<LigneSuiviEpreuve> Charger(DateTime jour, bool uniquementJour)
    {
        var contexte = AppServices.Surveillances.Charger();
        var besoins = Surveillance.Besoins(contexte);
        var maintenant = DateTime.Now;
        var lignes = new List<LigneSuiviEpreuve>();

        foreach (var groupe in besoins
            .Where(p => !uniquementJour || p.Date == jour.ToString("yyyy-MM-dd"))
            .GroupBy(p => new { p.Date, p.Epreuve, p.Salle, p.Debut, p.Fin })
            .OrderBy(g => g.Key.Date, StringComparer.Ordinal)
            .ThenBy(g => g.Key.Debut)
            .ThenBy(g => g.Key.Salle, StringComparer.CurrentCultureIgnoreCase))
        {
            var postes = groupe.ToList();
            var affectes = postes
                .Select(p => contexte.Session.Planning.GetValueOrDefault(p.Cle))
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.CurrentCultureIgnoreCase)
                .OrderBy(n => n, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            var date = DateTime.TryParseExact(groupe.Key.Date, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var d)
                ? d.ToString("dd/MM/yyyy") : groupe.Key.Date;
            var debut = TimeSpan.FromMinutes(groupe.Key.Debut);
            var fin = TimeSpan.FromMinutes(groupe.Key.Fin);
            var debutDate = DateTime.TryParseExact(groupe.Key.Date, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var dateJour)
                ? dateJour.Date.Add(debut) : jour.Date.Add(debut);
            var finDate = debutDate.Date.Add(fin);
            var etat = maintenant < debutDate ? "À venir"
                : maintenant < finDate ? "En cours" : "Terminée";
            var salle = groupe.Key.Salle ?? "Poste volant";
            lignes.Add(new LigneSuiviEpreuve(date, debut.ToString(@"hh\:mm") + " – " + fin.ToString(@"hh\:mm"),
                groupe.Key.Epreuve, salle,
                affectes.Count == 0 ? "Non affecté" : string.Join(", ", affectes),
                $"{affectes.Count}/{postes.Count} surveillant(s)",
                affectes.Count < postes.Count ? "À compléter" : etat,
                groupe.Key.Debut));
        }
        return lignes;
    }
}

public sealed class AujourdHuiViewModel : PageViewModel
{
    public override string Titre => "Aujourd’hui";
    public override string Icone => "\uE787";
    public ObservableCollection<LigneSuiviEpreuve> Epreuves { get; } = [];
    public string DateAffichee => DateTime.Today.ToString("dddd d MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
    public int NombreEpreuves => Epreuves.Select(e => e.Epreuve).Distinct().Count();
    public int NombreSalles => Epreuves.Select(e => e.Salle).Distinct().Count();
    public int PostesACompleter => Epreuves.Count(e => e.Couverture.StartsWith("0/") || e.Etat == "À compléter");

    public override void Refresh()
    {
        Epreuves.Clear();
        try
        {
            foreach (var ligne in DonneesSuiviEpreuves.Charger(DateTime.Today, true)) Epreuves.Add(ligne);
            OnPropertyChanged(nameof(NombreEpreuves));
            OnPropertyChanged(nameof(NombreSalles));
            OnPropertyChanged(nameof(PostesACompleter));
            OnPropertyChanged(nameof(DateAffichee));
            Info(Epreuves.Count == 0
                ? "Aucune épreuve n’est planifiée aujourd’hui dans la session active."
                : $"{NombreEpreuves} épreuve(s), {NombreSalles} salle(s) et {PostesACompleter} salle(s) à compléter.");
        }
        catch (Exception ex) { Erreur("Le planning du jour n’a pas pu être chargé : " + ex.Message); }
    }
}

public sealed class EpreuvesEnDirectViewModel : PageViewModel
{
    private readonly DispatcherTimer _actualisation = new() { Interval = TimeSpan.FromSeconds(30) };

    public EpreuvesEnDirectViewModel()
    {
        _actualisation.Tick += (_, _) =>
        {
            if (MainViewModel.Courant?.PageCourante == this) Refresh();
        };
        _actualisation.Start();
    }
    public override string Titre => "Vue des épreuves en direct";
    public override string Icone => "\uE916";
    public ObservableCollection<LigneSuiviEpreuve> Epreuves { get; } = [];
    public string Horodatage { get; private set; } = "";
    public int EnCours => Epreuves.Count(e => e.Etat == "En cours");
    public int AVenir => Epreuves.Count(e => e.Etat == "À venir");
    public int Terminees => Epreuves.Count(e => e.Etat == "Terminée");
    public int ACompleter => Epreuves.Count(e => e.Etat == "À compléter");

    public override void Refresh()
    {
        Epreuves.Clear();
        try
        {
            var maintenant = DateTime.Now;
            foreach (var ligne in DonneesSuiviEpreuves.Charger(maintenant.Date, true)) Epreuves.Add(ligne);
            Horodatage = "Actualisé à " + maintenant.ToString("HH:mm:ss");
            OnPropertyChanged(nameof(Horodatage));
            OnPropertyChanged(nameof(EnCours));
            OnPropertyChanged(nameof(AVenir));
            OnPropertyChanged(nameof(Terminees));
            OnPropertyChanged(nameof(ACompleter));
            Info("Suivi du planning et des affectations de surveillance du jour. Les états horaires sont calculés à partir de l’heure locale du poste.");
        }
        catch (Exception ex) { Erreur("La vue des épreuves n’a pas pu être chargée : " + ex.Message); }
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ExamenVH.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public ObservableCollection<PageViewModel> Pages { get; }
    public ObservableCollection<MenuGroupViewModel> MenuGroups { get; } = [];
    [ObservableProperty] private bool _modeSimplifie;

    [RelayCommand]
    private void BasculerModeSimplifie() => ModeSimplifie = !ModeSimplifie;

    [RelayCommand]
    private void SelectionnerPage(PageViewModel? page)
    {
        if (page is not null) PageCourante = page;
    }

    partial void OnModeSimplifieChanged(bool value)
    {
        AppServices.Settings.Set("Interface.ModeSimplifie", value ? "true" : "false");
        ConstruireMenus();
    }

    private T Page<T>() where T : PageViewModel => Pages.OfType<T>().First();

    private void ConstruireMenus()
    {
        MenuGroups.Clear();
        MenuEntry Item<T>(string titre, string? icone = null) where T : PageViewModel
        {
            var page = Pages.OfType<T>().FirstOrDefault();
            return new MenuEntry(titre, icone ?? page?.Icone ?? "", page);
        }
        MenuEntry Indisponible(string titre, string icone) => new(titre, icone, null);

        if (!ModeSimplifie)
        {
            MenuGroups.Add(new("Vue d’ensemble", "", [
                Item<AccueilViewModel>("Accueil"),
                Item<TableauDeBordViewModel>("Tableau de bord"),
                Item<AujourdHuiViewModel>("Aujourd’hui"),
                Item<EpreuvesEnDirectViewModel>("Vue des épreuves en direct"),
                Item<EpreuvesViewModel>("Agenda des examens"),
                Item<SessionsViewModel>("Sessions d’examen"),
                Item<PublicationViewModel>("Contrôle & publication"),
                Item<VersionsViewModel>("Versions"),
                Item<JournalViewModel>("Journal")
            ]));
            MenuGroups.Add(new("Préparer", "", [
                Item<EtablissementViewModel>("Établissement & documents"),
                Item<EpreuvesViewModel>("Épreuves et horaires"),
                Item<ImportViewModel>("Importer élèves & professeurs"),
                Item<ElevesViewModel>("Élèves"),
                Item<EnseignantsViewModel>("Enseignants"),
                Item<SallesViewModel>("Salles"),
                Item<AmenagementsViewModel>("Aménagements"),
                Item<SpecialitesViewModel>("Spécialités de Terminale")
            ]));
            MenuGroups.Add(new("Organiser", "", [
                Item<RepartitionViewModel>("Répartition dans les salles"),
                Item<SurveillancesViewModel>("Générer les surveillances"),
                Item<SurveillancesViewModel>("Vue par salle"),
                Item<PlanningProfsViewModel>("Vue par enseignant"),
                Item<OrauxViewModel>("Oraux : stage, EAF, DNB"),
                Item<MoteurOrauxViewModel>("Moteur de génération des oraux"),
                Item<AncienOrauxViewModel>("Archives des oraux"),
                Item<GrillesViewModel>("Grilles de surveillance")
            ]));
            MenuGroups.Add(new("Outils avancés", "", [
                Item<RepriseViewModel>("Reprise / restauration de session"),
                Item<ApparenceViewModel>("Personnalisation de l’application")
            ]));
        }
        else
        {
            MenuGroups.Add(new("Suivi de session", "", [
                Item<EpreuvesEnDirectViewModel>("Vue des épreuves en direct")
            ]));
        }

        MenuGroups.Add(new("Documents", "", [
            Item<ConvocationsElevesViewModel>("Convocations élèves"),
            Item<ConvocationsEnseignantsViewModel>("Convocations surveillants & jurys"),
            Item<PochettesExamenViewModel>("Pochettes d’examen"),
            Item<SecretariatViewModel>("Documents du secrétariat")
        ]));
        MenuGroups.Add(new("Suivi & résultats", "", [
            Item<IncidentsViewModel>("Absences & incidents"),
            Item<ResultatsViewModel>("Import des notes"),
            Item<ResultatsViewModel>("Analyse statistique"),
            Item<ResultatsViewModel>("Relevés"),
            Item<ResultatsViewModel>("Graphiques"),
            Item<ResultatsViewModel>("Simulation DNB")
        ]));
        MenuGroups.Add(new("Aide & compte", "", [
            Item<GuideViewModel>("Guide pas à pas"),
            Item<ApparenceViewModel>("Apparence"),
            Item<SauvegardesViewModel>("Sauvegardes"),
            Item<SynchroEnLigneViewModel>("Synchronisation en ligne"),
            Item<MisesAJourViewModel>("Mises à jour")
        ]));
    }
    public MisesAJourViewModel MisesAJour { get; }

    [ObservableProperty] private PageViewModel _pageCourante;
    [ObservableProperty] private string _nomEtablissement = "";
    [ObservableProperty] private byte[]? _logo;
    [ObservableProperty] private string _bandeauMiseAJour = "";
    [ObservableProperty] private string _sessionActive = "";
    /// <summary>État de la synchronisation en ligne (en-tête) ; vide si non connecté.</summary>
    [ObservableProperty] private string _etatEnLigne = "";
    public SynchroEnLigneViewModel EnLigne { get; }

    public string Version => "Version " + AppServices.Version;

    /// <summary>Fenêtre principale (pour les écrans qui renvoient vers un autre écran).</summary>
    public static MainViewModel? Courant { get; private set; }

    public MainViewModel()
    {
        Courant = this;
        MisesAJour = new MisesAJourViewModel();
        EnLigne = new SynchroEnLigneViewModel();
        var accueil = new AccueilViewModel(this);
        Pages =
        [
            accueil,
            new TableauDeBordViewModel(this),
            new AujourdHuiViewModel(),
            new EpreuvesEnDirectViewModel(),
            new PochettesExamenViewModel(),
            new GuideViewModel(this),
            new EtablissementViewModel(this),
            new SessionsViewModel(this),
            new ElevesViewModel(this),
            new EnseignantsViewModel(this),
            new SallesViewModel(),
            new AmenagementsViewModel(),
            new SpecialitesViewModel(),
            new EpreuvesViewModel(),
            new RepartitionViewModel(),
            new SurveillancesViewModel(),
            new GrillesViewModel(),
            new PlanningProfsViewModel(),
            new OrauxViewModel(this),
            new MoteurOrauxViewModel(this),
            new AncienOrauxViewModel(this),
            new ConvocationsElevesViewModel(),
            new ConvocationsEnseignantsViewModel(),
            new SecretariatViewModel(),
            new PublicationViewModel(this),
            new IncidentsViewModel(),
            new ResultatsViewModel(),
            new ApparenceViewModel(this),
            new ImportViewModel(),
            new RepriseViewModel(this),
            new SauvegardesViewModel(),
            EnLigne,
            new VersionsViewModel(this),
            new JournalViewModel(),
            MisesAJour,
        ];
        _pageCourante = accueil;
        ModeSimplifie = AppServices.Settings.GetBool("Interface.ModeSimplifie", false);
        ConstruireMenus();
        RafraichirEnTete();
        accueil.Refresh();
        AppServices.SauvegardeFaite += () => { if (PageCourante is AccueilViewModel or SauvegardesViewModel) PageCourante.Refresh(); };
        AppServices.EnLigne.EtatChange += e => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
            EtatEnLigne = AppServices.EnLigne.Connecte ? "En ligne : " + SynchroEnLigneViewModel.Libelle(e) : "");
        // Données reçues d'un autre appareil : en-tête et écran affiché rechargés (jamais pendant une saisie : la synchro attend)
        AppServices.EnLigne.DonneesRecues += () => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() =>
        {
            RafraichirEnTete();
            if (PageCourante is not ListeViewModel { Modifie: true }) PageCourante.Refresh();
        });
        if (AppServices.EnLigne.Connecte) EtatEnLigne = "En ligne : connexion…";
    }

    partial void OnPageCouranteChanging(PageViewModel value)
    {
        // Quitter une liste : proposer d'enregistrer ce qui ne l'est pas
        if (PageCourante is ListeViewModel l && l.Modifie && Dialogues.Confirmer($"« {l.Titre} » : des modifications n'ont pas été enregistrées. Les enregistrer maintenant ?"))
            l.EnregistrerCommand.Execute(null);
    }

    partial void OnPageCouranteChanged(PageViewModel value)
    {
        value.Message = "";
        value.Refresh();
    }

    /// <summary>Recrée l'écran affiché (après un changement de thème), en gardant son message.</summary>
    public void Redessiner()
    {
        var p = PageCourante;
        var (m, e) = (p.Message, p.MessageErreur);
        _pageCourante = Pages[0];
        OnPropertyChanged(nameof(PageCourante));
        _pageCourante = p;
        OnPropertyChanged(nameof(PageCourante));
        p.Message = m; p.MessageErreur = e;
    }

    public void Aller<T>() where T : PageViewModel => PageCourante = Pages.OfType<T>().First();

    public void RafraichirEnTete()
    {
        using var db = AppServices.Database.CreateContext();
        var e = db.Etablissements.First();
        NomEtablissement = e.Nom;
        Logo = e.Logo;
        // Le thème suit les données (reprise du fichier du site, restauration d'une version)
        try { Apparence.Appliquer(e.Theme, e.Accent); } catch { }
        SessionActive = AppServices.Referentiel.SessionActive()?.Libelle ?? "";
    }

    /// <summary>Recherche discrète d'une nouvelle version au démarrage.</summary>
    public async Task VerifierMisesAJourAsync()
    {
        var v = await MisesAJour.RechercherSilencieusementAsync();
        BandeauMiseAJour = v is null ? "" : $"La version {v} d'EXAMENVH est disponible.";
    }

    [RelayCommand]
    private void OuvrirMisesAJour() => PageCourante = MisesAJour;

    [RelayCommand]
    private void OuvrirEnLigne() => PageCourante = EnLigne;
}


/// <summary>Entrée de navigation alignée sur les rubriques de l'application web.</summary>
public sealed class MenuEntry(string titre, string icone, PageViewModel? page)
{
    public string Titre { get; } = titre;
    public string Icone { get; } = icone;
    public PageViewModel? Page { get; } = page;
    public bool Disponible => Page is not null;
}

/// <summary>Groupe repliable du menu principal.</summary>
public sealed class MenuGroupViewModel(string titre, string icone, IEnumerable<MenuEntry> elements)
{
    public string Titre { get; } = titre;
    public string Icone { get; } = icone;
    public ObservableCollection<MenuEntry> Elements { get; } = new(elements);
}

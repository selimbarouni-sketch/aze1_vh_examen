using ExamenVH.Core.Rapports;

namespace ExamenVH.App.ViewModels;

/// <summary>Accès direct à la génération des pochettes sujets et copies de la session active.</summary>
public sealed partial class PochettesExamenViewModel : DocumentsViewModelBase
{
    public override string Titre => "Pochettes d’examen";
    public override string Icone => "\uE8A5";

    public string TextePochettesMatieres
    {
        get => LireTexte("txtPochetteMatieres", "");
        set
        {
            EcrireTexte("txtPochetteMatieres", value, "Contenu des pochettes matières");
            OnPropertyChanged();
        }
    }

    public override void Refresh()
    {
        base.Refresh();
        OnPropertyChanged(nameof(TextePochettesMatieres));
    }

    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private void Generer()
    {
        Produire("Pochettes sujets / copies", "Pochettes_Matieres.pdf",
            DocumentsSecretariat.PochettesMatieres,
            "Aucune pochette à produire pour les catégories des épreuves.");
    }
}
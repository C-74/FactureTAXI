using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FactureTAXI.Models;
using FactureTAXI.Services;

namespace FactureTAXI.ViewModels
{
    public partial class SettingsViewModel : ObservableObject
    {
        private readonly DbService _dbService;

        // Company Details properties
        [ObservableProperty] private string _companyNom = string.Empty;
        [ObservableProperty] private string _companyAdresse = string.Empty;
        [ObservableProperty] private string _companyTelephone = string.Empty;
        [ObservableProperty] private string _companyEmail = string.Empty;
        [ObservableProperty] private string _companySiret = string.Empty;
        [ObservableProperty] private string _companyIban = string.Empty;
        [ObservableProperty] private string _companyBic = string.Empty;
        [ObservableProperty] private string _companyLogoPath = string.Empty;

        // Clients CRUD properties
        public ObservableCollection<Client> Clients { get; } = new();
        [ObservableProperty] private Client? _selectedClient;
        [ObservableProperty] private string _clientNom = string.Empty;
        [ObservableProperty] private string _clientAdresse = string.Empty;
        [ObservableProperty] private string _clientEmail = string.Empty;
        [ObservableProperty] private string _clientTelephone = string.Empty;
        [ObservableProperty] private string _clientSiret = string.Empty;
        [ObservableProperty] private string _clientCodeEngagement = string.Empty;
        [ObservableProperty] private string _clientCodeService = string.Empty;
        [ObservableProperty] private bool _isEditingClient;

        // Products CRUD properties
        public ObservableCollection<Produit> Produits { get; } = new();
        [ObservableProperty] private Produit? _selectedProduit;
        [ObservableProperty] private string _produitLibelle = string.Empty;
        [ObservableProperty] private double _produitPrixUnitaire;
        [ObservableProperty] private double _produitTauxTva;
        [ObservableProperty] private bool _isEditingProduit;

        public SettingsViewModel(DbService dbService)
        {
            _dbService = dbService;
            LoadCompanySettings();
            LoadClients();
            LoadProduits();
        }

        #region Company Info Operations
        private void LoadCompanySettings()
        {
            var info = _dbService.GetCompanyInfo();
            CompanyNom = info.Nom;
            CompanyAdresse = info.Adresse;
            CompanyTelephone = info.Telephone;
            CompanyEmail = info.Email;
            CompanySiret = info.Siret;
            CompanyIban = info.Iban;
            CompanyBic = info.Bic;
            CompanyLogoPath = info.LogoPath;
        }

        [RelayCommand]
        private void SaveCompanySettings()
        {
            // Auto-cleanup spaces for code fields
            CompanySiret = (CompanySiret ?? "").Replace(" ", "");
            CompanyIban = (CompanyIban ?? "").Replace(" ", "").ToUpper();
            CompanyBic = (CompanyBic ?? "").Replace(" ", "").ToUpper();

            if (string.IsNullOrWhiteSpace(CompanyNom))
            {
                System.Windows.MessageBox.Show("Le nom commercial de l'entreprise est obligatoire.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (string.IsNullOrWhiteSpace(CompanyAdresse))
            {
                System.Windows.MessageBox.Show("L'adresse de l'entreprise est obligatoire.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateSiret(CompanySiret))
            {
                System.Windows.MessageBox.Show("Le numéro SIRET de l'entreprise est invalide. Il doit contenir exactement 14 chiffres.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidatePhone(CompanyTelephone))
            {
                System.Windows.MessageBox.Show("Le numéro de téléphone contient des caractères non autorisés.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateEmail(CompanyEmail))
            {
                System.Windows.MessageBox.Show("L'adresse email est invalide. Elle doit contenir un '@' et aucun espace.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateIban(CompanyIban))
            {
                System.Windows.MessageBox.Show("L'IBAN est invalide (doit commencer par des lettres, faire au moins 15 caractères et être alphanumérique).", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateBic(CompanyBic))
            {
                System.Windows.MessageBox.Show("Le code BIC est invalide. Il doit comporter 8 ou 11 caractères alphanumériques.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }

            var info = new CompanyInfo
            {
                Nom = CompanyNom,
                Adresse = CompanyAdresse,
                Telephone = CompanyTelephone,
                Email = CompanyEmail,
                Siret = CompanySiret,
                Iban = CompanyIban,
                Bic = CompanyBic,
                LogoPath = CompanyLogoPath
            };

            _dbService.SaveCompanyInfo(info);
            System.Windows.MessageBox.Show("Réglages de l'entreprise enregistrés avec succès !", "Succès", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }
        #endregion

        #region Clients Operations
        private void LoadClients()
        {
            Clients.Clear();
            var list = _dbService.GetAllClients();
            foreach (var c in list)
            {
                Clients.Add(c);
            }
        }

        partial void OnSelectedClientChanged(Client? value)
        {
            if (value != null)
            {
                ClientNom = value.Nom;
                ClientAdresse = value.Adresse;
                ClientEmail = value.Email;
                ClientTelephone = value.Telephone;
                ClientSiret = value.Siret;
                ClientCodeEngagement = value.CodeEngagement;
                ClientCodeService = value.CodeService;
                IsEditingClient = true;
            }
            else
            {
                ClearClientForm();
            }
        }

        [RelayCommand]
        private void NewClient()
        {
            SelectedClient = null;
            ClearClientForm();
            IsEditingClient = true;
        }

        [RelayCommand]
        private void SaveClient()
        {
            // Auto-cleanup spaces for code fields
            ClientSiret = (ClientSiret ?? "").Replace(" ", "");

            if (string.IsNullOrWhiteSpace(ClientNom))
            {
                System.Windows.MessageBox.Show("Le nom ou la raison sociale du client est obligatoire.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateSiret(ClientSiret))
            {
                System.Windows.MessageBox.Show("Le numéro SIRET du client est invalide. Il doit contenir exactement 14 chiffres.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidatePhone(ClientTelephone))
            {
                System.Windows.MessageBox.Show("Le numéro de téléphone du client contient des caractères non autorisés.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }
            if (!ValidateEmail(ClientEmail))
            {
                System.Windows.MessageBox.Show("L'adresse email du client est invalide. Elle doit contenir un '@' et aucun espace.", "Erreur de validation", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
                return;
            }

            var client = SelectedClient ?? new Client();
            client.Nom = ClientNom;
            client.Adresse = ClientAdresse;
            client.Email = ClientEmail;
            client.Telephone = ClientTelephone;
            client.Siret = ClientSiret;
            client.CodeEngagement = ClientCodeEngagement;
            client.CodeService = ClientCodeService;

            _dbService.SaveClient(client);
            
            LoadClients();
            ClearClientForm();
            System.Windows.MessageBox.Show("Fiche client enregistrée avec succès !", "Succès", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
        }

        [RelayCommand]
        private void DeleteClient()
        {
            if (SelectedClient == null) return;
            _dbService.DeleteClient(SelectedClient.ID);
            LoadClients();
            ClearClientForm();
        }

        private void ClearClientForm()
        {
            ClientNom = string.Empty;
            ClientAdresse = string.Empty;
            ClientEmail = string.Empty;
            ClientTelephone = string.Empty;
            ClientSiret = string.Empty;
            ClientCodeEngagement = string.Empty;
            ClientCodeService = string.Empty;
            IsEditingClient = false;
        }
        #endregion

        #region Produits Operations
        private void LoadProduits()
        {
            Produits.Clear();
            var list = _dbService.GetAllProduits();
            foreach (var p in list)
            {
                Produits.Add(p);
            }
        }

        partial void OnSelectedProduitChanged(Produit? value)
        {
            if (value != null)
            {
                ProduitLibelle = value.Libelle;
                ProduitPrixUnitaire = value.PrixUnitaire;
                ProduitTauxTva = value.TauxTva;
                IsEditingProduit = true;
            }
            else
            {
                ClearProduitForm();
            }
        }

        [RelayCommand]
        private void NewProduit()
        {
            SelectedProduit = null;
            ClearProduitForm();
            IsEditingProduit = true;
        }

        [RelayCommand]
        private void SaveProduit()
        {
            if (string.IsNullOrWhiteSpace(ProduitLibelle)) return;

            var prod = SelectedProduit ?? new Produit();
            prod.Libelle = ProduitLibelle;
            prod.PrixUnitaire = ProduitPrixUnitaire;
            prod.TauxTva = ProduitTauxTva;

            _dbService.SaveProduit(prod);

            LoadProduits();
            ClearProduitForm();
        }

        [RelayCommand]
        private void DeleteProduit()
        {
            if (SelectedProduit == null) return;
            _dbService.DeleteProduit(SelectedProduit.ID);
            LoadProduits();
            ClearProduitForm();
        }

        private void ClearProduitForm()
        {
            ProduitLibelle = string.Empty;
            ProduitPrixUnitaire = 0;
            ProduitTauxTva = 0;
            IsEditingProduit = false;
        }
        #endregion

        #region Validation Helpers
        private bool ValidateEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return true;
            return email.Contains("@") && !email.Contains(" ");
        }

        private bool ValidateSiret(string siret)
        {
            if (string.IsNullOrEmpty(siret)) return true;
            return siret.Length == 14 && siret.All(char.IsDigit);
        }

        private bool ValidatePhone(string phone)
        {
            if (string.IsNullOrEmpty(phone)) return true;
            return phone.All(c => char.IsDigit(c) || c == ' ' || c == '+' || c == '-' || c == '(' || c == ')' || c == '/' || c == '.');
        }

        private bool ValidateIban(string iban)
        {
            if (string.IsNullOrEmpty(iban)) return false;
            return iban.Length >= 15 && char.IsLetter(iban[0]) && char.IsLetter(iban[1]) && iban.All(char.IsLetterOrDigit);
        }

        private bool ValidateBic(string bic)
        {
            if (string.IsNullOrEmpty(bic)) return false;
            return (bic.Length == 8 || bic.Length == 11) && bic.All(char.IsLetterOrDigit);
        }
        #endregion
    }
}

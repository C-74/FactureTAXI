using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FactureTAXI.Models;
using FactureTAXI.Services;

namespace FactureTAXI.ViewModels
{
    public partial class InvoiceViewModel : ObservableObject
    {
        private readonly DbService _dbService;
        private readonly PdfService _pdfService;
        private int _editingInvoiceId = 0;

        // Invoices History
        public ObservableCollection<Facture> Invoices { get; } = new();
        [ObservableProperty] private Facture? _selectedInvoice;

        // Clients lookup (for form)
        public ObservableCollection<Client> Clients { get; } = new();
        [ObservableProperty] private Client? _formClient;

        // Products lookup (for quick-add)
        public ObservableCollection<Produit> Produits { get; } = new();
        [ObservableProperty] private Produit? _quickAddProduit;

        // Current Invoice Form Fields
        [ObservableProperty] private string _numero = string.Empty;
        [ObservableProperty] private string _date = string.Empty;
        [ObservableProperty] private string _periodStart = string.Empty;
        [ObservableProperty] private string _periodEnd = string.Empty;
        [ObservableProperty] private string _studentName = string.Empty;
        [ObservableProperty] private string _statut = "En attente"; // En attente, Payée
        [ObservableProperty] private string _newStudentName = string.Empty;
        public ObservableCollection<string> SelectedStudents { get; } = new();

        public ObservableCollection<LigneFactureViewModel> FormLignes { get; } = new();

        // Computed totals for UI binding
        [ObservableProperty] private double _sousTotal;
        [ObservableProperty] private double _tva;
        [ObservableProperty] private double _total;

        public InvoiceViewModel(DbService dbService, PdfService pdfService)
        {
            _dbService = dbService;
            _pdfService = pdfService;
            
            LoadInvoices();
            LoadLookupData();
            NewInvoice();
        }

        public void LoadInvoices()
        {
            Invoices.Clear();
            var list = _dbService.GetAllFactures();
            foreach (var f in list)
            {
                Invoices.Add(f);
            }
        }

        public void LoadLookupData()
        {
            Clients.Clear();
            foreach (var c in _dbService.GetAllClients())
            {
                Clients.Add(c);
            }

            Produits.Clear();
            foreach (var p in _dbService.GetAllProduits())
            {
                Produits.Add(p);
            }
        }

        partial void OnSelectedInvoiceChanged(Facture? value)
        {
            if (value != null)
            {
                _editingInvoiceId = value.ID;
                Numero = value.Numero;
                Date = value.Date;
                PeriodStart = value.PeriodStart;
                PeriodEnd = value.PeriodEnd;
                StudentName = value.StudentName;
                SelectedStudents.Clear();
                if (!string.IsNullOrEmpty(value.StudentName))
                {
                    var parts = value.StudentName.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var part in parts)
                    {
                        SelectedStudents.Add(part.Trim());
                    }
                }
                Statut = value.Statut;

                FormClient = Clients.FirstOrDefault(c => c.ID == value.ClientID);

                FormLignes.Clear();
                foreach (var line in value.Lignes)
                {
                    var lineVm = new LigneFactureViewModel(line, OnLineChanged);
                    FormLignes.Add(lineVm);
                }

                RecalculateTotals();
            }
        }

        partial void OnFormClientChanged(Client? value)
        {
            // If creating new invoice, we might auto-load some fields or settings if needed
        }

        private void OnLineChanged()
        {
            RecalculateTotals();
        }

        public void RecalculateTotals()
        {
            double sub = 0;
            double tax = 0;
            foreach (var l in FormLignes)
            {
                sub += l.TotalLigne;
                tax += l.TotalLigne * (l.TauxTva / 100.0);
            }
            SousTotal = sub;
            Tva = tax;
            Total = sub + tax;
        }

        [RelayCommand]
        private void NewInvoice()
        {
            _editingInvoiceId = 0;
            SelectedInvoice = null;
            Numero = _dbService.SuggestNextInvoiceNumber();
            Date = DateTime.Now.ToString("dd/MM/yyyy");
            PeriodStart = string.Empty;
            PeriodEnd = string.Empty;
            StudentName = string.Empty;
            SelectedStudents.Clear();
            NewStudentName = string.Empty;
            Statut = "En attente";
            FormClient = Clients.FirstOrDefault();
            FormLignes.Clear();
            RecalculateTotals();
        }

        [RelayCommand]
        private void AddQuickProduct()
        {
            if (QuickAddProduit == null) return;

            // Check if product is already in the list
            var existing = FormLignes.FirstOrDefault(l => l.ProduitID == QuickAddProduit.ID);
            if (existing != null)
            {
                existing.Quantite += 1;
            }
            else
            {
                var line = new LigneFacture
                {
                    ProduitID = QuickAddProduit.ID,
                    Libelle = QuickAddProduit.Libelle,
                    Quantite = 1,
                    PrixApplique = QuickAddProduit.PrixUnitaire,
                    TauxTva = QuickAddProduit.TauxTva
                };
                FormLignes.Add(new LigneFactureViewModel(line, OnLineChanged));
            }
            RecalculateTotals();
        }

        [RelayCommand]
        private void AddEmptyLine()
        {
            var line = new LigneFacture
            {
                ProduitID = Produits.FirstOrDefault()?.ID ?? 0,
                Libelle = "Nouveau trajet / service",
                Quantite = 1,
                PrixApplique = 0,
                TauxTva = 0
            };
            FormLignes.Add(new LigneFactureViewModel(line, OnLineChanged));
            RecalculateTotals();
        }

        [RelayCommand]
        private void RemoveLine(LigneFactureViewModel line)
        {
            if (line == null) return;
            FormLignes.Remove(line);
            RecalculateTotals();
        }

        [RelayCommand]
        private void SaveInvoice()
        {
            if (FormClient == null)
            {
                MessageBox.Show("Veuillez sélectionner un client.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (string.IsNullOrWhiteSpace(Numero))
            {
                MessageBox.Show("Veuillez saisir un numéro de facture.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var f = _editingInvoiceId > 0 ? (_dbService.GetFactureById(_editingInvoiceId) ?? new Facture()) : new Facture();
            f.ID = _editingInvoiceId;
            f.Numero = Numero;
            f.Date = Date;
            f.ClientID = FormClient.ID;
            f.Statut = Statut;
            f.PeriodStart = PeriodStart;
            f.PeriodEnd = PeriodEnd;
            f.StudentName = string.Join("; ", SelectedStudents);

            f.Lignes = FormLignes.Select(l => l.GetModel()).ToList();

            try
            {
                _dbService.SaveFacture(f);
                _editingInvoiceId = f.ID;
                LoadInvoices();
                SelectedInvoice = Invoices.FirstOrDefault(x => x.ID == _editingInvoiceId);
                MessageBox.Show("Facture enregistrée avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de la sauvegarde : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void ExportPdf()
        {
            if (FormClient == null)
            {
                MessageBox.Show("Sélectionnez un client avant d'exporter en PDF.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Save first
            var f = _editingInvoiceId > 0 ? (_dbService.GetFactureById(_editingInvoiceId) ?? new Facture()) : new Facture();
            f.ID = _editingInvoiceId;
            f.Numero = Numero;
            f.Date = Date;
            f.ClientID = FormClient.ID;
            f.Statut = Statut;
            f.PeriodStart = PeriodStart;
            f.PeriodEnd = PeriodEnd;
            f.StudentName = string.Join("; ", SelectedStudents);
            f.Lignes = FormLignes.Select(l => l.GetModel()).ToList();
            f.Client = FormClient;

            try
            {
                _dbService.SaveFacture(f);
                _editingInvoiceId = f.ID;
                LoadInvoices();
                SelectedInvoice = Invoices.FirstOrDefault(x => x.ID == _editingInvoiceId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur d'enregistrement avant export : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Ask where to save PDF
            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"Facture_{Numero.Replace(" ", "_").Replace(".", "_")}",
                DefaultExt = ".pdf",
                Filter = "Documents PDF (*.pdf)|*.pdf"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var company = _dbService.GetCompanyInfo();
                    _pdfService.GenerateInvoicePdf(f, company, sfd.FileName);
                    MessageBox.Show("Le PDF a été généré avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Try to open it
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = sfd.FileName,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur d'écriture PDF : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        [RelayCommand]
        private void DeleteInvoice()
        {
            if (SelectedInvoice == null) return;
            
            var result = MessageBox.Show($"Êtes-vous sûr de vouloir supprimer la facture {SelectedInvoice.Numero} ?", 
                "Confirmation de suppression", MessageBoxButton.YesNo, MessageBoxImage.Question);
            
            if (result == MessageBoxResult.Yes)
            {
                _dbService.DeleteFacture(SelectedInvoice.ID);
                LoadInvoices();
                NewInvoice();
            }
        }

        [RelayCommand]
        private void AddStudent()
        {
            if (!string.IsNullOrWhiteSpace(NewStudentName))
            {
                string name = NewStudentName.Trim();
                if (!SelectedStudents.Contains(name))
                {
                    SelectedStudents.Add(name);
                }
                NewStudentName = string.Empty;
            }
        }

        [RelayCommand]
        private void RemoveStudent(string student)
        {
            if (student != null)
            {
                SelectedStudents.Remove(student);
            }
        }
    }

    // Wrap model to propagate property changes to totals recalculation
    public partial class LigneFactureViewModel : ObservableObject
    {
        private readonly LigneFacture _model;
        private readonly Action _onChanged;

        public int ProduitID => _model.ProduitID;
        public string Libelle
        {
            get => _model.Libelle;
            set
            {
                if (_model.Libelle != value)
                {
                    _model.Libelle = value;
                    OnPropertyChanged();
                }
            }
        }

        public double Quantite
        {
            get => _model.Quantite;
            set
            {
                if (_model.Quantite != value)
                {
                    _model.Quantite = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TotalLigne));
                    _onChanged();
                }
            }
        }

        public double PrixApplique
        {
            get => _model.PrixApplique;
            set
            {
                if (_model.PrixApplique != value)
                {
                    _model.PrixApplique = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(TotalLigne));
                    _onChanged();
                }
            }
        }

        public double TauxTva
        {
            get => _model.TauxTva;
            set
            {
                if (_model.TauxTva != value)
                {
                    _model.TauxTva = value;
                    OnPropertyChanged();
                    _onChanged();
                }
            }
        }

        public double TotalLigne => Quantite * PrixApplique;

        public LigneFactureViewModel(LigneFacture model, Action onChanged)
        {
            _model = model;
            _onChanged = onChanged;
        }

        public LigneFacture GetModel() => _model;
    }
}

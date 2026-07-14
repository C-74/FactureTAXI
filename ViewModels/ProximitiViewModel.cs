using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FactureTAXI.Models;
using FactureTAXI.Services;

namespace FactureTAXI.ViewModels
{
    public partial class ProximitiViewModel : ObservableObject
    {
        private readonly DbService _dbService;
        private readonly PdfService _pdfService;
        private int _editingSessionId = 0;

        // Session list
        public ObservableCollection<ProximitiSession> Sessions { get; } = new();
        [ObservableProperty] private ProximitiSession? _selectedSession;

        // Clients lookup for session
        public ObservableCollection<Client> Clients { get; } = new();
        [ObservableProperty] private Client? _sessionClient;

        // Current Session editing form
        [ObservableProperty] private string _sessionNom = string.Empty;
        [ObservableProperty] private string _sessionDateCreation = string.Empty;

        // Observable collection of courses for active session
        public ObservableCollection<ProximitiCourseViewModel> Courses { get; } = new();

        public ProximitiViewModel(DbService dbService, PdfService pdfService)
        {
            _dbService = dbService;
            _pdfService = pdfService;

            LoadSessions();
            LoadClients();
            NewSession();
        }

        public void LoadSessions()
        {
            Sessions.Clear();
            var list = _dbService.GetAllProximitiSessions();
            foreach (var s in list)
            {
                Sessions.Add(s);
            }
        }

        public void LoadClients()
        {
            Clients.Clear();
            foreach (var c in _dbService.GetAllClients())
            {
                Clients.Add(c);
            }
        }

        partial void OnSelectedSessionChanged(ProximitiSession? value)
        {
            if (value != null)
            {
                _editingSessionId = value.ID;
                SessionNom = value.Nom;
                SessionDateCreation = value.DateCreation;
                SessionClient = Clients.FirstOrDefault(c => c.ID == value.ClientID);

                Courses.Clear();
                foreach (var course in value.Courses)
                {
                    Courses.Add(new ProximitiCourseViewModel(course));
                }
            }
        }

        [RelayCommand]
        private void NewSession()
        {
            _editingSessionId = 0;
            SelectedSession = null;
            SessionNom = $"Courses Proximiti - {DateTime.Now:MMMM yyyy}";
            SessionDateCreation = DateTime.Now.ToString("dd/MM/yyyy");
            SessionClient = Clients.FirstOrDefault();
            Courses.Clear();
        }

        [RelayCommand]
        private void AddCourse()
        {
            int nextNum = Courses.Count > 0 ? Courses.Max(c => c.NumCourse) + 1 : 1;
            
            var course = new ProximitiCourse
            {
                NumCourse = nextNum,
                Date = DateTime.Now.ToString("dd/MM/yyyy"),
                Heure = DateTime.Now.ToString("HH:mm"),
                LieuDepart = string.Empty,
                LieuArrivee = string.Empty,
                PriseEnCharge = 0 // Default to NON
            };

            Courses.Add(new ProximitiCourseViewModel(course));
        }

        [RelayCommand]
        private void RemoveCourse(ProximitiCourseViewModel courseVm)
        {
            if (courseVm == null) return;
            Courses.Remove(courseVm);

            // Re-sequence numbers
            int index = 1;
            foreach (var c in Courses)
            {
                c.NumCourse = index++;
            }
        }

        [RelayCommand]
        private void SaveSession()
        {
            if (string.IsNullOrWhiteSpace(SessionNom))
            {
                MessageBox.Show("Veuillez saisir un nom pour le compteur de courses.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var s = _editingSessionId > 0 ? (_dbService.GetProximitiSessionById(_editingSessionId) ?? new ProximitiSession()) : new ProximitiSession();
            s.ID = _editingSessionId;
            s.Nom = SessionNom;
            s.DateCreation = SessionDateCreation;
            s.ClientID = SessionClient?.ID;
            s.Courses = Courses.Select(c => c.GetModel()).ToList();

            try
            {
                _dbService.SaveProximitiSession(s);
                _editingSessionId = s.ID;
                LoadSessions();
                SelectedSession = Sessions.FirstOrDefault(x => x.ID == _editingSessionId);
                MessageBox.Show("Fiche Proximiti enregistrée avec succès !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur de sauvegarde : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void ExportPdf()
        {
            // Save first
            var s = _editingSessionId > 0 ? (_dbService.GetProximitiSessionById(_editingSessionId) ?? new ProximitiSession()) : new ProximitiSession();
            s.ID = _editingSessionId;
            s.Nom = SessionNom;
            s.DateCreation = SessionDateCreation;
            s.ClientID = SessionClient?.ID;
            s.Courses = Courses.Select(c => c.GetModel()).ToList();
            s.Client = SessionClient;

            try
            {
                _dbService.SaveProximitiSession(s);
                _editingSessionId = s.ID;
                LoadSessions();
                SelectedSession = Sessions.FirstOrDefault(x => x.ID == _editingSessionId);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur de sauvegarde avant export : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var sfd = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"Proximiti_{SessionNom.Replace(" ", "_")}",
                DefaultExt = ".pdf",
                Filter = "Documents PDF (*.pdf)|*.pdf"
            };

            if (sfd.ShowDialog() == true)
            {
                try
                {
                    var company = _dbService.GetCompanyInfo();
                    _pdfService.GenerateProximitiPdf(s, company, sfd.FileName);
                    MessageBox.Show("Le document Proximiti PDF a été généré !", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
                    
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
        private void DeleteSession()
        {
            if (SelectedSession == null) return;

            var result = MessageBox.Show($"Supprimer la fiche '{SelectedSession.Nom}' ?", "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                _dbService.DeleteProximitiSession(SelectedSession.ID);
                LoadSessions();
                NewSession();
            }
        }
    }

    public partial class ProximitiCourseViewModel : ObservableObject
    {
        private readonly ProximitiCourse _model;

        public ProximitiCourseViewModel(ProximitiCourse model)
        {
            _model = model;
        }

        public int NumCourse
        {
            get => _model.NumCourse;
            set
            {
                if (_model.NumCourse != value)
                {
                    _model.NumCourse = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Date
        {
            get => _model.Date;
            set
            {
                if (_model.Date != value)
                {
                    _model.Date = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Heure
        {
            get => _model.Heure;
            set
            {
                if (_model.Heure != value)
                {
                    _model.Heure = value;
                    OnPropertyChanged();
                }
            }
        }

        public string LieuDepart
        {
            get => _model.LieuDepart;
            set
            {
                if (_model.LieuDepart != value)
                {
                    _model.LieuDepart = value;
                    OnPropertyChanged();
                }
            }
        }

        public string LieuArrivee
        {
            get => _model.LieuArrivee;
            set
            {
                if (_model.LieuArrivee != value)
                {
                    _model.LieuArrivee = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsPriseEnCharge
        {
            get => _model.IsPriseEnCharge;
            set
            {
                if (_model.IsPriseEnCharge != value)
                {
                    _model.IsPriseEnCharge = value;
                    OnPropertyChanged();
                }
            }
        }

        public ProximitiCourse GetModel() => _model;
    }
}

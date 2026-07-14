using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FactureTAXI.Services;

namespace FactureTAXI.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly DbService _dbService;
        private readonly PdfService _pdfService;

        [ObservableProperty] private object _currentViewModel;

        public InvoiceViewModel InvoiceVm { get; }
        public ProximitiViewModel ProximitiVm { get; }
        public SettingsViewModel SettingsVm { get; }

        public MainViewModel()
        {
            _dbService = new DbService();
            _pdfService = new PdfService();

            InvoiceVm = new InvoiceViewModel(_dbService, _pdfService);
            ProximitiVm = new ProximitiViewModel(_dbService, _pdfService);
            SettingsVm = new SettingsViewModel(_dbService);

            // Default to Invoice view
            _currentViewModel = InvoiceVm;
        }

        [RelayCommand]
        private void NavigateToInvoice()
        {
            // Reload database items to ensure lists match (e.g. if settings changed client profiles)
            InvoiceVm.LoadLookupData();
            InvoiceVm.LoadInvoices();
            CurrentViewModel = InvoiceVm;
        }

        [RelayCommand]
        private void NavigateToProximiti()
        {
            ProximitiVm.LoadClients();
            ProximitiVm.LoadSessions();
            CurrentViewModel = ProximitiVm;
        }

        [RelayCommand]
        private void NavigateToSettings()
        {
            CurrentViewModel = SettingsVm;
        }
    }
}

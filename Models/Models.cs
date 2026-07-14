using System;
using System.Collections.Generic;

namespace FactureTAXI.Models
{
    public class Client
    {
        public int ID { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Adresse { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Telephone { get; set; } = string.Empty;
        public string Siret { get; set; } = string.Empty;
        
        // Specific fields from the Excel sample
        public string CodeEngagement { get; set; } = string.Empty;
        public string CodeService { get; set; } = string.Empty;

        public override string ToString() => Nom;
    }

    public class Produit
    {
        public int ID { get; set; }
        public string Libelle { get; set; } = string.Empty;
        public double PrixUnitaire { get; set; }
        public double TauxTva { get; set; } // e.g. 20.0 for 20% or 0.0 if not applicable

        public override string ToString() => $"{Libelle} ({PrixUnitaire:F2} €)";
    }

    public class Facture
    {
        public int ID { get; set; }
        public string Numero { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public int ClientID { get; set; }
        public string Statut { get; set; } = "En attente"; // En attente, Payée
        
        // Invoice specific metadata for Schüler transport as shown in the Excel model
        public string PeriodStart { get; set; } = string.Empty; // e.g. "01/09/2025"
        public string PeriodEnd { get; set; } = string.Empty; // e.g. "30/09/2025"
        public string StudentName { get; set; } = string.Empty; // e.g. "HASNI Anewar"

        // Navigation properties (not mapped directly in database)
        public Client? Client { get; set; }
        public List<LigneFacture> Lignes { get; set; } = new();

        // Computed properties
        public double SousTotal
        {
            get
            {
                double total = 0;
                foreach (var line in Lignes)
                {
                    total += line.Quantite * line.PrixApplique;
                }
                return total;
            }
        }

        public double Tva
        {
            get
            {
                double totalTva = 0;
                foreach (var line in Lignes)
                {
                    totalTva += line.Quantite * line.PrixApplique * (line.TauxTva / 100.0);
                }
                return totalTva;
            }
        }

        public double Total => SousTotal + Tva;
    }

    public class LigneFacture
    {
        public int ID { get; set; }
        public int FactureID { get; set; }
        public int ProduitID { get; set; }
        public double Quantite { get; set; }
        public double PrixApplique { get; set; }

        // Loaded from Joined Product info
        public string Libelle { get; set; } = string.Empty;
        public double TauxTva { get; set; }

        public double TotalLigne => Quantite * PrixApplique;
    }

    public class ProximitiSession
    {
        public int ID { get; set; }
        public string Nom { get; set; } = string.Empty; // e.g. "Courses Juillet 2026"
        public string DateCreation { get; set; } = string.Empty;
        public int? ClientID { get; set; }

        // Navigation properties
        public Client? Client { get; set; }
        public List<ProximitiCourse> Courses { get; set; } = new();
    }

    public class ProximitiCourse
    {
        public int ID { get; set; }
        public int SessionID { get; set; }
        public int NumCourse { get; set; } // 1, 2, 3...
        public string Date { get; set; } = string.Empty; // e.g. "08/07/2026"
        public string Heure { get; set; } = string.Empty; // e.g. "07:30"
        public string LieuDepart { get; set; } = string.Empty;
        public string LieuArrivee { get; set; } = string.Empty;
        public int PriseEnCharge { get; set; } // 0 = NON, 1 = OUI

        public bool IsPriseEnCharge
        {
            get => PriseEnCharge == 1;
            set => PriseEnCharge = value ? 1 : 0;
        }
    }

    public class CompanyInfo
    {
        public string Nom { get; set; } = "TAXI de la colonne";
        public string Adresse { get; set; } = "94 Impasse du Veudey\n74130 Bonneville";
        public string Telephone { get; set; } = "+33(0)660337406";
        public string Email { get; set; } = "taxi.colonne@outlook.com";
        public string Siret { get; set; } = "94515063900017";
        public string Iban { get; set; } = "FR28 3000 2021 3600 0007 1127 E86";
        public string Bic { get; set; } = "CRLYFRPP";
        public string LogoPath { get; set; } = string.Empty;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using Dapper;
using FactureTAXI.Models;

namespace FactureTAXI.Services
{
    public class DbService
    {
        private static readonly string DbFileName = "FactureTAXI.db";
        private static readonly string ConnectionString = $"Data Source={DbFileName}";

        public DbService()
        {
            InitializeDatabase();
        }

        public SqliteConnection GetConnection()
        {
            return new SqliteConnection(ConnectionString);
        }

        private void InitializeDatabase()
        {
            bool dbExists = File.Exists(DbFileName);

            using var connection = GetConnection();
            connection.Open();

            // Create tables if they don't exist
            connection.Execute(@"
                CREATE TABLE IF NOT EXISTS Clients (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nom TEXT NOT NULL,
                    Adresse TEXT,
                    Email TEXT,
                    Telephone TEXT,
                    Siret TEXT,
                    CodeEngagement TEXT,
                    CodeService TEXT
                );

                CREATE TABLE IF NOT EXISTS Produits (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    Libelle TEXT NOT NULL,
                    PrixUnitaire REAL NOT NULL,
                    TauxTva REAL NOT NULL DEFAULT 0.0
                );

                CREATE TABLE IF NOT EXISTS Factures (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    Numero TEXT NOT NULL UNIQUE,
                    Date TEXT NOT NULL,
                    ClientID INTEGER NOT NULL,
                    Statut TEXT NOT NULL DEFAULT 'En attente',
                    PeriodStart TEXT,
                    PeriodEnd TEXT,
                    StudentName TEXT,
                    FOREIGN KEY (ClientID) REFERENCES Clients(ID) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS LignesFacture (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    FactureID INTEGER NOT NULL,
                    ProduitID INTEGER NOT NULL,
                    Quantite REAL NOT NULL,
                    PrixApplique REAL NOT NULL,
                    FOREIGN KEY (FactureID) REFERENCES Factures(ID) ON DELETE CASCADE,
                    FOREIGN KEY (ProduitID) REFERENCES Produits(ID) ON DELETE RESTRICT
                );

                CREATE TABLE IF NOT EXISTS ProximitiSessions (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nom TEXT NOT NULL,
                    DateCreation TEXT NOT NULL,
                    ClientID INTEGER,
                    FOREIGN KEY (ClientID) REFERENCES Clients(ID) ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS ProximitiCourses (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    SessionID INTEGER NOT NULL,
                    NumCourse INTEGER NOT NULL,
                    Date TEXT NOT NULL,
                    Heure TEXT NOT NULL,
                    LieuDepart TEXT,
                    LieuArrivee TEXT,
                    PriseEnCharge INTEGER NOT NULL DEFAULT 0,
                    FOREIGN KEY (SessionID) REFERENCES ProximitiSessions(ID) ON DELETE CASCADE
                );

                CREATE TABLE IF NOT EXISTS Settings (
                    Key TEXT PRIMARY KEY,
                    Value TEXT
                );
            ");

            // Seed settings if empty
            var settingsCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Settings");
            if (settingsCount == 0)
            {
                SeedDefaultSettings(connection);
            }

            // Seed clients & products if empty
            var clientsCount = connection.ExecuteScalar<int>("SELECT COUNT(*) FROM Clients");
            if (clientsCount == 0)
            {
                SeedDefaultData(connection);
            }
        }

        private void SeedDefaultSettings(SqliteConnection connection)
        {
            var defaults = new Dictionary<string, string>
            {
                { "Nom", "MON ENTREPRISE TAXI" },
                { "Adresse", "123 Rue de l'Exemple\n75000 Paris" },
                { "Telephone", "+33(0)102030405" },
                { "Email", "contact@mon-entreprise-taxi.fr" },
                { "Siret", "12345678901234" },
                { "Iban", "FR76 3000 2000 0000 0000 0000 000" },
                { "Bic", "XXXXFR22XXX" },
                { "LogoPath", "" }
            };

            foreach (var kvp in defaults)
            {
                connection.Execute("INSERT INTO Settings (Key, Value) VALUES (@Key, @Value)", new { Key = kvp.Key, Value = kvp.Value });
            }
        }

        private void SeedDefaultData(SqliteConnection connection)
        {
            // Seed default generic products for catalog
            connection.Execute(@"
                INSERT INTO Produits (Libelle, PrixUnitaire, TauxTva) VALUES ('Trajet Matin (<=10KM)', 35.0, 0.0);
                INSERT INTO Produits (Libelle, PrixUnitaire, TauxTva) VALUES ('Trajet Soir (<=10KM)', 35.0, 0.0);
                INSERT INTO Produits (Libelle, PrixUnitaire, TauxTva) VALUES ('Prise en charge Course Standard', 2.5, 10.0);
                INSERT INTO Produits (Libelle, PrixUnitaire, TauxTva) VALUES ('Course KM de jour', 1.8, 10.0);
            ");
        }

        #region Settings Operations
        public CompanyInfo GetCompanyInfo()
        {
            using var connection = GetConnection();
            var settings = connection.Query<(string Key, string Value)>("SELECT Key, Value FROM Settings").ToDictionary(x => x.Key, x => x.Value);

            var info = new CompanyInfo();
            if (settings.TryGetValue("Nom", out var nom)) info.Nom = nom;
            if (settings.TryGetValue("Adresse", out var adresse)) info.Adresse = adresse;
            if (settings.TryGetValue("Telephone", out var tel)) info.Telephone = tel;
            if (settings.TryGetValue("Email", out var email)) info.Email = email;
            if (settings.TryGetValue("Siret", out var siret)) info.Siret = siret;
            if (settings.TryGetValue("Iban", out var iban)) info.Iban = iban;
            if (settings.TryGetValue("Bic", out var bic)) info.Bic = bic;
            if (settings.TryGetValue("LogoPath", out var logo)) info.LogoPath = logo;

            return info;
        }

        public void SaveCompanyInfo(CompanyInfo info)
        {
            using var connection = GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                var queries = new[]
                {
                    ("Nom", info.Nom),
                    ("Adresse", info.Adresse),
                    ("Telephone", info.Telephone),
                    ("Email", info.Email),
                    ("Siret", info.Siret),
                    ("Iban", info.Iban),
                    ("Bic", info.Bic),
                    ("LogoPath", info.LogoPath)
                };

                foreach (var (key, value) in queries)
                {
                    connection.Execute(@"
                        INSERT INTO Settings (Key, Value) VALUES (@Key, @Value)
                        ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value", 
                        new { Key = key, Value = value }, 
                        transaction);
                }
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
        #endregion

        #region Clients Operations
        public List<Client> GetAllClients()
        {
            using var connection = GetConnection();
            return connection.Query<Client>("SELECT * FROM Clients ORDER BY Nom").ToList();
        }

        public Client? GetClientById(int id)
        {
            using var connection = GetConnection();
            return connection.QuerySingleOrDefault<Client>("SELECT * FROM Clients WHERE ID = @ID", new { ID = id });
        }

        public void SaveClient(Client client)
        {
            using var connection = GetConnection();
            if (client.ID == 0)
            {
                client.ID = connection.QuerySingle<int>(@"
                    INSERT INTO Clients (Nom, Adresse, Email, Telephone, Siret, CodeEngagement, CodeService)
                    VALUES (@Nom, @Adresse, @Email, @Telephone, @Siret, @CodeEngagement, @CodeService);
                    SELECT last_insert_rowid();", client);
            }
            else
            {
                connection.Execute(@"
                    UPDATE Clients 
                    SET Nom = @Nom, Adresse = @Adresse, Email = @Email, Telephone = @Telephone, 
                        Siret = @Siret, CodeEngagement = @CodeEngagement, CodeService = @CodeService
                    WHERE ID = @ID", client);
            }
        }

        public void DeleteClient(int id)
        {
            using var connection = GetConnection();
            connection.Execute("DELETE FROM Clients WHERE ID = @ID", new { ID = id });
        }
        #endregion

        #region Produits Operations
        public List<Produit> GetAllProduits()
        {
            using var connection = GetConnection();
            return connection.Query<Produit>("SELECT * FROM Produits ORDER BY Libelle").ToList();
        }

        public void SaveProduit(Produit produit)
        {
            using var connection = GetConnection();
            if (produit.ID == 0)
            {
                produit.ID = connection.QuerySingle<int>(@"
                    INSERT INTO Produits (Libelle, PrixUnitaire, TauxTva)
                    VALUES (@Libelle, @PrixUnitaire, @TauxTva);
                    SELECT last_insert_rowid();", produit);
            }
            else
            {
                connection.Execute(@"
                    UPDATE Produits 
                    SET Libelle = @Libelle, PrixUnitaire = @PrixUnitaire, TauxTva = @TauxTva
                    WHERE ID = @ID", produit);
            }
        }

        public void DeleteProduit(int id)
        {
            using var connection = GetConnection();
            connection.Execute("DELETE FROM Produits WHERE ID = @ID", new { ID = id });
        }
        #endregion

        #region Factures Operations
        public List<Facture> GetAllFactures()
        {
            using var connection = GetConnection();
            var factures = connection.Query<Facture>(@"
                SELECT f.*, c.*
                FROM Factures f
                JOIN Clients c ON f.ClientID = c.ID
                ORDER BY f.Date DESC, f.Numero DESC").ToList();

            // Dapper doesn't automatically map objects, but we can do a quick manual map or fetch details
            var clients = GetAllClients().ToDictionary(x => x.ID);
            foreach (var f in factures)
            {
                if (clients.TryGetValue(f.ClientID, out var client))
                {
                    f.Client = client;
                }
                f.Lignes = GetLignesForFacture(f.ID);
            }

            return factures;
        }

        public Facture? GetFactureById(int id)
        {
            using var connection = GetConnection();
            var facture = connection.QuerySingleOrDefault<Facture>("SELECT * FROM Factures WHERE ID = @ID", new { ID = id });
            if (facture != null)
            {
                facture.Client = GetClientById(facture.ClientID);
                facture.Lignes = GetLignesForFacture(facture.ID);
            }
            return facture;
        }

        public List<LigneFacture> GetLignesForFacture(int factureId)
        {
            using var connection = GetConnection();
            return connection.Query<LigneFacture>(@"
                SELECT l.*, p.Libelle, p.TauxTva
                FROM LignesFacture l
                JOIN Produits p ON l.ProduitID = p.ID
                WHERE l.FactureID = @FactureID", new { FactureID = factureId }).ToList();
        }

        public void SaveFacture(Facture facture)
        {
            using var connection = GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                if (facture.ID == 0)
                {
                    facture.ID = connection.QuerySingle<int>(@"
                        INSERT INTO Factures (Numero, Date, ClientID, Statut, PeriodStart, PeriodEnd, StudentName)
                        VALUES (@Numero, @Date, @ClientID, @Statut, @PeriodStart, @PeriodEnd, @StudentName);
                        SELECT last_insert_rowid();", facture, transaction);
                }
                else
                {
                    connection.Execute(@"
                        UPDATE Factures 
                        SET Numero = @Numero, Date = @Date, ClientID = @ClientID, Statut = @Statut,
                            PeriodStart = @PeriodStart, PeriodEnd = @PeriodEnd, StudentName = @StudentName
                        WHERE ID = @ID", facture, transaction);

                    // Delete existing lines to re-insert
                    connection.Execute("DELETE FROM LignesFacture WHERE FactureID = @FactureID", new { FactureID = facture.ID }, transaction);
                }

                foreach (var line in facture.Lignes)
                {
                    line.FactureID = facture.ID;
                    connection.Execute(@"
                        INSERT INTO LignesFacture (FactureID, ProduitID, Quantite, PrixApplique)
                        VALUES (@FactureID, @ProduitID, @Quantite, @PrixApplique)", line, transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void DeleteFacture(int id)
        {
            using var connection = GetConnection();
            connection.Execute("DELETE FROM Factures WHERE ID = @ID", new { ID = id });
        }

        public string SuggestNextInvoiceNumber()
        {
            string yearSuffix = DateTime.Now.ToString("yy");
            using var connection = GetConnection();
            var numbers = connection.Query<string>("SELECT Numero FROM Factures");
            int maxSeq = 0;
            string prefix = yearSuffix + "-";
            
            foreach (var num in numbers)
            {
                if (num != null && num.StartsWith(prefix) && num.Length > prefix.Length)
                {
                    string seqPart = num.Substring(prefix.Length);
                    if (int.TryParse(seqPart, out int seq))
                    {
                        if (seq > maxSeq) maxSeq = seq;
                    }
                }
            }
            
            return $"{yearSuffix}-{(maxSeq + 1):D4}";
        }
        #endregion

        #region Proximiti Operations
        public List<ProximitiSession> GetAllProximitiSessions()
        {
            using var connection = GetConnection();
            var sessions = connection.Query<ProximitiSession>(@"
                SELECT * FROM ProximitiSessions ORDER BY DateCreation DESC, ID DESC").ToList();

            var clients = GetAllClients().ToDictionary(x => x.ID);
            foreach (var s in sessions)
            {
                if (s.ClientID.HasValue && clients.TryGetValue(s.ClientID.Value, out var client))
                {
                    s.Client = client;
                }
                s.Courses = GetCoursesForSession(s.ID);
            }
            return sessions;
        }

        public ProximitiSession? GetProximitiSessionById(int id)
        {
            using var connection = GetConnection();
            var session = connection.QuerySingleOrDefault<ProximitiSession>("SELECT * FROM ProximitiSessions WHERE ID = @ID", new { ID = id });
            if (session != null)
            {
                if (session.ClientID.HasValue)
                {
                    session.Client = GetClientById(session.ClientID.Value);
                }
                session.Courses = GetCoursesForSession(session.ID);
            }
            return session;
        }

        public List<ProximitiCourse> GetCoursesForSession(int sessionId)
        {
            using var connection = GetConnection();
            return connection.Query<ProximitiCourse>(@"
                SELECT * FROM ProximitiCourses 
                WHERE SessionID = @SessionID 
                ORDER BY NumCourse ASC", new { SessionID = sessionId }).ToList();
        }

        public void SaveProximitiSession(ProximitiSession session)
        {
            using var connection = GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            try
            {
                if (session.ID == 0)
                {
                    session.ID = connection.QuerySingle<int>(@"
                        INSERT INTO ProximitiSessions (Nom, DateCreation, ClientID)
                        VALUES (@Nom, @DateCreation, @ClientID);
                        SELECT last_insert_rowid();", session, transaction);
                }
                else
                {
                    connection.Execute(@"
                        UPDATE ProximitiSessions 
                        SET Nom = @Nom, DateCreation = @DateCreation, ClientID = @ClientID
                        WHERE ID = @ID", session, transaction);

                    connection.Execute("DELETE FROM ProximitiCourses WHERE SessionID = @SessionID", new { SessionID = session.ID }, transaction);
                }

                foreach (var course in session.Courses)
                {
                    course.SessionID = session.ID;
                    connection.Execute(@"
                        INSERT INTO ProximitiCourses (SessionID, NumCourse, Date, Heure, LieuDepart, LieuArrivee, PriseEnCharge)
                        VALUES (@SessionID, @NumCourse, @Date, @Heure, @LieuDepart, @LieuArrivee, @PriseEnCharge)", course, transaction);
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public void DeleteProximitiSession(int id)
        {
            using var connection = GetConnection();
            connection.Execute("DELETE FROM ProximitiSessions WHERE ID = @ID", new { ID = id });
        }
        #endregion
    }
}

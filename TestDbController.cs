using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Models;
using System.Data.Common;
using System.Diagnostics;

namespace PatientHospitalTracking.Controllers
{
    public class TestDbController : Controller
    {
        private readonly DatabaseContext _context;

        public TestDbController(DatabaseContext context)
        {
            _context = context;
        }

        // GET: /TestDb
        public async Task<IActionResult> Index()
        {
            var html = "<div class='container mt-4'><h1>🔧 Test Base de Données</h1>";

            try
            {
                // 1. Test connexion
                html += "<h3>1. Test de connexion MySQL</h3>";
                var canConnect = await _context.Database.CanConnectAsync();

                if (canConnect)
                {
                    html += @"<div class='alert alert-success'>
                                <h5>✅ Connexion réussie !</h5>
                                <p>La connexion à la base MySQL fonctionne correctement.</p>
                              </div>";

                    // 2. Créer les tables si nécessaire
                    html += "<h3>2. Vérification des tables</h3>";
                    await CreateTablesIfNotExist();
                    html += @"<div class='alert alert-info'>
                                <p>Tables créées/vérifiées avec succès.</p>
                              </div>";

                    // 3. Ajouter un patient de test
                    html += "<h3>3. Test CRUD (Create)</h3>";
                    var testPatient = new Patient
                    {
                        Nom = "Test",
                        Prenom = "Database",
                        Telephone = "0123456789",
                        Sexe = "M",
                        Adresse = "Adresse de test"
                    };

                    _context.Patients.Add(testPatient);
                    await _context.SaveChangesAsync();

                    html += $@"<div class='alert alert-success'>
                                <p>✅ Patient ajouté avec succès !</p>
                                <p><strong>ID:</strong> {testPatient.IdPatient}</p>
                                <p><strong>Nom complet:</strong> {testPatient.NomComplet}</p>
                               </div>";

                    // 4. Lire les données
                    html += "<h3>4. Test CRUD (Read)</h3>";
                    var patientCount = await _context.Patients.CountAsync();
                    html += $@"<div class='alert alert-info'>
                                <p>Nombre total de patients dans la base : <strong>{patientCount}</strong></p>
                               </div>";

                    // 5. Afficher tous les patients
                    if (patientCount > 0)
                    {
                        var patients = await _context.Patients.ToListAsync();
                        html += @"<h5>Liste des patients :</h5>
                                  <table class='table table-striped'>
                                  <thead>
                                    <tr>
                                        <th>ID</th>
                                        <th>Nom</th>
                                        <th>Prénom</th>
                                        <th>Téléphone</th>
                                        <th>Sexe</th>
                                    </tr>
                                  </thead>
                                  <tbody>";

                        foreach (var p in patients)
                        {
                            html += $@"<tr>
                                        <td>{p.IdPatient}</td>
                                        <td>{p.Nom}</td>
                                        <td>{p.Prenom}</td>
                                        <td>{p.Telephone}</td>
                                        <td>{p.Sexe}</td>
                                       </tr>";
                        }

                        html += "</tbody></table>";
                    }

                    // 6. Test utilisateur
                    html += "<h3>5. Test utilisateur admin</h3>";
                    var adminExists = await _context.Utilisateurs.AnyAsync(u => u.Login == "lele");

                    if (!adminExists)
                    {
                        var adminUser = new Utilisateur
                        {
                            Login = "lele",
                            MotDePasse = "lele123",
                            Nom = "Administrateur",
                            Role = "admin"
                        };

                        _context.Utilisateurs.Add(adminUser);
                        await _context.SaveChangesAsync();

                        html += $@"<div class='alert alert-success'>
                                    <p>✅ Utilisateur admin créé !</p>
                                    <p><strong>Login:</strong> lele</p>
                                    <p><strong>Mot de passe:</strong> lele123</p>
                                   </div>";
                    }
                    else
                    {
                        html += @"<div class='alert alert-info'>
                                    <p>✅ Utilisateur admin existe déjà.</p>
                                   </div>";
                    }

                    // 7. Afficher toutes les tables
                    html += "<h3>6. Structure de la base</h3>";
                    html += await GetDatabaseStructure();

                }
                else
                {
                    html += @"<div class='alert alert-danger'>
                                <h5>❌ Connexion échouée</h5>
                                <p>Impossible de se connecter à la base MySQL.</p>
                                <p><strong>Vérifiez :</strong></p>
                                <ul>
                                    <li>XAMPP/WAMP est démarré</li>
                                    <li>MySQL est en cours d'exécution</li>
                                    <li>La base 'hospitalisation' existe</li>
                                    <li>Les identifiants dans appsettings.json sont corrects</li>
                                </ul>
                              </div>";
                }
            }
            catch (Exception ex)
            {
                html += $@"<div class='alert alert-danger'>
                            <h5>❌ Erreur lors du test</h5>
                            <p><strong>Message :</strong> {ex.Message}</p>
                            <p><strong>Type :</strong> {ex.GetType().Name}</p>
                           </div>";

                // Afficher plus de détails pour le débogage
                html += $@"<details>
                            <summary>Détails techniques</summary>
                            <pre>{ex.StackTrace}</pre>
                           </details>";
            }

            html += @"<hr>
                      <div class='mt-3'>
                        <h4>🔗 Liens utiles :</h4>
                        <div class='btn-group' role='group'>
                            <a href='/Patient/Create' class='btn btn-success'>Créer un patient</a>
                            <a href='/Patient' class='btn btn-primary'>Liste patients</a>
                            <a href='/' class='btn btn-secondary'>Accueil</a>
                            <a href='/TestDb/FullTest' class='btn btn-info'>Test complet</a>
                        </div>
                      </div>";

            html += "</div>";
            return Content(html, "text/html");
        }

        // GET: /TestDb/FullTest
        public async Task<IActionResult> FullTest()
        {
            var html = "<div class='container mt-4'><h1>🔍 Test Complet Base de Données</h1>";

            try
            {
                // 1. Test de connexion
                html += "<h3>📡 1. Test de connexion</h3>";
                var canConnect = await _context.Database.CanConnectAsync();

                html += canConnect
                    ? @"<div class='alert alert-success'><p>✅ Connexion MySQL établie avec succès</p></div>"
                    : @"<div class='alert alert-danger'><p>❌ Échec de la connexion MySQL</p></div>";

                if (!canConnect)
                {
                    html += "</div>";
                    return Content(html, "text/html");
                }

                // 2. Créer toutes les tables
                html += "<h3>🗄️ 2. Création des tables</h3>";
                await CreateAllTables();
                html += @"<div class='alert alert-success'><p>✅ Toutes les tables sont prêtes</p></div>";

                // 3. Ajouter des données de test si nécessaire
                html += "<h3>📝 3. Données de test</h3>";
                await AddTestData();
                html += @"<div class='alert alert-success'><p>✅ Données de test vérifiées/ajoutées</p></div>";

                // 4. Afficher le contenu de toutes les tables
                html += "<h3>👁️ 4. Contenu des tables</h3>";

                using (var connection = _context.Database.GetDbConnection())
                {
                    await connection.OpenAsync();

                    // Liste des tables
                    var command = connection.CreateCommand();
                    command.CommandText = "SHOW TABLES";

                    var tables = new List<string>();
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            tables.Add(reader.GetString(0));
                        }
                    }

                    html += $@"<div class='alert alert-info'>
                                <p>Nombre de tables trouvées : <strong>{tables.Count}</strong></p>
                               </div>";

                    // Pour chaque table, afficher le contenu
                    foreach (var table in tables)
                    {
                        html += $"<h5>Table : <code>{table}</code></h5>";

                        command.CommandText = $"SELECT COUNT(*) FROM `{table}`";
                        var count = await command.ExecuteScalarAsync();

                        if (Convert.ToInt32(count) > 0)
                        {
                            command.CommandText = $"SELECT * FROM `{table}` LIMIT 5";

                            using (var reader = await command.ExecuteReaderAsync())
                            {
                                // En-tête
                                html += "<table class='table table-sm table-bordered'>";
                                html += "<thead><tr>";

                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    html += $"<th>{reader.GetName(i)}</th>";
                                }

                                html += "</tr></thead><tbody>";

                                // Données
                                while (await reader.ReadAsync())
                                {
                                    html += "<tr>";
                                    for (int i = 0; i < reader.FieldCount; i++)
                                    {
                                        var value = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString();
                                        html += $"<td>{value}</td>";
                                    }
                                    html += "</tr>";
                                }

                                html += "</tbody></table>";
                            }
                        }
                        else
                        {
                            html += @"<div class='alert alert-warning'>
                                        <p>Aucune donnée dans cette table</p>
                                      </div>";
                        }

                        html += "<hr>";
                    }

                    await connection.CloseAsync();
                }

                // 5. Test des opérations CRUD
                html += "<h3>⚙️ 5. Test des opérations CRUD</h3>";

                // CREATE
                var newPatient = new Patient
                {
                    Nom = "Test",
                    Prenom = "CRUD",
                    Telephone = "0999999999",
                    Sexe = "F"
                };

                _context.Patients.Add(newPatient);
                await _context.SaveChangesAsync();
                html += $@"<div class='alert alert-success'>
                            <p>✅ CREATE : Patient ajouté (ID: {newPatient.IdPatient})</p>
                           </div>";

                // READ
                var lastPatient = await _context.Patients
                    .OrderByDescending(p => p.IdPatient)
                    .FirstOrDefaultAsync();

                html += $@"<div class='alert alert-info'>
                            <p>✅ READ : Dernier patient lu (ID: {lastPatient?.IdPatient})</p>
                           </div>";

                // UPDATE
                if (lastPatient != null)
                {
                    lastPatient.Telephone = "0888888888";
                    await _context.SaveChangesAsync();
                    html += @"<div class='alert alert-success'><p>✅ UPDATE : Patient modifié</p></div>";
                }

                // COUNT
                var totalPatients = await _context.Patients.CountAsync();
                html += $@"<div class='alert alert-info'>
                            <p>✅ COUNT : {totalPatients} patient(s) au total</p>
                           </div>";

                // 6. Résumé
                html += @"<h3>🎯 6. Résumé</h3>
                          <div class='alert alert-success'>
                            <h5>✅ Tests réussis !</h5>
                            <p>La base de données est correctement configurée et fonctionnelle.</p>
                            <p>L'application peut maintenant :</p>
                            <ul>
                                <li>Se connecter à MySQL</li>
                                <li>Créer et lire les tables</li>
                                <li>Exécuter les opérations CRUD</li>
                                <li>Gérer les données des patients</li>
                            </ul>
                          </div>";

            }
            catch (Exception ex)
            {
                html += $@"<div class='alert alert-danger'>
                            <h5>❌ Erreur pendant le test</h5>
                            <p>{ex.Message}</p>
                           </div>";

                html += $@"<details>
                            <summary>Détails de l'erreur</summary>
                            <pre>{ex.StackTrace}</pre>
                           </details>";
            }

            html += @"<hr>
                      <div class='mt-3 text-center'>
                        <a href='/Patient/Create' class='btn btn-lg btn-success'>🎯 Commencer à utiliser l'application</a>
                        <br><br>
                        <a href='/' class='btn btn-secondary'>Retour à l'accueil</a>
                      </div>";

            html += "</div>";
            return Content(html, "text/html");
        }

        // GET: /TestDb/CheckTables
        public async Task<IActionResult> CheckTables()
        {
            var html = "<div class='container mt-4'><h1>📊 Structure des tables</h1>";

            try
            {
                using (var connection = _context.Database.GetDbConnection())
                {
                    await connection.OpenAsync();

                    var command = connection.CreateCommand();
                    command.CommandText = "SHOW TABLES";

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        html += "<ul>";
                        while (await reader.ReadAsync())
                        {
                            var tableName = reader.GetString(0);
                            html += $"<li><strong>{tableName}</strong>";

                            // Afficher la structure de chaque table
                            var descCommand = connection.CreateCommand();
                            descCommand.CommandText = $"DESCRIBE `{tableName}`";

                            using (var descReader = await descCommand.ExecuteReaderAsync())
                            {
                                html += "<table class='table table-sm ml-4'>";
                                while (await descReader.ReadAsync())
                                {
                                    html += "<tr>";
                                    html += $"<td>{descReader["Field"]}</td>";
                                    html += $"<td>{descReader["Type"]}</td>";
                                    html += $"<td>{descReader["Null"]}</td>";
                                    html += $"<td>{descReader["Key"]}</td>";
                                    html += $"<td>{descReader["Default"]}</td>";
                                    html += $"<td>{descReader["Extra"]}</td>";
                                    html += "</tr>";
                                }
                                html += "</table>";
                            }

                            html += "</li><hr>";
                        }
                        html += "</ul>";
                    }

                    await connection.CloseAsync();
                }

                html += @"<div class='alert alert-info'>
                            <p>Si vous ne voyez pas les tables patient, utilisateur, etc., cliquez sur <a href='/TestDb/FullTest'>Test Complet</a> pour les créer.</p>
                          </div>";

            }
            catch (Exception ex)
            {
                html += $@"<div class='alert alert-danger'>
                            <p>Erreur : {ex.Message}</p>
                           </div>";
            }

            html += @"<div class='mt-3'>
                        <a href='/TestDb/FullTest' class='btn btn-primary'>Créer les tables</a>
                        <a href='/' class='btn btn-secondary'>Accueil</a>
                      </div>";

            html += "</div>";
            return Content(html, "text/html");
        }

        // GET: /TestDb/Clean
        public async Task<IActionResult> Clean()
        {
            var html = "<div class='container mt-4'><h1>🧹 Nettoyage de test</h1>";

            try
            {
                // Supprimer seulement les données de test
                await _context.Database.ExecuteSqlRawAsync("DELETE FROM patient WHERE nom LIKE '%Test%' OR nom LIKE '%CRUD%'");

                html += @"<div class='alert alert-success'>
                            <p>✅ Données de test nettoyées</p>
                            <p>Les patients avec 'Test' ou 'CRUD' dans le nom ont été supprimés.</p>
                          </div>";

                // Vérifier
                var remaining = await _context.Patients.CountAsync();
                html += $@"<div class='alert alert-info'>
                            <p>Patients restants : {remaining}</p>
                          </div>";

            }
            catch (Exception ex)
            {
                html += $@"<div class='alert alert-danger'>
                            <p>Erreur : {ex.Message}</p>
                           </div>";
            }

            html += @"<div class='mt-3'>
                        <a href='/TestDb' class='btn btn-primary'>Retour au test</a>
                        <a href='/' class='btn btn-secondary'>Accueil</a>
                      </div>";

            html += "</div>";
            return Content(html, "text/html");
        }

        // Méthodes auxiliaires privées
        private async Task CreateTablesIfNotExist()
        {
            var sql = @"
                CREATE TABLE IF NOT EXISTS patient (
                    idPatient INT PRIMARY KEY AUTO_INCREMENT,
                    nom VARCHAR(100),
                    prenom VARCHAR(100),
                    dateNaissance DATE,
                    sexe ENUM('M', 'F'),
                    telephone VARCHAR(20),
                    adresse VARCHAR(200)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                CREATE TABLE IF NOT EXISTS utilisateur (
                    idUtilisateur INT PRIMARY KEY AUTO_INCREMENT,
                    nom VARCHAR(100),
                    login VARCHAR(50) NOT NULL UNIQUE,
                    motDePasse VARCHAR(255) NOT NULL,
                    role VARCHAR(50)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
            ";

            await _context.Database.ExecuteSqlRawAsync(sql);
        }

        private async Task CreateAllTables()
        {
            var sql = @"
                -- Table patient
                CREATE TABLE IF NOT EXISTS patient (
                    idPatient INT PRIMARY KEY AUTO_INCREMENT,
                    nom VARCHAR(100),
                    prenom VARCHAR(100),
                    dateNaissance DATE,
                    sexe ENUM('M', 'F'),
                    telephone VARCHAR(20),
                    adresse VARCHAR(200)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table utilisateur
                CREATE TABLE IF NOT EXISTS utilisateur (
                    idUtilisateur INT PRIMARY KEY AUTO_INCREMENT,
                    nom VARCHAR(100),
                    login VARCHAR(50) NOT NULL UNIQUE,
                    motDePasse VARCHAR(255) NOT NULL,
                    role VARCHAR(50)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table service
                CREATE TABLE IF NOT EXISTS service (
                    idService INT PRIMARY KEY AUTO_INCREMENT,
                    nom VARCHAR(100),
                    description VARCHAR(255)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table admission
                CREATE TABLE IF NOT EXISTS admission (
                    idAdmission INT PRIMARY KEY AUTO_INCREMENT,
                    dateAdmission DATETIME DEFAULT CURRENT_TIMESTAMP,
                    motif VARCHAR(255),
                    etatAdmission ENUM('en_cours', 'transfere', 'sorti', 'decede') DEFAULT 'en_cours',
                    idPatient INT,
                    idLit INT,
                    idService INT,
                    FOREIGN KEY (idPatient) REFERENCES patient(idPatient),
                    FOREIGN KEY (idService) REFERENCES service(idService)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table chambre
                CREATE TABLE IF NOT EXISTS chambre (
                    idChambre INT PRIMARY KEY AUTO_INCREMENT,
                    numero VARCHAR(20),
                    typeChambre VARCHAR(50),
                    capacite INT,
                    idService INT,
                    FOREIGN KEY (idService) REFERENCES service(idService)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table lit
                CREATE TABLE IF NOT EXISTS lit (
                    idLit INT PRIMARY KEY AUTO_INCREMENT,
                    codeLit VARCHAR(20),
                    etatLit ENUM('libre', 'occupe', 'reserve') DEFAULT 'libre',
                    idChambre INT,
                    FOREIGN KEY (idChambre) REFERENCES chambre(idChambre)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table prescription
                CREATE TABLE IF NOT EXISTS prescription (
                    idPrescription INT PRIMARY KEY AUTO_INCREMENT,
                    medicament VARCHAR(100),
                    dosage VARCHAR(50),
                    frequence VARCHAR(50),
                    duree VARCHAR(50),
                    datePrescription DATETIME DEFAULT CURRENT_TIMESTAMP,
                    idAdmission INT,
                    idMedecin INT,
                    FOREIGN KEY (idAdmission) REFERENCES admission(idAdmission)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

                -- Table sortie
                CREATE TABLE IF NOT EXISTS sortie (
                    idSortie INT PRIMARY KEY AUTO_INCREMENT,
                    dateSortie DATETIME DEFAULT CURRENT_TIMESTAMP,
                    typeSortie ENUM('normale', 'transfert_externe', 'deces') DEFAULT 'normale',
                    details VARCHAR(255),
                    idAdmission INT,
                    FOREIGN KEY (idAdmission) REFERENCES admission(idAdmission)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;
            ";

            await _context.Database.ExecuteSqlRawAsync(sql);
        }

        private async Task AddTestData()
        {
            // Vérifier si des données existent déjà
            var hasUsers = await _context.Utilisateurs.AnyAsync();
            var hasServices = await _context.Services.AnyAsync();

            if (!hasUsers)
            {
                // Ajouter utilisateur admin
                await _context.Database.ExecuteSqlRawAsync(@"
                    INSERT IGNORE INTO utilisateur (nom, login, motDePasse, role) 
                    VALUES ('Administrateur', 'lele', 'lele123', 'admin');
                    
                    INSERT IGNORE INTO utilisateur (nom, login, motDePasse, role) 
                    VALUES ('Dr. Dupont', 'medecin', 'med123', 'medecin');
                    
                    INSERT IGNORE INTO utilisateur (nom, login, motDePasse, role) 
                    VALUES ('Infirmier Martin', 'infirmier', 'inf123', 'infirmier');
                ");
            }

            if (!hasServices)
            {
                // Ajouter services
                await _context.Database.ExecuteSqlRawAsync(@"
                    INSERT IGNORE INTO service (nom, description) VALUES 
                    ('Urgences', 'Service des urgences'),
                    ('Chirurgie', 'Service de chirurgie générale'),
                    ('Pédiatrie', 'Service de pédiatrie'),
                    ('Cardiologie', 'Service de cardiologie');
                ");
            }

            // Ajouter quelques patients si moins de 3
            var patientCount = await _context.Patients.CountAsync();
            if (patientCount < 3)
            {
                await _context.Database.ExecuteSqlRawAsync(@"
                    INSERT IGNORE INTO patient (nom, prenom, telephone, sexe, adresse) VALUES 
                    ('Dupont', 'Jean', '0123456789', 'M', '123 Rue de Paris'),
                    ('Martin', 'Marie', '0987654321', 'F', '456 Avenue Lyon'),
                    ('Durand', 'Pierre', '0654321987', 'M', '789 Boulevard Marseille');
                ");
            }
        }

        private async Task<string> GetDatabaseStructure()
        {
            var html = "";

            using (var connection = _context.Database.GetDbConnection())
            {
                await connection.OpenAsync();

                var command = connection.CreateCommand();
                command.CommandText = "SHOW TABLES";

                using (var reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        var tableName = reader.GetString(0);
                        html += $@"<div class='card mb-3'>
                                    <div class='card-header'>
                                        <strong>Table: {tableName}</strong>
                                    </div>
                                    <div class='card-body'>";

                        // Compter les lignes
                        var countCommand = connection.CreateCommand();
                        countCommand.CommandText = $"SELECT COUNT(*) FROM `{tableName}`";
                        var count = await countCommand.ExecuteScalarAsync();

                        html += $@"<p>Nombre d'enregistrements : <span class='badge bg-info'>{count}</span></p>";

                        // Afficher les premières lignes
                        if (Convert.ToInt32(count) > 0)
                        {
                            var dataCommand = connection.CreateCommand();
                            dataCommand.CommandText = $"SELECT * FROM `{tableName}` LIMIT 3";

                            using (var dataReader = await dataCommand.ExecuteReaderAsync())
                            {
                                html += "<table class='table table-sm'>";
                                html += "<thead><tr>";

                                for (int i = 0; i < dataReader.FieldCount; i++)
                                {
                                    html += $"<th>{dataReader.GetName(i)}</th>";
                                }

                                html += "</tr></thead><tbody>";

                                while (await dataReader.ReadAsync())
                                {
                                    html += "<tr>";
                                    for (int i = 0; i < dataReader.FieldCount; i++)
                                    {
                                        var value = dataReader.IsDBNull(i) ? "NULL" : dataReader.GetValue(i).ToString();
                                        html += $"<td>{value}</td>";
                                    }
                                    html += "</tr>";
                                }

                                html += "</tbody></table>";
                            }
                        }

                        html += "</div></div>";
                    }
                }

                await connection.CloseAsync();
            }

            return html;
        }
    }
}
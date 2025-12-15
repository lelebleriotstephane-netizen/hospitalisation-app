using Microsoft.EntityFrameworkCore;
using PatientHospitalTracking.Data;
using PatientHospitalTracking.Services;
using System.Data.Common;

var builder = WebApplication.CreateBuilder(args);

// 1. Ajoutez cette ligne POUR VOIR LES LOGS
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// 2. Ajoutez les services au conteneur
builder.Services.AddControllersWithViews();

// 3. Configuration MySQL - CORRIGÉE
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=localhost;Port=3306;Database=hospitalisation;User=root;Password=;";

Console.WriteLine($"🔗 Chaîne de connexion: {connectionString}");

builder.Services.AddDbContext<DatabaseContext>(options =>
{
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString), // IMPORTANT: AutoDetect
        mysqlOptions =>
        {
            mysqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
        })
    .EnableSensitiveDataLogging()   // Pour voir les valeurs des paramètres
    .EnableDetailedErrors()         // Pour les erreurs détaillées
    .LogTo(Console.WriteLine, LogLevel.Information); // Pour voir les requêtes SQL
});

// 4. Configuration des sessions - AMÉLIORÉE
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "Hospitalisation.Session";
});

// 5. Services
builder.Services.AddScoped<IHospitalisationService, HospitalisationService>();

// 6. Ajoutez le contrôleur Patient explicitement
builder.Services.AddControllers();

var app = builder.Build();

// 7. MIDDLEWARE PIPELINE
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage(); // IMPORTANT: Pour voir les erreurs détaillées
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.UseSession();

// 8. ROUTES - CORRIGÉES
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 9. ROUTES SPÉCIFIQUES pour s'assurer que PatientController est accessible
app.MapControllerRoute(
    name: "patient",
    pattern: "Patient/{action=Index}/{id?}");

// 10. TEST DE LA BASE DE DONNÉES AU DÉMARRAGE
using (var scope = app.Services.CreateScope())
{
    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        Console.WriteLine("🔍 Vérification de la connexion à la base de données...");

        if (dbContext.Database.CanConnect())
        {
            Console.WriteLine("✅ Connexion à la base de données réussie!");

            // Vérifier la table patient
            try
            {
                var patientCount = dbContext.Patients.Count();
                Console.WriteLine($"📊 Nombre de patients dans la base: {patientCount}");

                // Vérifier si la colonne dateCreation existe
                Console.WriteLine("🔍 Vérification de la structure de la table patient...");

                // Créer la base si elle n'existe pas
                dbContext.Database.EnsureCreated();

                // Appliquer les migrations si nécessaire
                if (dbContext.Database.GetPendingMigrations().Any())
                {
                    Console.WriteLine("🔧 Application des migrations...");
                    dbContext.Database.Migrate();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Erreur lors de la vérification: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"   Détail: {ex.InnerException.Message}");
                }
            }
        }
        else
        {
            Console.WriteLine("❌ Impossible de se connecter à la base de données");
            Console.WriteLine($"   Chaîne de connexion: {connectionString}");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ ERREUR lors de l'initialisation de la base: {ex.Message}");
        if (ex.InnerException != null)
        {
            Console.WriteLine($"   Détail: {ex.InnerException.Message}");
        }
    }
}

// 11. PAGE DE TEST SIMPLE
app.MapGet("/test", () =>
{
    return Results.Content(@"
        <!DOCTYPE html>
        <html>
        <head>
            <title>Test Application</title>
            <link href='https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css' rel='stylesheet'>
        </head>
        <body>
            <div class='container mt-5'>
                <h1>✅ Application fonctionnelle!</h1>
                <p>Si vous voyez cette page, l'application fonctionne correctement.</p>
                <div class='mt-4'>
                    <a href='/' class='btn btn-primary'>Tableau de bord</a>
                    <a href='/Patient' class='btn btn-success'>Liste des patients</a>
                    <a href='/Patient/Create' class='btn btn-info'>Ajouter un patient</a>
                </div>
            </div>
        </body>
        </html>
    ", "text/html");
});

// 12. PAGE DE TEST DE LA BASE
app.MapGet("/testdb", async (DatabaseContext dbContext) =>
{
    try
    {
        var canConnect = await dbContext.Database.CanConnectAsync();

        string html = $@"
            <!DOCTYPE html>
            <html>
            <head>
                <title>Test Base de Données</title>
                <link href='https://cdn.jsdelivr.net/npm/bootstrap@5.1.3/dist/css/bootstrap.min.css' rel='stylesheet'>
            </head>
            <body>
                <div class='container mt-5'>
                    <h1>Test de la Base de Données</h1>
        ";

        if (canConnect)
        {
            var patientCount = await dbContext.Patients.CountAsync();
            html += $@"
                <div class='alert alert-success'>
                    <h4>✅ Connexion réussie!</h4>
                    <p>Nombre de patients: {patientCount}</p>
                </div>
            ";

            // Tester une insertion
            try
            {
                var testPatient = new PatientHospitalTracking.Models.Patient
                {
                    Nom = "TestDB",
                    Prenom = "Direct",
                    DateNaissance = DateTime.Now.AddYears(-25),
                    Sexe = "M",
                    Telephone = "0123456789"
                };

                dbContext.Patients.Add(testPatient);
                var result = await dbContext.SaveChangesAsync();

                html += $@"
                    <div class='alert alert-info'>
                        <h5>Test d'insertion:</h5>
                        <p>✅ Insertion réussie! ID: {testPatient.IdPatient}</p>
                        <p>Lignes affectées: {result}</p>
                    </div>
                ";
            }
            catch (Exception insertEx)
            {
                html += $@"
                    <div class='alert alert-warning'>
                        <h5>⚠️ Test d'insertion échoué:</h5>
                        <p>{insertEx.Message}</p>
                    </div>
                ";
            }
        }
        else
        {
            html += @"
                <div class='alert alert-danger'>
                    <h4>❌ Connexion échouée!</h4>
                    <p>Impossible de se connecter à la base de données.</p>
                </div>
            ";
        }

        html += @"
                    <div class='mt-4'>
                        <a href='/' class='btn btn-primary'>Accueil</a>
                        <a href='/Patient' class='btn btn-success'>Patients</a>
                    </div>
                </div>
            </body>
            </html>
        ";

        return Results.Content(html, "text/html");
    }
    catch (Exception ex)
    {
        return Results.Content($@"
            <div class='container mt-5'>
                <div class='alert alert-danger'>
                    <h4>❌ Erreur!</h4>
                    <p>{ex.Message}</p>
                </div>
            </div>
        ", "text/html");
    }
});

Console.WriteLine("🚀 Application démarrée!");
Console.WriteLine("🌐 URLs disponibles:");
Console.WriteLine("   - https://localhost:xxxx/");
Console.WriteLine("   - https://localhost:xxxx/test");
Console.WriteLine("   - https://localhost:xxxx/testdb");
Console.WriteLine("   - https://localhost:xxxx/Patient");
Console.WriteLine("   - https://localhost:xxxx/Patient/Create");

app.Run();
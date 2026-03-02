using API.Middleware;
using Application.Interfaces;
using Infrastructure.Services;
using FirebaseAdmin;
using FirebaseAdmin.Auth;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;
using Infrastructure.Firebase;
using Infrastructure.Repositories;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// LOGGING CONFIGURATION
// ============================================================================

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// ============================================================================
// FIREBASE CONFIGURATION
// ============================================================================

var credentialsPath = builder.Configuration["Firebase:CredentialsPath"];
if (string.IsNullOrWhiteSpace(credentialsPath))
{
    throw new InvalidOperationException("Firebase:CredentialsPath configuration is missing.");
}
Environment.SetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS", credentialsPath);

// Initialize Firebase App with credentials
if (FirebaseApp.DefaultInstance == null)
{
    FirebaseApp.Create(new AppOptions()
    {
        Credential = GoogleCredential.FromFile(credentialsPath)
    });
}

// Initialize Firebase Auth
var firebaseAuth = FirebaseAuth.GetAuth(FirebaseApp.DefaultInstance);

// Initialize Firestore
var firestoreDb = FirestoreDb.Create("ai-health-vault");

// Register Firebase services as singletons
builder.Services.AddSingleton(firebaseAuth);
builder.Services.AddSingleton(firestoreDb);
builder.Services.AddSingleton(new FirebaseAuthProvider(firebaseAuth));
builder.Services.AddSingleton(new FirebaseClaimsManager(firebaseAuth));

// Register HttpClient for Firebase REST API calls
builder.Services.AddHttpClient();

// ============================================================================
// APPLICATION SERVICES
// ============================================================================

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IRatingRepository, RatingRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();

// ============================================================================
// ASP.NET CORE SERVICES
// ============================================================================

builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", builder =>
    {
        builder.AllowAnyOrigin()
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

// ============================================================================
// BUILD APP
// ============================================================================

var app = builder.Build();

// ============================================================================
// MIDDLEWARE PIPELINE
// ============================================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<JwtAuthenticationMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();

using System.Text.Json.Serialization;
using Clinic.Application.Appointments;
using Clinic.Application.Dashboard;
using Clinic.Application.Doctors;
using Clinic.Application.Patients;
using Clinic.Infrastructure;
using Clinic.Infrastructure.Persistence;
using Clinic.Web.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Application layer (use cases)
builder.Services.AddScoped<PatientService>();
builder.Services.AddScoped<DoctorService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<DashboardService>();

// Infrastructure layer (database, clock)
builder.Services.AddInfrastructure(builder.Configuration);

// Presentation layer
builder.Services.AddRazorPages();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Clinic Appointment System API", Version = "v1" });
});
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

await app.Services.InitialiseDatabaseAsync(
    seedDemoData: app.Configuration.GetValue("Clinic:SeedDemoData", defaultValue: true));

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseSwagger();
app.UseSwaggerUI(options => options.DocumentTitle = "Clinic API");

app.MapRazorPages();
app.MapClinicApi();

app.Run();

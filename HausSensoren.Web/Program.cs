using HausSensoren.Web.Components;
using HausSensoren.Web;
using HausSensoren.Storage;
using ApexCharts;

var builder = WebApplication.CreateBuilder(args);

var repository = new MesswertRepository(DatenbankSpeicherort.Ermitteln());
repository.Initialisieren();
builder.Services.AddSingleton(repository);
builder.Services.Configure<HausplanKonfiguration>(builder.Configuration.GetSection("Hausplan"));
// Add services to the container.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddApexCharts();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

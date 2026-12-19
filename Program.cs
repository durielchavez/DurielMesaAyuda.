using DurielMesaAyuda.Components;
using DurielMesaAyuda.Data;
using DurielMesaAyuda.Services;

var builder = WebApplication.CreateBuilder(args);

// La contraseña real de MySQL se escribe en appsettings.Local.json (ignorado por Git).
// appsettings.json solo contiene un valor de ejemplo.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<DbConnectionFactory>();
builder.Services.AddScoped<MesaAyudaService>();

var app = builder.Build();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();

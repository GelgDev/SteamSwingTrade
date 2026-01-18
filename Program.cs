using SteamMarketScreener.Components;
using SteamMarketScreener.Services; // Adicionei para facilitar

var builder = WebApplication.CreateBuilder(args);

// --- NOVO: Adiciona o serviço de Cache de Memória ---
// Isso permite usar o IMemoryCache no serviço para não ser banido pela Steam
builder.Services.AddMemoryCache();
// ----------------------------------------------------

// Configuração do HttpClient para fingir ser um navegador (evita bloqueio básico)
builder.Services.AddHttpClient("SteamClient", client =>
{
    client.BaseAddress = new Uri("https://steamcommunity.com/");
    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
    client.DefaultRequestHeaders.Add("Accept-Language", "pt-BR,pt;q=0.9,en-US;q=0.8,en;q=0.7");
});

// Registar o nosso serviço
builder.Services.AddScoped<SteamMarketService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
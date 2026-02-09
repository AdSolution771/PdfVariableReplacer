using PdfVariableReplacer.Components;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<PdfVariableReplacer.Services.DummyDataService>();
builder.Services.AddSingleton<PdfVariableReplacer.Services.PdfProcessingService>();
builder.Services.AddSingleton<PdfVariableReplacer.Services.DashboardPersistenceService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<PdfVariableReplacer.Services.DashboardDataService>();
builder.Services.AddScoped(sp => 
{
    var config = sp.GetRequiredService<IConfiguration>();
    var dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dashboard.db");
    var connectionString = $"Data Source={dbPath}";
    return new PdfVariableReplacer.Services.QueryBuilderService(connectionString);
});
builder.Services.AddScoped<PdfVariableReplacer.Services.SavedQueryService>();

var app = builder.Build();
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found");
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

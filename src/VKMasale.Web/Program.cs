using VKMasale.Data;

var checkDatabase = args.Contains("--check-db", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(a => a != "--check-db").ToArray());
var connectionString = builder.Configuration.GetConnectionString("VKMasaleDb");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddSingleton(new SqlConnectionFactory(connectionString));
    builder.Services.AddScoped<CompanySettingsStore>();
}

if (checkDatabase)
{
    try
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("VKMasaleDb is not configured.");
            return 1;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var connected = await new SqlConnectionFactory(connectionString).CheckAsync(timeout.Token);
        Console.WriteLine(connected ? "Database connection: PASS" : "Database connection: FAIL");
        return connected ? 0 : 1;
    }
    catch (Exception)
    {
        Console.Error.WriteLine("Database connection: FAIL. Check SQL Server and connection configuration.");
        return 1;
    }
}

builder.Services.AddControllersWithViews();
var app = builder.Build();

// Only a minimal liveness route is public. Settings and admin routes are not implemented yet.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapGet("/", () => Results.Text("VK Masale — development foundation"));
app.UseStaticFiles();
app.MapControllers();
if (app.Environment.IsDevelopment())
{
    app.MapControllerRoute("admin-settings", "admin/settings",
        new { controller = "Settings", action = "Index" });
    app.MapControllerRoute("admin-layout-preview", "admin/preview",
        new { controller = "AdminPreview", action = "Index" });
}
await app.RunAsync();
return 0;

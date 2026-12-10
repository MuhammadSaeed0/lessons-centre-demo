using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using LessonCentre.Api.Data;
using LessonCentre.Api.Sandbox;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddPractice();
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<TenantDirectory>();
builder.Services.AddScoped<ITenantProvider, HttpTenantProvider>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var provider = config["Database:Provider"] ?? "Sqlite";
    var connectionString = config.GetConnectionString("Default");

    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Database:Provider = SqlServer بس مفيش ConnectionStrings:Default. " +
                "حط connection string بتاع الداتابيز من لوحة MonsterASP.");
        }
        var password = config["Database:Password"];
        if (!string.IsNullOrEmpty(password))
        {
            var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString) { Password = password };
            connectionString = sql.ConnectionString;
        }
        options.UseSqlServer(connectionString);
    }
    else
    {
        options.UseSqlite(string.IsNullOrWhiteSpace(connectionString) ? "Data Source=lessoncentre.db" : connectionString);
    }
});

var app = builder.Build();
var localWrites = app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Demo:EnableLocalWrites");
if (localWrites && !string.Equals(app.Configuration["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Writable mode is only for the local SQLite demo.");

// Public visitor requests can never write. The only opt-in is the local development profile.
app.Use(async (context, next) =>
{
    var address = context.Connection.RemoteIpAddress;
    var local = localWrites && address is not null && System.Net.IPAddress.IsLoopback(address)
        && (context.Request.Host.Host is "localhost" or "127.0.0.1" or "[::1]")
        && !context.Request.Headers.ContainsKey("X-Forwarded-For")
        && !context.Request.Headers.ContainsKey("Forwarded");
    context.Items["DemoCanWrite"] = local;
    var practice = context.Request.Path.StartsWithSegments("/api/practice");
    if (!app.Environment.IsDevelopment() && !context.Request.IsHttps && address is not null
        && !System.Net.IPAddress.IsLoopback(address))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("HTTPS is required.");
        return;
    }
    if (practice) context.Response.Headers.CacheControl = "no-store";
    var write = !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method);
    var practiceWrite = practice && HttpMethods.IsPost(context.Request.Method)
        && context.Request.HasJsonContentType()
        && context.Request.Headers["Sec-Fetch-Site"] is var fetchSite
        && (fetchSite.Count == 0 || fetchSite.ToString() == "same-origin");
    if (write && (!local || practice) && !practiceWrite)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new { message = "نسخة العرض للقراءة فقط" });
        return;
    }
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});

if (args.Contains("--print-sql-schema"))
{
    using var schemaScope = app.Services.CreateScope();
    Console.WriteLine(schemaScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GenerateCreateScript());
    return;
}

// إنشاء الداتابيز وزرع بيانات الديمو أول مرة.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var directory = scope.ServiceProvider.GetRequiredService<TenantDirectory>();

    db.Database.EnsureCreated();
    // الاشتراكات بقت لكل مجموعة على حدة. لو الداتابيز دي اتعملت بالشكل القديم،
    // بنضيف العمود ونعيد توليد اشتراكات الديمو لكل مجموعة — من غير ما نمسح أي داتابيز.
    if (!HasGroupColumn(db))
    {
        var fictional = db.Settings.IgnoreQueryFilters().Any(s => s.Key == "demo.fictional-v2" && s.Value == "true");
        if (!fictional)
            throw new InvalidOperationException("This database predates per-group subscriptions. Rebuild the demo database before starting.");

        try
        {
            db.Database.ExecuteSqlRaw(db.Database.IsSqlServer()
                ? "ALTER TABLE Subscriptions ADD GroupId int NOT NULL CONSTRAINT DF_Subscriptions_GroupId DEFAULT 0"
                : "ALTER TABLE Subscriptions ADD COLUMN GroupId INTEGER NOT NULL DEFAULT 0");
            // الفهرس القديم كان اشتراك واحد لكل طالب في الشهر، فلازم يتشال قبل ما نقسّم الصفوف.
            db.Database.ExecuteSqlRaw(db.Database.IsSqlServer()
                ? "IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Subscriptions_CentreId_StudentId_Month' AND object_id = OBJECT_ID('Subscriptions')) DROP INDEX IX_Subscriptions_CentreId_StudentId_Month ON Subscriptions"
                : "DROP INDEX IF EXISTS IX_Subscriptions_CentreId_StudentId_Month");
            db.Database.ExecuteSqlRaw(db.Database.IsSqlServer()
                ? "IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Subscriptions_CentreId_StudentId_GroupId_Month' AND object_id = OBJECT_ID('Subscriptions')) CREATE UNIQUE INDEX IX_Subscriptions_CentreId_StudentId_GroupId_Month ON Subscriptions (CentreId, StudentId, GroupId, Month)"
                : "CREATE UNIQUE INDEX IF NOT EXISTS IX_Subscriptions_CentreId_StudentId_GroupId_Month ON Subscriptions (CentreId, StudentId, GroupId, Month)");
            db.ChangeTracker.Clear();
            var moved = SubscriptionMigration.Apply(db);
            db.SaveChanges();
            db.ChangeTracker.Clear();
            app.Logger.LogInformation("Per-group subscription upgrade split {Count} student-months without deleting any payment.", moved);
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning("The additive per-group subscription upgrade failed ({Type}).", ex.GetBaseException().GetType().Name);
            db.ChangeTracker.Clear();
        }
    }
    DemoSeeder.SeedIfEmpty(db);
    if (!localWrites && (!db.Settings.IgnoreQueryFilters().Any(s => s.Key == "demo.fictional-v2" && s.Value == "true")
        || db.Centres.Count() != 1 || !db.Centres.Any(c => c.Slug == "demo")))
        throw new InvalidOperationException("Use a dedicated, empty database for this fictional demo. Do not attach a customer database.");
    // Keep the proven startup path available if the optional additive fixture update fails.
    try
    {
        // إعداد صريح بدل اسم داتابيز مكتوب في الكود. مقفول افتراضيًا، ولازم الداتابيز تكون ديمو فعلاً.
        var expansion = app.Configuration.GetValue<bool>("Demo:EnableExpansion");
        if (expansion && (!localWrites || !db.Settings.IgnoreQueryFilters().Any(s => s.Key == "demo.expanded-v3")))
            DemoExpansion.Apply(db);
    }
    catch (Exception ex) when (db.Database.IsSqlServer())
    {
        // Avoid writing credentials or configuration values to a deployment log.
        var number = ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException sql ? sql.Number : (int?)null;
        app.Logger.LogWarning("The optional fictional data expansion was rolled back ({Type}, SQL code {Code}). The base demo remains available.", ex.GetBaseException().GetType().Name, number);
        db.ChangeTracker.Clear();
    }
    directory.Reload(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// الفرونت إند (Angular) بيتنشر جوّا wwwroot، فالموقع كله بيبقى حاجة واحدة.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapPractice();
app.MapGet("/api/demo/options", (HttpContext request, IConfiguration config) =>
{
    var number = config["Site:WhatsAppNumber"]?.Trim() ?? "";
    var valid = System.Text.RegularExpressions.Regex.IsMatch(number, "^[1-9][0-9]{7,14}$");

    return Results.Json(new {
        canWrite = request.Items["DemoCanWrite"] is true,
        whatsappUrl = valid ? "https://wa.me/" + number : null
    });
});
app.MapFallback("/api/{*path}", () => Results.NotFound());

// أي مسار مش API بيرجع index.html بتاع Angular.
app.MapFallbackToFile("index.html");

app.Run();

// هل جدول الاشتراكات فيه عمود المجموعة؟ (الداتابيز القديمة كانت اشتراك واحد للطالب في الشهر)
static bool HasGroupColumn(AppDbContext db)
{
    var sql = db.Database.IsSqlServer()
        ? "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID('Subscriptions') AND name = 'GroupId'"
        : "SELECT COUNT(*) FROM pragma_table_info('Subscriptions') WHERE name = 'GroupId'";
    var connection = db.Database.GetDbConnection();
    if (connection.State != System.Data.ConnectionState.Open)
        connection.Open();
    using var command = connection.CreateCommand();
    command.CommandText = sql;
    return Convert.ToInt32(command.ExecuteScalar()) > 0;
}

using System.Collections.Concurrent;
using LessonCentre.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LessonCentre.Api.Data;

public interface ITenantProvider
{
    int CentreId { get; }
}

/// <summary>
/// خريطة بسيطة من الدومين الفرعي للسنتر. بتتحمّل مرة عند التشغيل،
/// عشان الفلتر مايعملش استعلام زيادة مع كل طلب.
/// </summary>
public class TenantDirectory
{
    private readonly ConcurrentDictionary<string, int> _bySlug = new(StringComparer.OrdinalIgnoreCase);

    public int DefaultCentreId { get; private set; }

    public void Reload(AppDbContext db)
    {
        _bySlug.Clear();
        foreach (var c in db.Centres.AsNoTracking().Select(c => new { c.Id, c.Slug }).ToList())
        {
            if (!string.IsNullOrWhiteSpace(c.Slug))
            {
                _bySlug[c.Slug] = c.Id;
            }
        }
        DefaultCentreId = _bySlug.GetValueOrDefault("demo");
    }

    public int Resolve(string? host) => DefaultCentreId; // This package serves the demo only.

}

public class HttpTenantProvider : ITenantProvider
{
    private readonly IHttpContextAccessor _http;
    private readonly TenantDirectory _directory;

    public HttpTenantProvider(IHttpContextAccessor http, TenantDirectory directory)
    {
        _http = http;
        _directory = directory;
    }

    public int CentreId
    {
        get
        {
            var host = _http.HttpContext?.Request.Host.Host;
            var id = _directory.Resolve(host);
            return id != 0 ? id : _directory.DefaultCentreId;
        }
    }
}

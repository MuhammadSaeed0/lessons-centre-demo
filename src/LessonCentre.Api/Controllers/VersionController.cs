using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace LessonCentre.Api.Controllers;

[ApiController]
[Route("api/version")]
public class VersionController : ControllerBase
{
    [HttpGet]
    public ActionResult<object> Get()
    {
        var assembly = typeof(VersionController).Assembly;
        var info = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var plus = info.IndexOf('+');
        var version = plus >= 0 ? info[..plus] : info;
        var commit = plus >= 0 ? info[(plus + 1)..] : null;

        string? builtAt = null;
        try
        {
            var location = assembly.Location;
            if (!string.IsNullOrEmpty(location) && System.IO.File.Exists(location))
                builtAt = System.IO.File.GetLastWriteTimeUtc(location).ToString("yyyy-MM-ddTHH:mm:ssZ");
        }
        catch (IOException)
        {
            builtAt = null;
        }

        return new { commit, version, builtAt };
    }
}

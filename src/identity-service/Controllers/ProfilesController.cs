using System.Text.Json;
using identity_service.Models;
using identity_service.Services;
using Microsoft.AspNetCore.Mvc;

namespace identity_service.Controllers;

[ApiController]
[Route("profiles")]
public class ProfilesController : ControllerBase
{
    private readonly DatabaseOptions _databaseOptions;

    public ProfilesController(DatabaseOptions databaseOptions)
    {
        _databaseOptions = databaseOptions;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(LoadProfiles());
    }

    [HttpGet("{userId}")]
    public IActionResult GetByUserId(string userId)
    {
        var user = LoadProfiles().FirstOrDefault(u =>
            u.UserId.Equals(userId, StringComparison.OrdinalIgnoreCase));

        return user == null ? NotFound() : Ok(user);
    }

    private IReadOnlyList<UserProfile> LoadProfiles()
    {
        if (_databaseOptions.Enabled)
        {
            try
            {
                return DatabaseProfileLoader.LoadProfiles(_databaseOptions);
            }
            catch
            {
            }
        }

        var dataRoot = Path.Combine(AppContext.BaseDirectory, "Data");
        var filePath = Path.Combine(dataRoot, "users.json");
        if (!System.IO.File.Exists(filePath))
        {
            return Array.Empty<UserProfile>();
        }

        return JsonSerializer.Deserialize<List<UserProfile>>(
            System.IO.File.ReadAllText(filePath)
        ) ?? new List<UserProfile>();
    }
}

using System.Globalization;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();
app.UseCors();

var scoreStore = new ScoreStore(Path.Combine("data", "scores.csv"));

app.MapGet("/api/health", () => Results.Json(new { status = "ok" }));

app.MapGet("/api/scores", () => Results.Json(scoreStore.GetScores()));

app.MapPost("/api/scores", async (HttpRequest request) =>
{
    ScoreInput? input;
    try
    {
        input = await JsonSerializer.DeserializeAsync<ScoreInput>(request.Body, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }
    catch (JsonException)
    {
        return Results.BadRequest(new { error = "Invalid JSON" });
    }

    if (input is null)
    {
        return Results.BadRequest(new { error = "Invalid JSON" });
    }

    if (input.Score < 0)
    {
        return Results.BadRequest(new { error = "Invalid score" });
    }

    var name = (input.Name ?? "PLAYER").Trim();
    if (string.IsNullOrWhiteSpace(name))
    {
        name = "PLAYER";
    }

    if (name.Length > 20)
    {
        name = name[..20];
    }

    scoreStore.AddScore(new ScoreEntry(name, input.Score, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)));
    return Results.Json(new { saved = true }, statusCode: StatusCodes.Status201Created);
});

var port = Environment.GetEnvironmentVariable("PORT");
if (string.IsNullOrWhiteSpace(port))
{
    port = "8080";
}

app.Run($"http://0.0.0.0:{port}");

internal sealed record ScoreInput(string? Name, int Score);

internal sealed record ScoreEntry(string Name, int Score, string Timestamp);

internal sealed class ScoreStore
{
    private const int MaxScores = 10;
    private readonly string _scoreFilePath;
    private readonly object _lock = new();
    private readonly List<ScoreEntry> _scores;

    public ScoreStore(string scoreFilePath)
    {
        _scoreFilePath = scoreFilePath;
        _scores = LoadScores();
    }

    public IReadOnlyList<ScoreEntry> GetScores()
    {
        lock (_lock)
        {
            return _scores.ToList();
        }
    }

    public void AddScore(ScoreEntry entry)
    {
        lock (_lock)
        {
            _scores.Add(entry);
            SortAndTrim();
            Persist();
        }
    }

    private List<ScoreEntry> LoadScores()
    {
        var directory = Path.GetDirectoryName(_scoreFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        if (!File.Exists(_scoreFilePath))
        {
            return new List<ScoreEntry>();
        }

        var loaded = new List<ScoreEntry>();
        foreach (var line in File.ReadAllLines(_scoreFilePath, Encoding.UTF8))
        {
            var parts = line.Split(',', 3);
            if (parts.Length < 3)
            {
                continue;
            }

            if (!int.TryParse(parts[1].Trim(), out var scoreValue))
            {
                continue;
            }

            loaded.Add(new ScoreEntry(parts[0].Trim(), scoreValue, parts[2].Trim()));
        }

        return loaded
            .OrderByDescending(x => x.Score)
            .Take(MaxScores)
            .ToList();
    }

    private void Persist()
    {
        var directory = Path.GetDirectoryName(_scoreFilePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var lines = _scores.Select(s => $"{s.Name},{s.Score},{s.Timestamp}");
        File.WriteAllLines(_scoreFilePath, lines, Encoding.UTF8);
    }

    private void SortAndTrim()
    {
        _scores.Sort((a, b) => b.Score.CompareTo(a.Score));
        if (_scores.Count > MaxScores)
        {
            _scores.RemoveRange(MaxScores, _scores.Count - MaxScores);
        }
    }
}

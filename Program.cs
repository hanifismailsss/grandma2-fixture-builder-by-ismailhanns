using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Ma2FixtureBuilder;

var builder = WebApplication.CreateBuilder(args);

var contentRoot = Directory.GetCurrentDirectory();
EnvConfig.LoadDotEnvIfPresent(contentRoot);

if (args.All(a => !a.StartsWith("--urls", StringComparison.OrdinalIgnoreCase)) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    var portStr = EnvConfig.GetValue("PORT", contentRoot);
    int port = int.TryParse(portStr, out int parsedPort) && parsedPort is > 0 and <= 65535
        ? parsedPort
        : 5000;

    bool inContainer = string.Equals(
        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
        "true",
        StringComparison.OrdinalIgnoreCase);

    var host = EnvConfig.GetValue("HOST", contentRoot);
    if (string.IsNullOrWhiteSpace(host))
    {
        host = (inContainer || !builder.Environment.IsDevelopment()) ? "0.0.0.0" : "127.0.0.1";
    }

    builder.WebHost.UseUrls($"http://{host}:{port}");
}

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 20 * 1024 * 1024;
});

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 20 * 1024 * 1024;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                success = false,
                code = "TOO_MANY_REQUESTS",
                error = "Terlalu banyak permintaan scan dalam waktu singkat. Tunggu sebentar lalu coba lagi.",
            },
            token);
    };

    options.AddPolicy("scan-limit", httpContext =>
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ip,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 15,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
            });
    });
});

builder.Services.AddHttpClient<GeminiScannerService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(90);
});

var app = builder.Build();
app.UseForwardedHeaders();
app.UseRateLimiter();

var htmlCandidates = new[]
{
    Path.Combine(contentRoot, "grandma2-fixture-builder.html"),
    Path.Combine(AppContext.BaseDirectory, "grandma2-fixture-builder.html"),
};

string? ResolveHtmlPath() => htmlCandidates.FirstOrDefault(File.Exists);

IResult ServeAppHtml(HttpContext ctx)
{
    var path = ResolveHtmlPath();
    if (path is null)
    {
        return Results.NotFound(new
        {
            success = false,
            error = "File grandma2-fixture-builder.html tidak ditemukan di direktori kerja."
        });
    }

    ctx.Response.Headers.CacheControl = "no-store";
    return Results.File(path, "text/html; charset=utf-8");
}

app.MapGet("/", ServeAppHtml);
app.MapGet("/grandma2-fixture-builder.html", ServeAppHtml);

app.MapGet("/api/health", () =>
{
    var apiKey = EnvConfig.GetGeminiApiKey(contentRoot);
    return Results.Ok(new
    {
        ok = true,
        model = GeminiScannerService.ModelName,
        apiKeyConfigured = !string.IsNullOrWhiteSpace(apiKey),
        attributeCount = AttributeLibrary.All.Count,
    });
});

app.MapPost("/api/scan-manual", async (
    HttpContext ctx,
    GeminiScannerService scanner,
    CancellationToken ct) =>
{
    try
    {
        var apiKey = EnvConfig.GetGeminiApiKey(contentRoot);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Results.Json(
                new
                {
                    success = false,
                    code = "MISSING_API_KEY",
                    error = "GEMINI_API_KEY belum diisi. Salin .env.example menjadi .env dan masukkan API key Gemini Anda."
                },
                statusCode: 503);
        }

        var extraction = await ScanRequestParser.ReadImageAsync(ctx.Request, ct);
        var result = await scanner.ScanAsync(
            extraction.ImageBytes,
            extraction.MimeType,
            extraction.FileName,
            extraction.UserHint,
            apiKey,
            ct);

        return Results.Ok(result);
    }
    catch (GeminiScanException ex)
    {
        return Results.Json(
            new
            {
                success = false,
                code = ex.ErrorCode,
                error = ex.Message,
            },
            statusCode: ex.StatusCode);
    }
    catch (Exception ex)
    {
        return Results.Json(
            new
            {
                success = false,
                code = "INTERNAL_ERROR",
                error = $"Terjadi kesalahan server saat memindai manual book: {ex.Message}",
            },
            statusCode: 500);
    }
}).RequireRateLimiting("scan-limit");

app.Run();

internal static class EnvConfig
{
    private const string PlaceholderKey = "your_gemini_api_key_here";

    public static void LoadDotEnvIfPresent(string baseDir)
    {
        foreach (var path in GetDotEnvPaths(baseDir))
        {
            if (!File.Exists(path))
                continue;

            foreach (var rawLine in File.ReadAllLines(path))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                    continue;

                int eqIdx = line.IndexOf('=');
                if (eqIdx <= 0)
                    continue;

                var key = line[..eqIdx].Trim();
                var val = Unquote(line[(eqIdx + 1)..].Trim());
                if (!string.IsNullOrEmpty(key) && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
                {
                    Environment.SetEnvironmentVariable(key, val);
                }
            }
            break;
        }
    }

    public static string? GetValue(string key, string baseDir)
    {
        var envVal = Environment.GetEnvironmentVariable(key);
        if (!string.IsNullOrWhiteSpace(envVal))
            return envVal.Trim();

        foreach (var path in GetDotEnvPaths(baseDir))
        {
            if (!File.Exists(path))
                continue;

            foreach (var rawLine in File.ReadAllLines(path))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                    continue;

                int eqIdx = line.IndexOf('=');
                if (eqIdx <= 0)
                    continue;

                var lineKey = line[..eqIdx].Trim();
                if (string.Equals(lineKey, key, StringComparison.Ordinal))
                {
                    return Unquote(line[(eqIdx + 1)..].Trim());
                }
            }
        }

        return null;
    }

    public static string? GetGeminiApiKey(string baseDir)
    {
        var val = GetValue("GEMINI_API_KEY", baseDir);
        if (string.IsNullOrWhiteSpace(val) || string.Equals(val, PlaceholderKey, StringComparison.OrdinalIgnoreCase))
            return null;

        return val;
    }

    private static IEnumerable<string> GetDotEnvPaths(string baseDir)
    {
        yield return Path.Combine(baseDir, ".env");
        yield return Path.Combine(AppContext.BaseDirectory, ".env");
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 &&
            ((value.StartsWith('"') && value.EndsWith('"')) ||
             (value.StartsWith('\'') && value.EndsWith('\''))))
        {
            return value[1..^1];
        }
        return value;
    }
}

internal sealed record ParsedScanRequest(
    byte[] ImageBytes,
    string MimeType,
    string? FileName,
    string? UserHint);

internal static class ScanRequestParser
{
    public const int MaxImageBytes = 15 * 1024 * 1024;

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif",
        "image/heic",
        "image/heif",
    };

    public static async Task<ParsedScanRequest> ReadImageAsync(HttpRequest request, CancellationToken ct)
    {
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(ct);
            var file = form.Files.GetFile("image")
                       ?? form.Files.GetFile("file")
                       ?? form.Files.FirstOrDefault();

            if (file is null || file.Length == 0)
                throw new GeminiScanException(400, "MISSING_IMAGE", "Unggah file foto tabel DMX pada field 'image'.");

            if (file.Length > MaxImageBytes)
                throw new GeminiScanException(413, "IMAGE_TOO_LARGE", "Ukuran gambar maksimal 15 MB.");

            using var ms = new MemoryStream((int)file.Length);
            await file.CopyToAsync(ms, ct);
            var bytes = ms.ToArray();

            var mime = NormalizeMimeType(file.ContentType, file.FileName);
            var hint = form.TryGetValue("hint", out var hVal) ? hVal.ToString().Trim() : null;
            return new ParsedScanRequest(bytes, mime, file.FileName, hint);
        }

        if (request.ContentType is not null &&
            request.ContentType.Contains("application/json", StringComparison.OrdinalIgnoreCase))
        {
            JsonScanBody? body;
            try
            {
                body = await JsonSerializer.DeserializeAsync<JsonScanBody>(
                    request.Body,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    ct);
            }
            catch (JsonException)
            {
                throw new GeminiScanException(400, "INVALID_JSON", "Body JSON request tidak valid.");
            }

            if (body is null || string.IsNullOrWhiteSpace(body.ImageBase64))
                throw new GeminiScanException(400, "MISSING_IMAGE", "Field 'imageBase64' wajib diisi.");

            var (rawBase64, dataUrlMime) = SplitDataUrl(body.ImageBase64.Trim());
            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(rawBase64);
            }
            catch (FormatException)
            {
                throw new GeminiScanException(400, "INVALID_BASE64", "Format base64 gambar tidak valid.");
            }

            if (bytes.Length == 0)
                throw new GeminiScanException(400, "EMPTY_IMAGE", "Data gambar kosong.");
            if (bytes.Length > MaxImageBytes)
                throw new GeminiScanException(413, "IMAGE_TOO_LARGE", "Ukuran gambar maksimal 15 MB.");

            var mime = NormalizeMimeType(body.MimeType ?? dataUrlMime, body.FileName);
            return new ParsedScanRequest(bytes, mime, body.FileName, body.Hint?.Trim());
        }

        throw new GeminiScanException(415, "UNSUPPORTED_MEDIA_TYPE", "Kirim gambar menggunakan multipart/form-data atau JSON base64.");
    }

    internal static string NormalizeMimeType(string? rawMime, string? fileName)
    {
        var candidate = (rawMime ?? string.Empty).Split(';')[0].Trim().ToLowerInvariant();
        if (candidate == "image/jpg")
            candidate = "image/jpeg";

        if (AllowedMimeTypes.Contains(candidate))
            return candidate;

        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        var inferred = ext switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            ".heic" => "image/heic",
            ".heif" => "image/heif",
            _ => string.Empty,
        };

        if (!string.IsNullOrEmpty(inferred))
            return inferred;

        throw new GeminiScanException(400, "UNSUPPORTED_IMAGE_FORMAT", "Format gambar harus JPG, PNG, WEBP, GIF, atau HEIC.");
    }

    private static (string Base64, string? Mime) SplitDataUrl(string input)
    {
        if (!input.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return (input, null);

        int commaIdx = input.IndexOf(',');
        if (commaIdx < 0)
            return (input, null);

        var header = input[5..commaIdx];
        var mime = header.Split(';')[0].Trim();
        return (input[(commaIdx + 1)..], mime);
    }

    private sealed class JsonScanBody
    {
        public string? ImageBase64 { get; set; }
        public string? MimeType { get; set; }
        public string? FileName { get; set; }
        public string? Hint { get; set; }
    }
}

public partial class Program;

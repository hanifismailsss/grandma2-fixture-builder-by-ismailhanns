using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Ma2FixtureBuilder;

var tests = new List<(string Name, Func<Task> Run)>
{
    ("Parity: ATTRIBUTE_LIBRARY in HTML matches AttributeLibrary.All", TestHtmlAttributeLibraryParityAsync),
    ("AttributeLibrary.Resolve maps exact keys, MA2 IDs, aliases, and unknown -> dummy", TestAttributeResolutionAsync),
    ("GeminiScannerService builds gemini-2.5-flash Structured JSON payload without giant enum", TestGeminiRequestPayloadAsync),
    ("GeminiScannerService ignores thought parts and normalizes 16-bit Coarse/Fine & ChannelSets", TestGeminiScanAnd16BitReconciliationAsync),
    ("GeminiScannerService handles error status codes cleanly", TestGeminiErrorHandlingAsync),
    ("ScanRequestParser parses multipart/form-data and JSON base64 data URLs", TestScanRequestParserAsync),
    ("GeminiScannerService validates Multi-Instance metadata and schema", TestMultiInstanceDetectionAndSchemaAsync),
    ("Vercel config & .mjs endpoints match ATTRIBUTE_LIBRARY and schema", TestVercelArtifactsAndParityAsync),
};

int passed = 0;
foreach (var (name, run) in tests)
{
    try
    {
        await run();
        Console.WriteLine($"[PASS] {name}");
        passed++;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[FAIL] {name}: {ex.Message}");
        return 1;
    }
}

Console.WriteLine($"\nAll {passed}/{tests.Count} tests passed.");
return 0;

static void Assert(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}

static Task TestHtmlAttributeLibraryParityAsync()
{
    var htmlPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "grandma2-fixture-builder.html"));
    Assert(File.Exists(htmlPath), $"HTML not found at {htmlPath}");
    var html = File.ReadAllText(htmlPath);

    var blockMatch = Regex.Match(html, @"const ATTRIBUTE_LIBRARY = \[(?<body>[\s\S]*?)\];");
    Assert(blockMatch.Success, "Could not locate ATTRIBUTE_LIBRARY in grandma2-fixture-builder.html");

    var entryRegex = new Regex(
        @"\{\s*key:\s*'(?<key>[^']+)',\s*label:\s*'(?<label>[^']+)',\s*ma2Id:\s*'(?<ma2Id>[^']+)',\s*feature:\s*'(?<feature>[^']+)',\s*preset:\s*'(?<preset>[^']+)',\s*category:\s*'(?<cat>[^']+)',\s*dot:\s*'[^']+',\s*def:\s*(?<def>\d+),\s*hl:\s*(?<hl>\d+)\s*\}",
        RegexOptions.Multiline);

    var matches = entryRegex.Matches(blockMatch.Groups["body"].Value);
    Assert(matches.Count == AttributeLibrary.All.Count,
        $"Count mismatch: HTML has {matches.Count}, C# has {AttributeLibrary.All.Count}");

    for (int i = 0; i < matches.Count; i++)
    {
        var m = matches[i];
        var cs = AttributeLibrary.All[i];
        Assert(m.Groups["key"].Value == cs.Key, $"Key mismatch at {i}: {m.Groups["key"].Value} vs {cs.Key}");
        Assert(m.Groups["label"].Value == cs.Label, $"Label mismatch at {cs.Key}");
        Assert(m.Groups["ma2Id"].Value == cs.Ma2Id, $"Ma2Id mismatch at {cs.Key}");
        Assert(m.Groups["feature"].Value == cs.Feature, $"Feature mismatch at {cs.Key}");
        Assert(m.Groups["preset"].Value == cs.Preset, $"Preset mismatch at {cs.Key}");
        Assert(m.Groups["cat"].Value == cs.Category, $"Category mismatch at {cs.Key}");
        Assert(int.Parse(m.Groups["def"].Value) == cs.DefaultVal, $"DefaultVal mismatch at {cs.Key}");
        Assert(int.Parse(m.Groups["hl"].Value) == cs.HighlightVal, $"HighlightVal mismatch at {cs.Key}");
    }

    return Task.CompletedTask;
}

static Task TestAttributeResolutionAsync()
{
    var (r1, exact1) = AttributeLibrary.Resolve("strobe");
    Assert(exact1 && r1.Key == "strobe" && r1.Ma2Id == "STROBE", "Exact key 'strobe' failed");

    var (r2, exact2) = AttributeLibrary.Resolve("FIXTUREGLOBALRESET");
    Assert(!exact2 && r2.Key == "reset", "MA2 ID 'FIXTUREGLOBALRESET' failed");

    var (r3, _) = AttributeLibrary.Resolve("pan_coarse");
    Assert(r3.Key == "pan", "Alias 'pan_coarse' failed");

    var (r4, _) = AttributeLibrary.Resolve("blower");
    Assert(r4.Key == "fan", "Alias 'blower' failed");

    var (r5, _) = AttributeLibrary.Resolve("something_completely_unknown", "Mystery Channel");
    Assert(r5.Key == "dummy", "Unknown attribute should map to dummy");

    return Task.CompletedTask;
}

static Task TestGeminiRequestPayloadAsync()
{
    var payload = GeminiScannerService.BuildGeminiRequestPayload(
        new byte[] { 137, 80, 78, 71 },
        "image/png",
        "beam230.png",
        "16Ch Mode");

    var json = JsonSerializer.Serialize(payload);
    using var doc = JsonDocument.Parse(json);
    var root = doc.RootElement;

    var genCfg = root.GetProperty("generationConfig");
    Assert(genCfg.GetProperty("responseMimeType").GetString() == "application/json", "responseMimeType must be application/json");

    var schema = genCfg.GetProperty("responseSchema");
    var chProps = schema.GetProperty("properties").GetProperty("channels").GetProperty("items").GetProperty("properties");
    Assert(chProps.TryGetProperty("attrKey", out var attrKeyProp), "Missing attrKey in schema");
    Assert(!attrKeyProp.TryGetProperty("enum", out _), "Schema should avoid huge enum that triggers Gemini state limit");
    Assert(chProps.TryGetProperty("is16Bit", out _), "Missing is16Bit in schema");
    Assert(chProps.TryGetProperty("fineCh", out _), "Missing fineCh in schema");
    Assert(chProps.TryGetProperty("defaultVal", out _), "Missing defaultVal in schema");
    Assert(chProps.TryGetProperty("physFrom", out _), "Missing physFrom in schema");
    Assert(chProps.TryGetProperty("physTo", out _), "Missing physTo in schema");
    Assert(chProps.TryGetProperty("ranges", out _), "Missing ranges in schema");

    var userPrompt = root.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString();
    Assert(userPrompt!.Contains("16Ch Mode"), "User hint should be included in prompt");

    return Task.CompletedTask;
}

static async Task TestGeminiScanAnd16BitReconciliationAsync()
{
    Uri? capturedUri = null;
    string? capturedApiKey = null;

    var fakeStructuredJson = """
    {
      "fixtureName": "Sharpy Beam 230 7R",
      "shortName": "shrp 230!",
      "manufacturer": "Clay Paky Style",
      "modeName": "16Ch Standard",
      "confidence": 97,
      "channels": [
        { "channelNumber": 1, "manualLabel": "Pan", "attrKey": "pan", "is16Bit": true, "fineCh": 2, "defaultVal": 128, "highlightVal": 128, "physFrom": -315, "physTo": 315, "ranges": [] },
        { "channelNumber": 2, "manualLabel": "Pan Fine", "attrKey": "pan_fine", "is16Bit": false, "fineCh": 0, "defaultVal": 0, "highlightVal": 0, "physFrom": 0, "physTo": 1, "ranges": [] },
        { "channelNumber": 3, "manualLabel": "Tilt", "attrKey": "tilt", "is16Bit": false, "fineCh": 0, "defaultVal": 128, "highlightVal": 128, "physFrom": 0, "physTo": 250, "ranges": [] },
        { "channelNumber": 4, "manualLabel": "Tilt Fine", "attrKey": "tilt_fine", "is16Bit": false, "fineCh": 0, "defaultVal": 0, "highlightVal": 0, "physFrom": 0, "physTo": 1, "ranges": [] },
        { "channelNumber": 5, "manualLabel": "Shutter / Strobe", "attrKey": "strobe", "is16Bit": false, "fineCh": 0, "defaultVal": 0, "highlightVal": 0, "physFrom": 0, "physTo": 1, "ranges": [
          { "name": "Strobe Slow-Fast", "from": 10, "to": 255 },
          { "name": "Open", "from": 0, "to": 9 }
        ]},
        { "channelNumber": 6, "manualLabel": "Focus", "attrKey": "focus", "is16Bit": true, "fineCh": 7, "defaultVal": 128, "highlightVal": 128, "ranges": [] },
        { "channelNumber": 7, "manualLabel": "Focus Fine", "attrKey": "dummy", "is16Bit": false, "fineCh": 0, "defaultVal": 0, "highlightVal": 0, "ranges": [] }
      ]
    }
    """;

    var geminiEnvelope = JsonSerializer.Serialize(new
    {
        candidates = new[]
        {
            new
            {
                finishReason = "STOP",
                content = new
                {
                    parts = new object[]
                    {
                        new { thought = true, text = "Let me think about this table..." },
                        new { text = fakeStructuredJson },
                    },
                },
            },
        },
    });

    var handler = new StubHttpMessageHandler(req =>
    {
        capturedUri = req.RequestUri;
        capturedApiKey = req.Headers.TryGetValues("x-goog-api-key", out var vals) ? vals.FirstOrDefault() : null;
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(geminiEnvelope, Encoding.UTF8, "application/json"),
        };
    });

    var service = new GeminiScannerService(new HttpClient(handler));
    var result = await service.ScanAsync(new byte[] { 1, 2, 3, 4 }, "image/jpeg", "manual.jpg", null, "test-secret-key", CancellationToken.None);

    Assert(capturedUri is not null && capturedUri.AbsoluteUri.Contains("/models/gemini-2.5-flash:generateContent"),
        $"Expected gemini-2.5-flash endpoint, got {capturedUri}");
    Assert(capturedApiKey == "test-secret-key", "Expected x-goog-api-key header");
    Assert(result.FixtureName == "Sharpy Beam 230 7R", "FixtureName mismatch");
    Assert(result.ShortName == "SHRP230", $"ShortName sanitization failed: {result.ShortName}");
    Assert(result.Channels.Count == 7, "Expected 7 channels");

    // CH1 Pan 16-bit -> CH2 + physical degrees (-315..315)
    Assert(result.Channels[0].Is16Bit && result.Channels[0].FineCh == 2, "Pan 16-bit link failed");
    Assert(result.Channels[0].PhysFrom == -315 && result.Channels[0].PhysTo == 315, "Pan physFrom/physTo failed");
    Assert(result.Channels[1].IsFinePartner && result.Channels[1].AttrKey == "pan_fine", "Pan Fine partner flag failed");

    // CH3 Tilt should be auto-linked to CH4 Tilt Fine and center 0..250 -> -125..125
    Assert(result.Channels[2].Is16Bit && result.Channels[2].FineCh == 4, "Auto-linking Tilt -> Tilt Fine failed");
    Assert(result.Channels[2].PhysFrom == -125 && result.Channels[2].PhysTo == 125, $"Tilt centering failed: {result.Channels[2].PhysFrom}..{result.Channels[2].PhysTo}");
    Assert(result.Channels[3].IsFinePartner && result.Channels[3].AttrKey == "tilt_fine", "Tilt Fine partner flag failed");

    // CH5 Strobe ranges sorted 0-9 Open, 10-255 Strobe Slow-Fast + default phys 0..1
    Assert(result.Channels[4].AttrKey == "strobe", "Strobe attrKey mismatch");
    Assert(result.Channels[4].PhysFrom == 0 && result.Channels[4].PhysTo == 1, "Strobe default phys range mismatch");
    Assert(result.Channels[4].Ranges.Count == 2, "Expected 2 strobe ranges");
    Assert(result.Channels[4].Ranges[0].Name == "Open" && result.Channels[4].Ranges[0].From == 0 && result.Channels[4].Ranges[0].To == 9, "First strobe range mismatch");
    Assert(result.Channels[4].Ranges[1].From == 10 && result.Channels[4].Ranges[1].To == 255, "Second strobe range mismatch");

    // CH6 Focus 16-bit -> CH7 Focus Fine (dummy partner)
    Assert(result.Channels[5].Is16Bit && result.Channels[5].FineCh == 7, "Focus 16-bit link failed");
    Assert(result.Channels[6].IsFinePartner && result.Channels[6].AttrKey == "dummy", "Focus Fine partner flag failed");
}

static async Task TestGeminiErrorHandlingAsync()
{
    var handler401 = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized)
    {
        Content = new StringContent("""{"error":{"message":"API key not valid","status":"PERMISSION_DENIED"}}""", Encoding.UTF8, "application/json"),
    });

    var svc401 = new GeminiScannerService(new HttpClient(handler401));
    bool threw401 = false;
    try
    {
        await svc401.ScanAsync(new byte[] { 1, 2 }, "image/png", "a.png", null, "bad-key", CancellationToken.None);
    }
    catch (GeminiScanException ex) when (ex.StatusCode == 401 && ex.ErrorCode == "INVALID_API_KEY")
    {
        threw401 = true;
    }
    Assert(threw401, "Expected 401 INVALID_API_KEY");

    var handler429 = new StubHttpMessageHandler(_ => new HttpResponseMessage((HttpStatusCode)429)
    {
        Content = new StringContent("""{"error":{"message":"Quota exceeded","status":"RESOURCE_EXHAUSTED"}}""", Encoding.UTF8, "application/json"),
    });
    var svc429 = new GeminiScannerService(new HttpClient(handler429));
    bool threw429 = false;
    try
    {
        await svc429.ScanAsync(new byte[] { 1, 2 }, "image/png", "a.png", null, "key", CancellationToken.None);
    }
    catch (GeminiScanException ex) when (ex.StatusCode == 429 && ex.ErrorCode == "RATE_LIMITED")
    {
        threw429 = true;
    }
    Assert(threw429, "Expected 429 RATE_LIMITED");
}

static async Task TestScanRequestParserAsync()
{
    // Test JSON base64 data URL
    var ctx = new DefaultHttpContext();
    var pngBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };
    var jsonPayload = JsonSerializer.Serialize(new
    {
        imageBase64 = $"data:image/png;base64,{Convert.ToBase64String(pngBytes)}",
        fileName = "manual_page.png",
        hint = "20Ch",
    });
    ctx.Request.ContentType = "application/json";
    ctx.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(jsonPayload));

    var parsed = await ScanRequestParser.ReadImageAsync(ctx.Request, CancellationToken.None);
    Assert(parsed.MimeType == "image/png", $"Expected image/png, got {parsed.MimeType}");
    Assert(parsed.ImageBytes.SequenceEqual(pngBytes), "Decoded image bytes mismatch");
    Assert(parsed.UserHint == "20Ch", "Hint mismatch");

    // Test MIME normalization + rejection
    Assert(ScanRequestParser.NormalizeMimeType("image/jpg", null) == "image/jpeg", "image/jpg normalization failed");
    Assert(ScanRequestParser.NormalizeMimeType("application/octet-stream", "page1.webp") == "image/webp", "Extension fallback failed");

    // Test multipart/form-data upload parsing
    var mpCtx = new DefaultHttpContext();
    var formFile = new FormFile(new MemoryStream(pngBytes), 0, pngBytes.Length, "image", "manual_beam.jpg")
    {
        Headers = new HeaderDictionary(),
        ContentType = "image/jpg",
    };
    mpCtx.Request.ContentType = "multipart/form-data; boundary=---test";
    mpCtx.Request.Form = new FormCollection(
        new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { ["hint"] = "16Ch" },
        new FormFileCollection { formFile });

    var mpParsed = await ScanRequestParser.ReadImageAsync(mpCtx.Request, CancellationToken.None);
    Assert(mpParsed.MimeType == "image/jpeg", $"Expected image/jpeg, got {mpParsed.MimeType}");
    Assert(mpParsed.ImageBytes.SequenceEqual(pngBytes), "Multipart image bytes mismatch");
    Assert(mpParsed.FileName == "manual_beam.jpg", "Multipart filename mismatch");
    Assert(mpParsed.UserHint == "16Ch", "Multipart hint mismatch");

    bool rejected = false;
    try
    {
        ScanRequestParser.NormalizeMimeType("text/plain", "notes.txt");
    }
    catch (GeminiScanException ex) when (ex.ErrorCode == "UNSUPPORTED_IMAGE_FORMAT")
    {
        rejected = true;
    }
    Assert(rejected, "Non-image MIME should be rejected");
}

static Task TestVercelArtifactsAndParityAsync()
{
    var rootDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));

    // 1. Validate vercel.json
    var vercelJsonPath = Path.Combine(rootDir, "vercel.json");
    Assert(File.Exists(vercelJsonPath), "vercel.json missing");
    using var vercelDoc = JsonDocument.Parse(File.ReadAllText(vercelJsonPath));
    var vRoot = vercelDoc.RootElement;
    Assert(vRoot.GetProperty("outputDirectory").GetString() == "public", "vercel.json outputDirectory must be public");
    Assert(vRoot.GetProperty("buildCommand").GetString()!.Contains("grandma2-fixture-builder.html"), "vercel.json buildCommand must copy HTML");
    Assert(vRoot.GetProperty("functions").GetProperty("api/scan-manual.mjs").GetProperty("maxDuration").GetInt32() == 60, "vercel.json maxDuration mismatch");

    // 2. Parity between lib/attributeLibrary.mjs and AttributeLibrary.All
    var mjsLibPath = Path.Combine(rootDir, "lib", "attributeLibrary.mjs");
    Assert(File.Exists(mjsLibPath), "lib/attributeLibrary.mjs missing");
    var mjsText = File.ReadAllText(mjsLibPath);
    var blockMatch = Regex.Match(mjsText, @"export const ATTRIBUTE_LIBRARY = \[(?<body>[\s\S]*?)\];");
    Assert(blockMatch.Success, "Could not locate ATTRIBUTE_LIBRARY in lib/attributeLibrary.mjs");

    var entryRegex = new Regex(
        @"\{\s*key:\s*'(?<key>[^']+)',\s*label:\s*'(?<label>[^']+)',\s*ma2Id:\s*'(?<ma2Id>[^']+)',\s*feature:\s*'(?<feature>[^']+)',\s*preset:\s*'(?<preset>[^']+)',\s*category:\s*'(?<cat>[^']+)',\s*def:\s*(?<def>\d+),\s*hl:\s*(?<hl>\d+)\s*\}",
        RegexOptions.Multiline);
    var matches = entryRegex.Matches(blockMatch.Groups["body"].Value);
    Assert(matches.Count == AttributeLibrary.All.Count,
        $"MJS count mismatch: {matches.Count} vs C# {AttributeLibrary.All.Count}");

    for (int i = 0; i < matches.Count; i++)
    {
        var m = matches[i];
        var cs = AttributeLibrary.All[i];
        Assert(m.Groups["key"].Value == cs.Key, $"MJS key mismatch at {i}");
        Assert(m.Groups["ma2Id"].Value == cs.Ma2Id, $"MJS ma2Id mismatch at {cs.Key}");
        Assert(int.Parse(m.Groups["def"].Value) == cs.DefaultVal, $"MJS def mismatch at {cs.Key}");
        Assert(int.Parse(m.Groups["hl"].Value) == cs.HighlightVal, $"MJS hl mismatch at {cs.Key}");
    }

    // 3. Verify Vercel endpoint exports
    var healthMjs = File.ReadAllText(Path.Combine(rootDir, "api", "health.mjs"));
    var scanMjs = File.ReadAllText(Path.Combine(rootDir, "api", "scan-manual.mjs"));
    var scannerMjs = File.ReadAllText(Path.Combine(rootDir, "lib", "geminiScanner.mjs"));
    Assert(healthMjs.Contains("export async function GET("), "api/health.mjs missing GET handler");
    Assert(scanMjs.Contains("export async function POST("), "api/scan-manual.mjs missing POST handler");
    Assert(scannerMjs.Contains("gemini-2.5-flash"), "lib/geminiScanner.mjs missing gemini-2.5-flash");
    Assert(scannerMjs.Contains("physFrom") && scannerMjs.Contains("physTo"), "lib/geminiScanner.mjs missing physFrom/physTo");
    Assert(
        scannerMjs.Contains("isMultiInstance") &&
        scannerMjs.Contains("blockCount") &&
        scannerMjs.Contains("mainChannelCount") &&
        scannerMjs.Contains("cellChannelCount"),
        "lib/geminiScanner.mjs missing Multi-Instance schema properties");

    return Task.CompletedTask;
}

static Task TestMultiInstanceDetectionAndSchemaAsync()
{
    var payloadJson = JsonSerializer.Serialize(GeminiScannerService.BuildGeminiRequestPayload(
        new byte[] { 137, 80, 78, 71 }, "image/png", "bar8.png", "24Ch LED Bar"));
    using var payloadDoc = JsonDocument.Parse(payloadJson);
    var props = payloadDoc.RootElement
        .GetProperty("generationConfig")
        .GetProperty("responseSchema")
        .GetProperty("properties");

    Assert(props.TryGetProperty("isMultiInstance", out _), "responseSchema missing isMultiInstance");
    Assert(props.TryGetProperty("blockCount", out _), "responseSchema missing blockCount");
    Assert(props.TryGetProperty("mainChannelCount", out _), "responseSchema missing mainChannelCount");
    Assert(props.TryGetProperty("cellChannelCount", out _), "responseSchema missing cellChannelCount");

    // Valid multi-instance extraction: 2 Main + 4 blocks x 3 RGB = 14 channels
    var channels14 = new List<RawGeminiChannel>
    {
        new() { ChannelNumber = 1, ManualLabel = "Dimmer", AttrKey = "dimmer", DefaultVal = 0, HighlightVal = 255 },
        new() { ChannelNumber = 2, ManualLabel = "Strobe", AttrKey = "strobe", DefaultVal = 0, HighlightVal = 0 },
    };
    for (int b = 0; b < 4; b++)
    {
        int baseCh = 3 + b * 3;
        channels14.Add(new RawGeminiChannel { ChannelNumber = baseCh, ManualLabel = $"Red {b + 1}", AttrKey = "color_r" });
        channels14.Add(new RawGeminiChannel { ChannelNumber = baseCh + 1, ManualLabel = $"Green {b + 1}", AttrKey = "color_g" });
        channels14.Add(new RawGeminiChannel { ChannelNumber = baseCh + 2, ManualLabel = $"Blue {b + 1}", AttrKey = "color_b" });
    }

    var validMulti = GeminiScannerService.NormalizeExtraction(new RawGeminiExtraction
    {
        FixtureName = "Wash Bar 4Zone",
        ShortName = "WBAR4",
        IsMultiInstance = true,
        BlockCount = 4,
        MainChannelCount = 2,
        CellChannelCount = 3,
        Channels = channels14,
    }, "wbar4.png");

    Assert(validMulti.IsMultiInstance, "Expected valid multi-instance flag true");
    Assert(validMulti.BlockCount == 4, $"Expected BlockCount=4, got {validMulti.BlockCount}");
    Assert(validMulti.MainChannelCount == 2, $"Expected MainChannelCount=2, got {validMulti.MainChannelCount}");
    Assert(validMulti.CellChannelCount == 3, $"Expected CellChannelCount=3, got {validMulti.CellChannelCount}");

    // Out-of-bounds claim: 2 + 8*4 = 34 > 14 channels -> must safely fall back to single module
    var fallbackSingle = GeminiScannerService.NormalizeExtraction(new RawGeminiExtraction
    {
        FixtureName = "Mismatch Claim",
        ShortName = "MISM",
        IsMultiInstance = true,
        BlockCount = 8,
        MainChannelCount = 2,
        CellChannelCount = 4,
        Channels = channels14,
    }, "mismatch.png");

    Assert(!fallbackSingle.IsMultiInstance, "Out-of-bounds multi-instance should fall back to false");
    Assert(fallbackSingle.BlockCount == 1, $"Expected fallback BlockCount=1, got {fallbackSingle.BlockCount}");
    Assert(fallbackSingle.MainChannelCount == 14, $"Expected fallback MainChannelCount=14, got {fallbackSingle.MainChannelCount}");
    Assert(fallbackSingle.CellChannelCount == 0, $"Expected fallback CellChannelCount=0, got {fallbackSingle.CellChannelCount}");

    return Task.CompletedTask;
}

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        => Task.FromResult(_responder(request));
}

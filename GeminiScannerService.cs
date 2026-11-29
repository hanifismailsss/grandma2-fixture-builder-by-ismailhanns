using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ma2FixtureBuilder;

internal sealed record ChannelRangeDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("from")] int From,
    [property: JsonPropertyName("to")] int To);

internal sealed class ScannedChannelDto
{
    [JsonPropertyName("channelNumber")]
    public int ChannelNumber { get; set; }

    [JsonPropertyName("manualLabel")]
    public string ManualLabel { get; set; } = string.Empty;

    [JsonPropertyName("attrKey")]
    public string AttrKey { get; set; } = "dummy";

    [JsonPropertyName("ma2Id")]
    public string Ma2Id { get; set; } = "DUMMY";

    [JsonPropertyName("is16Bit")]
    public bool Is16Bit { get; set; }

    [JsonPropertyName("fineCh")]
    public int? FineCh { get; set; }

    [JsonPropertyName("isFinePartner")]
    public bool IsFinePartner { get; set; }

    [JsonPropertyName("defaultVal")]
    public int DefaultVal { get; set; }

    [JsonPropertyName("highlightVal")]
    public int HighlightVal { get; set; }

    [JsonPropertyName("physFrom")]
    public double PhysFrom { get; set; }

    [JsonPropertyName("physTo")]
    public double PhysTo { get; set; } = 1;

    [JsonPropertyName("ranges")]
    public List<ChannelRangeDto> Ranges { get; set; } = [];
}

internal sealed class ScanManualResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; } = true;

    [JsonPropertyName("model")]
    public string Model { get; set; } = GeminiScannerService.ModelName;

    [JsonPropertyName("fixtureName")]
    public string FixtureName { get; set; } = "Scanned Fixture";

    [JsonPropertyName("shortName")]
    public string ShortName { get; set; } = "SCAN1";

    [JsonPropertyName("manufacturer")]
    public string Manufacturer { get; set; } = "Generic";

    [JsonPropertyName("modeName")]
    public string ModeName { get; set; } = "Standard";

    [JsonPropertyName("confidence")]
    public int Confidence { get; set; } = 90;

    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;

    [JsonPropertyName("warnings")]
    public List<string> Warnings { get; set; } = [];

    [JsonPropertyName("isMultiInstance")]
    public bool IsMultiInstance { get; set; }

    [JsonPropertyName("blockCount")]
    public int BlockCount { get; set; } = 1;

    [JsonPropertyName("mainChannelCount")]
    public int MainChannelCount { get; set; }

    [JsonPropertyName("cellChannelCount")]
    public int CellChannelCount { get; set; }

    [JsonPropertyName("channels")]
    public List<ScannedChannelDto> Channels { get; set; } = [];
}

internal sealed class GeminiScanException : Exception
{
    public int StatusCode { get; }
    public string ErrorCode { get; }

    public GeminiScanException(int statusCode, string errorCode, string message) : base(message)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
    }
}

internal sealed class GeminiScannerService
{
    public const string ModelName = "gemini-2.5-flash";
    private const string DefaultEndpointBase = "https://generativelanguage.googleapis.com/v1beta";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly HttpClient _httpClient;
    private readonly string _endpointBase;

    public GeminiScannerService(HttpClient httpClient, string? endpointBase = null)
    {
        _httpClient = httpClient;
        _endpointBase = string.IsNullOrWhiteSpace(endpointBase)
            ? DefaultEndpointBase
            : endpointBase.TrimEnd('/');
    }

    public async Task<ScanManualResult> ScanAsync(
        byte[] imageBytes,
        string mimeType,
        string? fileName,
        string? userHint,
        string apiKey,
        CancellationToken ct)
    {
        if (imageBytes.Length == 0)
            throw new GeminiScanException(400, "EMPTY_IMAGE", "File gambar kosong.");

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new GeminiScanException(503, "MISSING_API_KEY", "GEMINI_API_KEY belum dikonfigurasi di server (.env atau environment variable).");

        var url = $"{_endpointBase}/models/{ModelName}:generateContent";
        var payload = BuildGeminiRequestPayload(imageBytes, mimeType, fileName, userHint);
        var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("x-goog-api-key", apiKey.Trim());
        request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        string responseBody;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
            responseBody = await response.Content.ReadAsStringAsync(ct);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new GeminiScanException(504, "GEMINI_TIMEOUT", "Permintaan ke Gemini Vision API timeout. Coba lagi dengan gambar lebih kecil atau jelas.");
        }
        catch (HttpRequestException ex)
        {
            throw new GeminiScanException(502, "GEMINI_NETWORK_ERROR", $"Gagal menghubungi Gemini Vision API: {ex.Message}");
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateApiErrorException(response.StatusCode, responseBody);
        }

        var rawJson = ExtractStructuredJsonFromGeminiResponse(responseBody);
        var rawParsed = ParseRawExtraction(rawJson);
        return NormalizeExtraction(rawParsed, fileName);
    }

    internal static object BuildGeminiRequestPayload(
        byte[] imageBytes,
        string mimeType,
        string? fileName,
        string? userHint)
    {
        var base64Image = Convert.ToBase64String(imageBytes);
        var catalogText = AttributeLibrary.BuildPromptCatalog();

        var systemPrompt = $$"""
            You are an expert grandMA2 lighting console engineer and DMX fixture library specialist.
            Your task is to read a photograph or screenshot of a lighting fixture manual book's DMX channel table and extract a complete, accurate Structured JSON profile mapped strictly to the grandMA2 ATTRIBUTE_LIBRARY below.

            AVAILABLE ATTRIBUTE_LIBRARY KEYS:
            {{catalogText}}

            EXTRACTION RULES:
            1. Read EVERY DMX channel sequentially (1..N) for the primary or most complete DMX mode visible in the image.
               If multiple DMX modes appear side-by-side (e.g., 16Ch vs 20Ch) and no mode hint is given, pick the most complete/standard mode and state it in "modeName" (e.g., "16Ch Mode").
            2. "fixtureName": Extract the fixture model name from the image (or infer cleanly from filename if not printed).
               "shortName": Short uppercase MA2 display name (max 8 chars, alphanumeric, e.g., "BM230", "PAR54", "HAZE2").
               "manufacturer": Brand/manufacturer if visible, else "Generic".
            3. "attrKey": MUST be an exact "key" string from ATTRIBUTE_LIBRARY above.
               - Use "strobe" for Strobe/Shutter channels with strobe ranges; "shutter" for plain open/close shutter.
               - Use "color_r", "color_g", "color_b", "color_w", "color_a", "color_uv", "color_lime", "color_c", "color_m", "color_y" for LED/CMY color mixing.
               - Use "color_wheel1" / "color_wheel2" for fixed color wheels.
               - Use "prism1".."prism4" and "prism1_pos".."prism4_pos" for prism & prism rotation/index.
               - Use "gobo1".."gobo3" and "gobo1_pos".."gobo3_pos" for gobo wheels & gobo rotation.
               - Use "pos_speed" for Pan/Tilt Speed / Vector Speed.
               - Use "lamp_control" for Lamp On/Off; "reset" for Fixture Reset; "macro" for Auto/Sound/Built-in Programs; "control" for general Control/Function.
               - Use "haze", "fan", "fan2", "fog", "co2", "spark", "bubble", "snow" for atmosphere/SFX.
               - Use "dummy" ONLY when a channel is explicitly unused/blank/reserved or has no matching attribute.
            4. 16-BIT COARSE / FINE PAIRS:
               - Keep BOTH the Coarse channel and the Fine channel as separate sequential entries in "channels".
               - On the Coarse channel (e.g., Pan, Tilt, Dimmer, Focus, Zoom): set "is16Bit": true and "fineCh" to the 1-based DMX channelNumber of its Fine channel.
               - On the Fine channel: set "is16Bit": false and "fineCh": 0. Map Pan Fine -> "pan_fine", Tilt Fine -> "tilt_fine", Dimmer Fine -> "dim_fine". If another attribute has a Fine channel not listed in ATTRIBUTE_LIBRARY (e.g., Focus Fine, Gobo Rot Fine), map its attrKey to "dummy" and set "manualLabel" accurately (e.g., "Focus Fine").
               - For standard 8-bit channels: set "is16Bit": false and "fineCh": 0.
            5. "defaultVal" & "highlightVal" (integers 0-255):
               - Use explicit default/home DMX values if printed in the manual.
               - Otherwise use the ATTRIBUTE_LIBRARY def/hl values (e.g., Pan/Tilt/Zoom/Focus: 128/128; Dimmer: 0/255; RGB: 255/255).
               - If a shutter/strobe channel has Closed at 0 and Open at another value (e.g. 10-19 or 240-255), pick a sensible Open default if standard for MA2, or 0 when 0-9 is Open.
            6. "ranges" (grandMA2 ChannelSet sub-functions):
               - Extract ALL DMX value sub-ranges listed for each channel, e.g., {"name": "Open", "from": 0, "to": 9}, {"name": "Strobe Slow-Fast", "from": 10, "to": 255}.
               - Merge multi-line sub-rows that belong to the same channelNumber!
               - Ensure "from" <= "to" in 0..255 with no overlaps.
               - For pure continuous 0-255 linear channels with no sub-ranges (like Pan, Tilt, Fine, or simple 0-100% Dimmer), use [].
            7. "physFrom" & "physTo" (grandMA2 ChannelFunction physical range):
               - For "pan": extract total rotation angle if printed in manual and center symmetrically around 0° (e.g., 540° -> physFrom: -270, physTo: 270; 630° -> -315..315; 360° -> -180..180). Default if unspecified: -270 and 270.
               - For "tilt": extract total tilt angle if printed and center symmetrically around 0° (e.g., 270° -> physFrom: -135, physTo: 135; 250° -> -125..125; 180° -> -90..90). Default if unspecified: -135 and 135.
               - For all other attributes: use physFrom: 0, physTo: 1.
            8. "confidence": Integer 0-100 indicating how legible and certain the extraction is.
            9. Multi-Instance / Per-Block Fixture Detection ("isMultiInstance", "blockCount", "mainChannelCount", "cellChannelCount"):
               - If the DMX table has repeating identical cell/pixel/zone blocks (such as LED Bar RGB1..RGB8, Matrix, Sunstrip Dim1..10, or Moving Wash with global Main channels + Ring/Zone RGBW blocks):
                 * Set "isMultiInstance": true, "blockCount": number of repeating blocks (>= 2), "mainChannelCount": count of leading global/main channels (0 if none), "cellChannelCount": channels per single block (>= 1).
                 * Still emit ALL expanded sequential channels (Main + Block 1..N) in "channels".
               - Otherwise set "isMultiInstance": false, "blockCount": 1, "mainChannelCount": 0, "cellChannelCount": 0.
            """;

        var userText = new StringBuilder();
        userText.Append("Extract the DMX channel table from this lighting fixture manual book image into the required JSON schema.");
        if (!string.IsNullOrWhiteSpace(fileName))
            userText.Append($" Uploaded filename: \"{fileName}\".");
        if (!string.IsNullOrWhiteSpace(userHint))
            userText.Append($" User mode/note hint: \"{userHint}\".");

        return new
        {
            systemInstruction = new
            {
                parts = new[] { new { text = systemPrompt } },
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = userText.ToString() },
                        new
                        {
                            inlineData = new
                            {
                                mimeType,
                                data = base64Image,
                            },
                        },
                    },
                },
            },
            generationConfig = new
            {
                temperature = 0.1,
                responseMimeType = "application/json",
                thinkingConfig = new
                {
                    thinkingBudget = 1024,
                },
                responseSchema = new
                {
                    type = "OBJECT",
                    properties = new Dictionary<string, object>
                    {
                        ["fixtureName"] = new { type = "STRING" },
                        ["shortName"] = new { type = "STRING" },
                        ["manufacturer"] = new { type = "STRING" },
                        ["modeName"] = new { type = "STRING" },
                        ["confidence"] = new { type = "INTEGER" },
                        ["notes"] = new { type = "STRING" },
                        ["isMultiInstance"] = new { type = "BOOLEAN" },
                        ["blockCount"] = new { type = "INTEGER" },
                        ["mainChannelCount"] = new { type = "INTEGER" },
                        ["cellChannelCount"] = new { type = "INTEGER" },
                        ["channels"] = new
                        {
                            type = "ARRAY",
                            items = new
                            {
                                type = "OBJECT",
                                properties = new Dictionary<string, object>
                                {
                                    ["channelNumber"] = new { type = "INTEGER" },
                                    ["manualLabel"] = new { type = "STRING" },
                                    ["attrKey"] = new { type = "STRING" },
                                    ["is16Bit"] = new { type = "BOOLEAN" },
                                    ["fineCh"] = new { type = "INTEGER" },
                                    ["defaultVal"] = new { type = "INTEGER" },
                                    ["highlightVal"] = new { type = "INTEGER" },
                                    ["physFrom"] = new { type = "NUMBER" },
                                    ["physTo"] = new { type = "NUMBER" },
                                    ["ranges"] = new
                                    {
                                        type = "ARRAY",
                                        items = new
                                        {
                                            type = "OBJECT",
                                            properties = new Dictionary<string, object>
                                            {
                                                ["name"] = new { type = "STRING" },
                                                ["from"] = new { type = "INTEGER" },
                                                ["to"] = new { type = "INTEGER" },
                                            },
                                            required = new[] { "name", "from", "to" },
                                        },
                                    },
                                },
                                required = new[]
                                {
                                    "channelNumber",
                                    "manualLabel",
                                    "attrKey",
                                    "is16Bit",
                                    "fineCh",
                                    "defaultVal",
                                    "highlightVal",
                                    "physFrom",
                                    "physTo",
                                    "ranges",
                                },
                            },
                        },
                    },
                    required = new[] { "fixtureName", "shortName", "channels" },
                },
            },
        };
    }

    internal static string ExtractStructuredJsonFromGeminiResponse(string responseBody)
    {
        using var doc = JsonDocument.Parse(responseBody);
        var root = doc.RootElement;

        if (!root.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            if (root.TryGetProperty("promptFeedback", out var feedback) &&
                feedback.TryGetProperty("blockReason", out var blockReason))
            {
                throw new GeminiScanException(422, "GEMINI_BLOCKED", $"Gambar ditolak oleh safety filter Gemini ({blockReason.GetString()}).");
            }
            throw new GeminiScanException(502, "EMPTY_AI_RESPONSE", "Gemini tidak mengembalikan kandidat hasil analisis.");
        }

        var firstCandidate = candidates[0];
        if (firstCandidate.TryGetProperty("finishReason", out var finishReasonProp))
        {
            var reason = finishReasonProp.GetString();
            if (string.Equals(reason, "SAFETY", StringComparison.OrdinalIgnoreCase))
                throw new GeminiScanException(422, "GEMINI_BLOCKED", "Analisis dihentikan oleh filter keamanan Gemini.");
        }

        if (!firstCandidate.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            throw new GeminiScanException(502, "EMPTY_AI_RESPONSE", "Respon Gemini tidak berisi konten JSON.");
        }

        var jsonParts = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("thought", out var thoughtProp) && thoughtProp.ValueKind == JsonValueKind.True)
                continue;

            if (part.TryGetProperty("text", out var textProp) && textProp.ValueKind == JsonValueKind.String)
            {
                jsonParts.Append(textProp.GetString());
            }
        }

        var rawText = StripMarkdownCodeFence(jsonParts.ToString().Trim());
        if (string.IsNullOrWhiteSpace(rawText))
            throw new GeminiScanException(502, "EMPTY_AI_RESPONSE", "Output JSON dari Gemini kosong.");

        return rawText;
    }

    internal static RawGeminiExtraction ParseRawExtraction(string rawJson)
    {
        try
        {
            var parsed = JsonSerializer.Deserialize<RawGeminiExtraction>(rawJson, JsonOptions);
            if (parsed is null || parsed.Channels is null || parsed.Channels.Count == 0)
                throw new GeminiScanException(422, "NO_CHANNELS_FOUND", "Gemini tidak menemukan baris channel DMX pada gambar yang diunggah. Pastikan tabel DMX terlihat jelas.");

            return parsed;
        }
        catch (JsonException ex)
        {
            throw new GeminiScanException(502, "INVALID_AI_JSON", $"Gagal mem-parsing JSON terstruktur dari Gemini: {ex.Message}");
        }
    }

    internal static ScanManualResult NormalizeExtraction(RawGeminiExtraction raw, string? fileName = null)
    {
        var warnings = new List<string>();
        var rawChannels = raw.Channels ?? [];
        if (rawChannels.Count == 0)
            throw new GeminiScanException(422, "NO_CHANNELS_FOUND", "Tidak ada channel DMX yang terdeteksi dari gambar.");

        if (rawChannels.Count > 512)
        {
            warnings.Add($"Jumlah channel ({rawChannels.Count}) melebihi 512 DMX Universe, dipotong ke 512.");
            rawChannels = rawChannels.Take(512).ToList();
        }

        // Preserve original channelNumber mapping before sorting so fineCh links stay accurate
        bool allHavePositiveDistinctNumbers =
            rawChannels.All(c => c.ChannelNumber >= 1) &&
            rawChannels.Select(c => c.ChannelNumber).Distinct().Count() == rawChannels.Count;

        List<RawGeminiChannel> orderedChannels = allHavePositiveDistinctNumbers
            ? rawChannels.OrderBy(c => c.ChannelNumber).ToList()
            : rawChannels.ToList();

        var oldToNewChannelNumber = new Dictionary<int, int>();
        for (int i = 0; i < orderedChannels.Count; i++)
        {
            int newNum = i + 1;
            int origNum = orderedChannels[i].ChannelNumber;
            if (allHavePositiveDistinctNumbers && origNum >= 1)
                oldToNewChannelNumber[origNum] = newNum;
            else
                oldToNewChannelNumber[newNum] = newNum;
        }

        var channels = new List<ScannedChannelDto>(orderedChannels.Count);
        for (int i = 0; i < orderedChannels.Count; i++)
        {
            var src = orderedChannels[i];
            int chNum = i + 1;
            string manualLabel = (src.ManualLabel ?? string.Empty).Trim();

            var (attr, exact) = AttributeLibrary.Resolve(src.AttrKey, manualLabel);
            if (!exact && !string.IsNullOrWhiteSpace(src.AttrKey) && attr.Key == "dummy" && !string.Equals(src.AttrKey.Trim(), "dummy", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"CH {chNum:00} ({(string.IsNullOrEmpty(manualLabel) ? src.AttrKey : manualLabel)}): attribute '{src.AttrKey}' tidak dikenali, dipetakan ke DUMMY.");
            }

            int defVal = src.DefaultVal is >= 0 and <= 255 ? src.DefaultVal.Value : attr.DefaultVal;
            int hlVal = src.HighlightVal is >= 0 and <= 255 ? src.HighlightVal.Value : attr.HighlightVal;

            int? mappedFine = null;
            if (src.Is16Bit && src.FineCh.HasValue && src.FineCh.Value >= 1)
            {
                if (oldToNewChannelNumber.TryGetValue(src.FineCh.Value, out int remapped))
                    mappedFine = remapped;
                else if (src.FineCh.Value <= orderedChannels.Count)
                    mappedFine = src.FineCh.Value;
            }

            var normalizedRanges = NormalizeRanges(src.Ranges, chNum, warnings);
            var (physFrom, physTo) = NormalizePhysRange(attr.Key, src.PhysFrom, src.PhysTo);

            channels.Add(new ScannedChannelDto
            {
                ChannelNumber = chNum,
                ManualLabel = string.IsNullOrEmpty(manualLabel) ? attr.Label : manualLabel,
                AttrKey = attr.Key,
                Ma2Id = attr.Ma2Id,
                Is16Bit = src.Is16Bit && mappedFine.HasValue && mappedFine.Value != chNum,
                FineCh = (src.Is16Bit && mappedFine.HasValue && mappedFine.Value != chNum) ? mappedFine : null,
                IsFinePartner = attr.Key.EndsWith("_fine", StringComparison.OrdinalIgnoreCase),
                DefaultVal = Math.Clamp(defVal, 0, 255),
                HighlightVal = Math.Clamp(hlVal, 0, 255),
                PhysFrom = physFrom,
                PhysTo = physTo,
                Ranges = normalizedRanges,
            });
        }

        Reconcile16BitPairs(channels, warnings);

        var fallbackName = CleanFilenameToFixtureName(fileName);
        var fixtureName = string.IsNullOrWhiteSpace(raw.FixtureName)
            ? (string.IsNullOrWhiteSpace(fallbackName) ? "Scanned DMX Fixture" : fallbackName)
            : raw.FixtureName.Trim();

        var shortName = SanitizeShortName(raw.ShortName, fixtureName);
        var manufacturer = string.IsNullOrWhiteSpace(raw.Manufacturer) ? "Generic" : raw.Manufacturer.Trim();
        var modeName = string.IsNullOrWhiteSpace(raw.ModeName) ? $"{channels.Count}Ch AI Scan" : raw.ModeName.Trim();
        int confidence = raw.Confidence.HasValue ? Math.Clamp(raw.Confidence.Value, 1, 100) : 92;

        int rawMainCount = raw.MainChannelCount ?? 0;
        int rawBlockCount = raw.BlockCount ?? 1;
        int rawCellCount = raw.CellChannelCount ?? 0;
        bool validMultiInstance = raw.IsMultiInstance == true
            && rawMainCount >= 0
            && rawCellCount >= 1
            && rawBlockCount >= 2
            && rawMainCount + rawBlockCount * rawCellCount <= channels.Count;

        return new ScanManualResult
        {
            Success = true,
            Model = ModelName,
            FixtureName = fixtureName,
            ShortName = shortName,
            Manufacturer = manufacturer,
            ModeName = modeName,
            Confidence = confidence,
            Notes = (raw.Notes ?? string.Empty).Trim(),
            Warnings = warnings,
            IsMultiInstance = validMultiInstance,
            BlockCount = validMultiInstance ? rawBlockCount : 1,
            MainChannelCount = validMultiInstance ? rawMainCount : channels.Count,
            CellChannelCount = validMultiInstance ? rawCellCount : 0,
            Channels = channels,
        };
    }

    private static void Reconcile16BitPairs(List<ScannedChannelDto> channels, List<string> warnings)
    {
        int total = channels.Count;
        var claimedFineTargets = new HashSet<int>();

        // Pass 1: Validate explicit is16Bit -> fineCh links and upgrade obvious *_fine partners
        foreach (var ch in channels)
        {
            if (!ch.Is16Bit || !ch.FineCh.HasValue)
            {
                ch.Is16Bit = false;
                ch.FineCh = null;
                continue;
            }

            int fineNum = ch.FineCh.Value;
            if (fineNum < 1 || fineNum > total || fineNum == ch.ChannelNumber || !claimedFineTargets.Add(fineNum))
            {
                warnings.Add($"CH {ch.ChannelNumber:00}: target Fine 16-bit CH {fineNum} tidak valid/duplikat, dilepas.");
                ch.Is16Bit = false;
                ch.FineCh = null;
                continue;
            }

            var partner = channels[fineNum - 1];
            partner.IsFinePartner = true;
            partner.Is16Bit = false;
            partner.FineCh = null;

            string? expectedFineKey = ch.AttrKey switch
            {
                "pan" => "pan_fine",
                "tilt" => "tilt_fine",
                "dimmer" => "dim_fine",
                _ => null,
            };

            if (expectedFineKey is not null &&
                (partner.AttrKey == ch.AttrKey || partner.AttrKey == "dummy" || partner.AttrKey == "raw"))
            {
                var fineDef = AttributeLibrary.FindExact(expectedFineKey)!;
                partner.AttrKey = fineDef.Key;
                partner.Ma2Id = fineDef.Ma2Id;
            }
        }

        // Pass 2: Auto-link unpaired pan_fine / tilt_fine / dim_fine to their nearest coarse channel
        var fineToCoarse = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["pan_fine"] = "pan",
            ["tilt_fine"] = "tilt",
            ["dim_fine"] = "dimmer",
        };

        foreach (var fineCh in channels)
        {
            if (!fineToCoarse.TryGetValue(fineCh.AttrKey, out var coarseKey))
                continue;

            fineCh.IsFinePartner = true;
            fineCh.Is16Bit = false;
            fineCh.FineCh = null;

            if (claimedFineTargets.Contains(fineCh.ChannelNumber))
                continue;

            // Prefer nearest preceding unlinked coarse channel, otherwise nearest following
            var coarseCandidate = channels
                .Where(c => c.AttrKey == coarseKey && !c.Is16Bit && c.ChannelNumber != fineCh.ChannelNumber)
                .OrderBy(c => c.ChannelNumber < fineCh.ChannelNumber ? 0 : 1)
                .ThenBy(c => Math.Abs(c.ChannelNumber - fineCh.ChannelNumber))
                .FirstOrDefault();

            if (coarseCandidate is not null && claimedFineTargets.Add(fineCh.ChannelNumber))
            {
                coarseCandidate.Is16Bit = true;
                coarseCandidate.FineCh = fineCh.ChannelNumber;
            }
        }
    }

    private static (double PhysFrom, double PhysTo) NormalizePhysRange(string attrKey, double? rawFrom, double? rawTo)
    {
        (double defFrom, double defTo) = attrKey switch
        {
            "pan" => (-270d, 270d),
            "tilt" => (-135d, 135d),
            _ => (0d, 1d),
        };

        bool validFrom = rawFrom.HasValue && double.IsFinite(rawFrom.Value);
        bool validTo = rawTo.HasValue && double.IsFinite(rawTo.Value);
        if (!validFrom || !validTo)
            return (defFrom, defTo);

        double f = rawFrom!.Value;
        double t = rawTo!.Value;

        if (attrKey is "pan" or "tilt")
        {
            if (Math.Abs(f - t) < 0.0001 || (f == 0d && t == 1d))
                return (defFrom, defTo);

            if (f == 0d && t > 1d && t <= 720d)
                return (-t / 2d, t / 2d);

            return (f, t);
        }

        if (Math.Abs(f - t) < 0.0001)
            return (defFrom, defTo);

        return (f, t);
    }

    private static List<ChannelRangeDto> NormalizeRanges(
        List<RawGeminiRange>? rawRanges,
        int chNum,
        List<string> warnings)
    {
        if (rawRanges is null || rawRanges.Count == 0)
            return [];

        var cleaned = new List<ChannelRangeDto>(rawRanges.Count);
        foreach (var r in rawRanges)
        {
            int from = Math.Clamp(r.From, 0, 255);
            int to = Math.Clamp(r.To, 0, 255);
            if (from > to)
            {
                (from, to) = (to, from);
            }

            var name = string.IsNullOrWhiteSpace(r.Name) ? $"Range {cleaned.Count + 1}" : r.Name.Trim();
            cleaned.Add(new ChannelRangeDto(name, from, to));
        }

        cleaned = cleaned.OrderBy(r => r.From).ThenBy(r => r.To).ToList();

        for (int i = 1; i < cleaned.Count; i++)
        {
            if (cleaned[i].From <= cleaned[i - 1].To)
            {
                warnings.Add($"CH {chNum:00}: rentang '{cleaned[i - 1].Name}' ({cleaned[i - 1].From}-{cleaned[i - 1].To}) dan '{cleaned[i].Name}' ({cleaned[i].From}-{cleaned[i].To}) tumpang tindih; periksa di Range Drawer.");
                break;
            }
        }

        return cleaned;
    }

    private static string SanitizeShortName(string? rawShort, string fixtureName)
    {
        static string FilterAlphaNum(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char c in s.ToUpperInvariant())
            {
                if (char.IsLetterOrDigit(c))
                    sb.Append(c);
            }
            return sb.ToString();
        }

        var cleaned = FilterAlphaNum(rawShort);
        if (cleaned.Length == 0)
            cleaned = FilterAlphaNum(fixtureName);

        if (cleaned.Length == 0)
            return "SCAN1";

        return cleaned.Length > 8 ? cleaned[..8] : cleaned;
    }

    private static string CleanFilenameToFixtureName(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return string.Empty;

        var stem = Path.GetFileNameWithoutExtension(fileName);
        return stem.Replace('_', ' ').Replace('-', ' ').Trim();
    }

    private static string StripMarkdownCodeFence(string text)
    {
        if (!text.StartsWith("```", StringComparison.Ordinal))
            return text;

        var lines = text.Split('\n');
        if (lines.Length <= 2)
            return text.Trim('`', ' ', '\r', '\n');

        int start = lines[0].StartsWith("```", StringComparison.Ordinal) ? 1 : 0;
        int end = lines[^1].Trim().StartsWith("```", StringComparison.Ordinal) ? lines.Length - 1 : lines.Length;
        return string.Join('\n', lines[start..end]).Trim();
    }

    private static GeminiScanException CreateApiErrorException(HttpStatusCode statusCode, string body)
    {
        string? apiMessage = null;
        string? apiStatus = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err))
            {
                if (err.TryGetProperty("message", out var msg))
                    apiMessage = msg.GetString();
                if (err.TryGetProperty("status", out var st))
                    apiStatus = st.GetString();
            }
        }
        catch
        {
            // Ignore malformed error JSON
        }

        int code = (int)statusCode;
        if (code is 401 or 403 || string.Equals(apiStatus, "PERMISSION_DENIED", StringComparison.OrdinalIgnoreCase))
        {
            return new GeminiScanException(401, "INVALID_API_KEY", "GEMINI_API_KEY tidak valid atau tidak memiliki izin untuk Gemini API.");
        }
        if (code == 429 || string.Equals(apiStatus, "RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase))
        {
            return new GeminiScanException(429, "RATE_LIMITED", "Kuota / rate limit Gemini Vision API tercapai. Tunggu sebentar lalu coba lagi.");
        }

        var detail = string.IsNullOrWhiteSpace(apiMessage) ? $"HTTP {code}" : apiMessage;
        return new GeminiScanException(code >= 500 ? 502 : 400, "GEMINI_API_ERROR", $"Gemini API error: {detail}");
    }
}

internal sealed class RawGeminiExtraction
{
    public string? FixtureName { get; set; }
    public string? ShortName { get; set; }
    public string? Manufacturer { get; set; }
    public string? ModeName { get; set; }
    public int? Confidence { get; set; }
    public string? Notes { get; set; }
    public bool? IsMultiInstance { get; set; }
    public int? BlockCount { get; set; }
    public int? MainChannelCount { get; set; }
    public int? CellChannelCount { get; set; }
    public List<RawGeminiChannel>? Channels { get; set; }
}

internal sealed class RawGeminiChannel
{
    public int ChannelNumber { get; set; }
    public string? ManualLabel { get; set; }
    public string? AttrKey { get; set; }
    public bool Is16Bit { get; set; }
    public int? FineCh { get; set; }
    public int? DefaultVal { get; set; }
    public int? HighlightVal { get; set; }
    public double? PhysFrom { get; set; }
    public double? PhysTo { get; set; }
    public List<RawGeminiRange>? Ranges { get; set; }
}

internal sealed class RawGeminiRange
{
    public string? Name { get; set; }
    public int From { get; set; }
    public int To { get; set; }
}

using System.Text;

namespace Ma2FixtureBuilder;

internal sealed record AttributeDefinition(
    string Key,
    string Label,
    string Ma2Id,
    string Feature,
    string Preset,
    string Category,
    int DefaultVal,
    int HighlightVal);

internal static class AttributeLibrary
{
    public static readonly IReadOnlyList<AttributeDefinition> All =
    [
        // 1. Dimmer & Intensity
        new("dimmer",       "Dimmer",                     "DIM",                "DIMMER",   "DIMMER",   "dimmer",     0,   255),
        new("dim2",         "Dimmer 2",                   "DIM2",               "DIMMER",   "DIMMER",   "dimmer",     0,   255),
        new("dim_virtual",  "Virtual Dimmer",             "DIM_VIRTUAL",        "DIMMER",   "DIMMER",   "dimmer",     0,   255),
        new("dim_fine",     "Dimmer Fine",                "DIM_FINE",           "DIMMER",   "DIMMER",   "dimmer",     0,   0),
        new("dim_curve",    "Dimmer Curve",               "CURVE",              "DIMMER",   "DIMMER",   "dimmer",     0,   0),
        new("dim_speed",    "Dimmer Speed",               "DIMMERMSPEED",       "DIMMER",   "DIMMER",   "dimmer",     0,   0),

        // 2. Position & Movement
        new("pan",          "Pan",                        "PAN",                "POSITION", "POSITION", "position",   128, 128),
        new("pan_fine",     "Pan Fine",                   "PAN_FINE",           "POSITION", "POSITION", "position",   0,   0),
        new("tilt",         "Tilt",                       "TILT",               "POSITION", "POSITION", "position",   128, 128),
        new("tilt_fine",    "Tilt Fine",                  "TILT_FINE",          "POSITION", "POSITION", "position",   0,   0),
        new("pos_speed",    "Position Speed / P/T Speed", "POSITIONMSPEED",     "POSITION", "POSITION", "position",   0,   0),
        new("pos_mode",     "Position Mode",              "POSITIONMODE",       "POSITION", "POSITION", "position",   0,   0),
        new("xyz_x",        "XYZ Stage X",                "XYZ_X",              "POSITION", "POSITION", "position",   128, 128),
        new("xyz_y",        "XYZ Stage Y",                "XYZ_Y",              "POSITION", "POSITION", "position",   128, 128),
        new("xyz_z",        "XYZ Stage Z",                "XYZ_Z",              "POSITION", "POSITION", "position",   128, 128),
        new("pan_rotate",   "Pan Rotate",                 "PANROTATE",          "POSITION", "POSITION", "position",   0,   0),
        new("tilt_rotate",  "Tilt Rotate",                "TILTROTATE",         "POSITION", "POSITION", "position",   0,   0),

        // 3. Color
        new("color_r",      "Color R / Red",              "COLORRGB1",          "COLORRGB", "COLOR",    "color",      255, 255),
        new("color_g",      "Color G / Green",            "COLORRGB2",          "COLORRGB", "COLOR",    "color",      255, 255),
        new("color_b",      "Color B / Blue",             "COLORRGB3",          "COLORRGB", "COLOR",    "color",      255, 255),
        new("color_w",      "Color W / White",            "COLORRGB4",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_a",      "Color Amber",                "COLORRGB5",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_uv",     "Color UV",                   "COLORRGB6",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_lime",   "Color Lime",                 "COLORRGB7",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_c",      "Color Cyan",                 "COLORRGB8",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_m",      "Color Magenta",              "COLORRGB9",          "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_y",      "Color Yellow",               "COLORRGB10",         "COLORRGB", "COLOR",    "color",      0,   0),
        new("color_wheel1", "Color Wheel 1",              "COLOR1",             "COLOR1",   "COLOR",    "color",      0,   0),
        new("color_wheel2", "Color Wheel 2",              "COLOR2",             "COLOR2",   "COLOR",    "color",      0,   0),
        new("cto",          "CTO / Warm Temp",            "CTO",                "COLORMIX", "COLOR",    "color",      0,   0),
        new("ctb",          "CTB / Cool Temp",            "CTB",                "COLORMIX", "COLOR",    "color",      0,   0),
        new("colormixmode", "Color Mix Mode",             "COLORMIXMODE",       "COLORMIX", "COLOR",    "color",      0,   0),
        new("color_macro",  "Color Macros",               "COLORMACROS",        "COLOR1",   "COLOR",    "color",      0,   0),

        // 4. Prism (1-4 + Pos/Rot + Comb)
        new("prism1",       "Prism 1",                    "PRISMA1",            "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism1_pos",   "Prism 1 Pos / Rotate",       "PRISMA1_POS",        "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism2",       "Prism 2",                    "PRISMA2",            "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism2_pos",   "Prism 2 Pos / Rotate",       "PRISMA2_POS",        "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism3",       "Prism 3",                    "PRISMA3",            "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism3_pos",   "Prism 3 Pos / Rotate",       "PRISMA3_POS",        "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism4",       "Prism 4",                    "PRISMA4",            "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism4_pos",   "Prism 4 Pos / Rotate",       "PRISMA4_POS",        "BEAM1",    "BEAM",     "prism",      0,   0),
        new("prism_comb",   "Prism Combination / Macro",  "PRISMACOMB",         "BEAM1",    "BEAM",     "prism",      0,   0),

        // 5. Gobo & Animation
        new("gobo1",        "Gobo 1",                     "GOBO1",              "GOBO1",    "GOBO",     "gobo",       0,   0),
        new("gobo1_pos",    "Gobo 1 Pos / Rotate",        "GOBO1_POS",          "GOBO1",    "GOBO",     "gobo",       0,   0),
        new("gobo2",        "Gobo 2",                     "GOBO2",              "GOBO2",    "GOBO",     "gobo",       0,   0),
        new("gobo2_pos",    "Gobo 2 Pos / Rotate",        "GOBO2_POS",          "GOBO2",    "GOBO",     "gobo",       0,   0),
        new("gobo3",        "Gobo 3",                     "GOBO3",              "GOBO3",    "GOBO",     "gobo",       0,   0),
        new("gobo3_pos",    "Gobo 3 Pos / Rotate",        "GOBO3_POS",          "GOBO3",    "GOBO",     "gobo",       0,   0),
        new("anim_wheel",   "Animation Wheel",            "ANIMATIONWHEEL",     "GOBO3",    "GOBO",     "gobo",       0,   0),
        new("anim_pos",     "Animation Pos / Rotate",     "ANIMATIONWHEEL_POS", "GOBO3",    "GOBO",     "gobo",       0,   0),

        // 6. Beam, Shutter & Optics
        new("shutter",      "Shutter",                    "SHUTTER",            "SHUTTER",  "BEAM",     "beam",       0,   0),
        new("strobe",       "Strobe",                     "STROBE",             "SHUTTER",  "BEAM",     "beam",       0,   0),
        new("iris",         "Iris",                       "IRIS",               "BEAM1",    "BEAM",     "beam",       0,   0),
        new("zoom",         "Zoom",                       "ZOOM",               "FOCUS",    "FOCUS",    "beam",       128, 128),
        new("focus",        "Focus",                      "FOCUS",              "FOCUS",    "FOCUS",    "beam",       128, 128),
        new("frost1",       "Frost 1",                    "FROST",              "BEAM1",    "BEAM",     "beam",       0,   0),
        new("frost2",       "Frost 2",                    "FROST2",             "BEAM1",    "BEAM",     "beam",       0,   0),
        new("beamshaper",   "Beam Shaper",                "BEAMSHAPER",         "BEAM1",    "BEAM",     "beam",       0,   0),

        // 7. Shapers / Framing
        new("blade1a",      "Blade 1A",                   "BLADE1A",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade1b",      "Blade 1B",                   "BLADE1B",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade2a",      "Blade 2A",                   "BLADE2A",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade2b",      "Blade 2B",                   "BLADE2B",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade3a",      "Blade 3A",                   "BLADE3A",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade3b",      "Blade 3B",                   "BLADE3B",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade4a",      "Blade 4A",                   "BLADE4A",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("blade4b",      "Blade 4B",                   "BLADE4B",            "SHAPER",   "SHAPERS",  "shapers",    0,   0),
        new("shaper_rot",   "Shaper Rotate",              "SHAPERROT",          "SHAPER",   "SHAPERS",  "shapers",    0,   0),

        // 8. Control & Lamp
        new("lamp_control", "Lamp Control",               "LAMPCONTROL",        "CONTROL",  "CONTROL",  "control",    0,   0),
        new("reset",        "Fixture Reset",              "FIXTUREGLOBALRESET", "CONTROL",  "CONTROL",  "control",    0,   0),
        new("pt_reset",     "Pan / Tilt Reset",           "PANTILTRESET",       "CONTROL",  "CONTROL",  "control",    0,   0),
        new("color_reset",  "Color Reset",                "COLORRESET",         "CONTROL",  "CONTROL",  "control",    0,   0),
        new("gobo_reset",   "Gobo Reset",                 "GOBORESET",          "CONTROL",  "CONTROL",  "control",    0,   0),
        new("beam_reset",   "Beam Reset",                 "BEAMRESET",          "CONTROL",  "CONTROL",  "control",    0,   0),
        new("control",      "Control / Function",         "CONTROL",            "CONTROL",  "CONTROL",  "control",    0,   0),
        new("macro",        "Macro / Auto Program",       "MACRO",              "CONTROL",  "CONTROL",  "control",    0,   0),
        new("dummy",        "None / Dummy",               "DUMMY",              "CONTROL",  "CONTROL",  "control",    0,   0),

        // 9. Atmosphere & SFX (Fan & Haze)
        new("haze",         "Haze",                       "HAZE",               "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("fan",          "Fan / Blower",               "FAN",                "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("fan2",         "Fan 2 / Cooling",            "FAN2",               "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("fog",          "Fog / Smoke",                "FOG",                "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("co2",          "CO2 Jet",                    "CO2",                "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("spark",        "Cold Spark / Pyro",          "SPARK",              "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("bubble",       "Bubble",                     "BUBBLE",             "CONTROL",  "CONTROL",  "atmosphere", 0,   0),
        new("snow",         "Snow",                       "SNOW",               "CONTROL",  "CONTROL",  "atmosphere", 0,   0),

        // 10. Other / Custom
        new("raw",          "Raw DMX",                    "RAW",                "CONTROL",  "CONTROL",  "other",      0,   0),
        new("reserved",     "Reserved",                   "RESERVED",           "CONTROL",  "CONTROL",  "other",      0,   0),
    ];

    private static readonly Dictionary<string, AttributeDefinition> ByKey =
        All.ToDictionary(a => a.Key, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, AttributeDefinition> ByMa2Id =
        All.ToDictionary(a => a.Ma2Id, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, AttributeDefinition> ByLabel =
        All.ToDictionary(a => a.Label, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string> CommonAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dim"] = "dimmer",
        ["intensity"] = "dimmer",
        ["master_dimmer"] = "dimmer",
        ["masterdimmer"] = "dimmer",
        ["dimmer_fine"] = "dim_fine",
        ["dimfine"] = "dim_fine",
        ["intensity_fine"] = "dim_fine",
        ["dimmer_16bit"] = "dim_fine",
        ["dim_16bit"] = "dim_fine",
        ["dimmer_speed"] = "dim_speed",
        ["dimspeed"] = "dim_speed",
        ["dimmer_curve"] = "dim_curve",
        ["curve"] = "dim_curve",

        ["pan_coarse"] = "pan",
        ["x"] = "pan",
        ["pan_low"] = "pan_fine",
        ["panfine"] = "pan_fine",
        ["pan_16bit"] = "pan_fine",
        ["x_fine"] = "pan_fine",
        ["tilt_coarse"] = "tilt",
        ["y"] = "tilt",
        ["tilt_low"] = "tilt_fine",
        ["tiltfine"] = "tilt_fine",
        ["tilt_16bit"] = "tilt_fine",
        ["y_fine"] = "tilt_fine",
        ["pt_speed"] = "pos_speed",
        ["pan_tilt_speed"] = "pos_speed",
        ["pantiltspeed"] = "pos_speed",
        ["position_speed"] = "pos_speed",
        ["xy_speed"] = "pos_speed",
        ["vector_speed"] = "pos_speed",

        ["red"] = "color_r",
        ["r"] = "color_r",
        ["green"] = "color_g",
        ["g"] = "color_g",
        ["blue"] = "color_b",
        ["b"] = "color_b",
        ["white"] = "color_w",
        ["w"] = "color_w",
        ["amber"] = "color_a",
        ["a"] = "color_a",
        ["uv"] = "color_uv",
        ["lime"] = "color_lime",
        ["cyan"] = "color_c",
        ["c"] = "color_c",
        ["magenta"] = "color_m",
        ["m"] = "color_m",
        ["yellow"] = "color_y",
        ["y_color"] = "color_y",
        ["color"] = "color_wheel1",
        ["color1"] = "color_wheel1",
        ["color_wheel"] = "color_wheel1",
        ["color2"] = "color_wheel2",
        ["color_temp"] = "cto",
        ["colormacros"] = "color_macro",
        ["color_macros"] = "color_macro",
        ["color_mix_mode"] = "colormixmode",

        ["prism"] = "prism1",
        ["prisma"] = "prism1",
        ["prisma1"] = "prism1",
        ["prism_rot"] = "prism1_pos",
        ["prism_rotate"] = "prism1_pos",
        ["prism1_rot"] = "prism1_pos",
        ["prisma1_pos"] = "prism1_pos",
        ["prisma2"] = "prism2",
        ["prism2_rot"] = "prism2_pos",
        ["prisma2_pos"] = "prism2_pos",
        ["prisma3"] = "prism3",
        ["prism3_rot"] = "prism3_pos",
        ["prisma3_pos"] = "prism3_pos",
        ["prisma4"] = "prism4",
        ["prism4_rot"] = "prism4_pos",
        ["prisma4_pos"] = "prism4_pos",
        ["prism_macro"] = "prism_comb",
        ["prismacomb"] = "prism_comb",

        ["gobo"] = "gobo1",
        ["gobo_wheel"] = "gobo1",
        ["gobo_wheel_1"] = "gobo1",
        ["gobo_rot"] = "gobo1_pos",
        ["gobo_rotate"] = "gobo1_pos",
        ["gobo1_rot"] = "gobo1_pos",
        ["gobo2_rot"] = "gobo2_pos",
        ["gobo3_rot"] = "gobo3_pos",
        ["animation"] = "anim_wheel",
        ["animation_wheel"] = "anim_wheel",
        ["animation_rot"] = "anim_pos",
        ["animationwheel"] = "anim_wheel",
        ["animationwheel_pos"] = "anim_pos",

        ["shutter_strobe"] = "strobe",
        ["strobe_shutter"] = "strobe",
        ["frost"] = "frost1",
        ["beam_shaper"] = "beamshaper",
        ["shaper_rotate"] = "shaper_rot",
        ["shaperrot"] = "shaper_rot",

        ["lamp"] = "lamp_control",
        ["lampcontrol"] = "lamp_control",
        ["fixture_reset"] = "reset",
        ["fixtureglobalreset"] = "reset",
        ["pan_tilt_reset"] = "pt_reset",
        ["pantiltreset"] = "pt_reset",
        ["auto"] = "macro",
        ["auto_program"] = "macro",
        ["effect"] = "macro",
        ["function"] = "control",
        ["none"] = "dummy",
        ["unused"] = "dummy",
        ["empty"] = "dummy",
        ["blank"] = "dummy",
        ["nc"] = "dummy",

        ["blower"] = "fan",
        ["fan_speed"] = "fan",
        ["smoke"] = "fog",
        ["fogger"] = "fog",
        ["pyro"] = "spark",
        ["cold_spark"] = "spark",
        ["raw_dmx"] = "raw",
    };

    public static AttributeDefinition Dummy => ByKey["dummy"];

    public static AttributeDefinition? FindExact(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        return ByKey.TryGetValue(key.Trim(), out var def) ? def : null;
    }

    /// <summary>
    /// Resolves a raw Gemini attrKey (or MA2 ID / common alias) strictly into an ATTRIBUTE_LIBRARY entry.
    /// </summary>
    public static (AttributeDefinition Attr, bool ExactMatch) Resolve(string? rawAttrKey, string? manualLabel = null)
    {
        var candidate = (rawAttrKey ?? string.Empty).Trim();

        if (ByKey.TryGetValue(candidate, out var byKey))
            return (byKey, true);

        if (ByMa2Id.TryGetValue(candidate, out var byId))
            return (byId, false);

        if (ByLabel.TryGetValue(candidate, out var byLabel))
            return (byLabel, false);

        var normalized = NormalizeToken(candidate);
        if (ByKey.TryGetValue(normalized, out var byNormKey))
            return (byNormKey, false);

        if (CommonAliases.TryGetValue(normalized, out var aliasKey) && ByKey.TryGetValue(aliasKey, out var aliased))
            return (aliased, false);

        // Fallback heuristic from manualLabel only when Gemini emitted an invalid/unknown attrKey
        if (!string.IsNullOrWhiteSpace(manualLabel))
        {
            var labelNorm = NormalizeToken(manualLabel);
            if (ByKey.TryGetValue(labelNorm, out var lblKey))
                return (lblKey, false);
            if (CommonAliases.TryGetValue(labelNorm, out var lblAlias) && ByKey.TryGetValue(lblAlias, out var lblDef))
                return (lblDef, false);
        }

        return (Dummy, false);
    }

    public static string BuildPromptCatalog()
    {
        var sb = new StringBuilder();
        foreach (var item in All)
        {
            sb.AppendLine($"- key: \"{item.Key}\" | label: \"{item.Label}\" | ma2Id: \"{item.Ma2Id}\" | cat: {item.Category} | def: {item.DefaultVal} | hl: {item.HighlightVal}");
        }
        return sb.ToString();
    }

    private static string NormalizeToken(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var sb = new StringBuilder(input.Length);
        bool lastUnderscore = false;
        foreach (char c in input.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                lastUnderscore = false;
            }
            else if (!lastUnderscore && sb.Length > 0)
            {
                sb.Append('_');
                lastUnderscore = true;
            }
        }
        return sb.ToString().TrimEnd('_');
    }
}

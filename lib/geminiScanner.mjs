import { ATTRIBUTE_LIBRARY, buildPromptCatalog, findExactAttr, resolveAttr } from './attributeLibrary.mjs';

export const GEMINI_MODEL = 'gemini-2.5-flash';
const GEMINI_ENDPOINT = `https://generativelanguage.googleapis.com/v1beta/models/${GEMINI_MODEL}:generateContent`;

const ALLOWED_MIME_TYPES = new Set([
  'image/jpeg',
  'image/png',
  'image/webp',
  'image/gif',
  'image/heic',
  'image/heif',
]);

export class ScanApiError extends Error {
  constructor(statusCode, code, message) {
    super(message);
    this.statusCode = statusCode;
    this.code = code;
  }
}

export function getGeminiApiKey() {
  const key = (process.env.GEMINI_API_KEY || '').trim();
  if (!key || key.toLowerCase() === 'your_gemini_api_key_here') {
    return null;
  }
  return key;
}

export function normalizeMimeType(rawMime, fileName) {
  let candidate = String(rawMime || '').split(';')[0].trim().toLowerCase();
  if (candidate === 'image/jpg') candidate = 'image/jpeg';
  if (ALLOWED_MIME_TYPES.has(candidate)) return candidate;

  const lowerName = String(fileName || '').toLowerCase();
  if (lowerName.endsWith('.jpg') || lowerName.endsWith('.jpeg')) return 'image/jpeg';
  if (lowerName.endsWith('.png')) return 'image/png';
  if (lowerName.endsWith('.webp')) return 'image/webp';
  if (lowerName.endsWith('.gif')) return 'image/gif';
  if (lowerName.endsWith('.heic')) return 'image/heic';
  if (lowerName.endsWith('.heif')) return 'image/heif';

  throw new ScanApiError(400, 'UNSUPPORTED_IMAGE_FORMAT', 'Format gambar harus JPG, PNG, WEBP, GIF, atau HEIC.');
}

function buildGeminiPayload(base64Image, mimeType, fileName, userHint) {
  const catalogText = buildPromptCatalog();

  const systemPrompt = `You are an expert grandMA2 lighting console engineer and DMX fixture library specialist.
Your task is to read a photograph or screenshot of a lighting fixture manual book's DMX channel table and extract a complete, accurate Structured JSON profile mapped strictly to the grandMA2 ATTRIBUTE_LIBRARY below.

AVAILABLE ATTRIBUTE_LIBRARY KEYS:
${catalogText}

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
   - For pure continuous 0-255 linear channels without sub-ranges (like Pan, Tilt, Fine, or simple 0-100% Dimmer), use [].
7. "physFrom" & "physTo" (grandMA2 ChannelFunction physical range):
   - For "pan": extract total rotation angle if printed in manual and center symmetrically around 0° (e.g., 540° -> physFrom: -270, physTo: 270; 630° -> -315..315; 360° -> -180..180). Default if unspecified: -270 and 270.
   - For "tilt": extract total tilt angle if printed and center symmetrically around 0° (e.g., 270° -> physFrom: -135, physTo: 135; 250° -> -125..125; 180° -> -90..90). Default if unspecified: -135 and 135.
   - For all other attributes: use physFrom: 0, physTo: 1.
8. "confidence": Integer 0-100 indicating how legible and certain the extraction is.
9. Multi-Instance / Per-Block Fixture Detection ("isMultiInstance", "blockCount", "mainChannelCount", "cellChannelCount"):
   - If the DMX table has repeating identical cell/pixel/zone blocks (such as LED Bar RGB1..RGB8, Matrix, Sunstrip Dim1..10, or Moving Wash with global Main channels + Ring/Zone RGBW blocks):
     * Set "isMultiInstance": true, "blockCount": number of repeating blocks (>= 2), "mainChannelCount": count of leading global/main channels (0 if none), "cellChannelCount": channels per single block (>= 1).
     * Still emit ALL expanded sequential channels (Main + Block 1..N) in "channels".
   - Otherwise set "isMultiInstance": false, "blockCount": 1, "mainChannelCount": 0, "cellChannelCount": 0.`;

  let userText = 'Extract the DMX channel table from this lighting fixture manual book image into the required JSON schema.';
  if (fileName) userText += ` Uploaded filename: "${fileName}".`;
  if (userHint) userText += ` User mode/note hint: "${userHint}".`;

  return {
    systemInstruction: {
      parts: [{ text: systemPrompt }],
    },
    contents: [
      {
        role: 'user',
        parts: [
          { text: userText },
          {
            inlineData: {
              mimeType,
              data: base64Image,
            },
          },
        ],
      },
    ],
    generationConfig: {
      temperature: 0.1,
      responseMimeType: 'application/json',
      thinkingConfig: {
        thinkingBudget: 1024,
      },
      responseSchema: {
        type: 'OBJECT',
        properties: {
          fixtureName: { type: 'STRING' },
          shortName: { type: 'STRING' },
          manufacturer: { type: 'STRING' },
          modeName: { type: 'STRING' },
          confidence: { type: 'INTEGER' },
          notes: { type: 'STRING' },
          isMultiInstance: { type: 'BOOLEAN' },
          blockCount: { type: 'INTEGER' },
          mainChannelCount: { type: 'INTEGER' },
          cellChannelCount: { type: 'INTEGER' },
          channels: {
            type: 'ARRAY',
            items: {
              type: 'OBJECT',
              properties: {
                channelNumber: { type: 'INTEGER' },
                manualLabel: { type: 'STRING' },
                attrKey: { type: 'STRING' },
                is16Bit: { type: 'BOOLEAN' },
                fineCh: { type: 'INTEGER' },
                defaultVal: { type: 'INTEGER' },
                highlightVal: { type: 'INTEGER' },
                physFrom: { type: 'NUMBER' },
                physTo: { type: 'NUMBER' },
                ranges: {
                  type: 'ARRAY',
                  items: {
                    type: 'OBJECT',
                    properties: {
                      name: { type: 'STRING' },
                      from: { type: 'INTEGER' },
                      to: { type: 'INTEGER' },
                    },
                    required: ['name', 'from', 'to'],
                  },
                },
              },
              required: [
                'channelNumber',
                'manualLabel',
                'attrKey',
                'is16Bit',
                'fineCh',
                'defaultVal',
                'highlightVal',
                'physFrom',
                'physTo',
                'ranges',
              ],
            },
          },
        },
        required: ['fixtureName', 'shortName', 'channels'],
      },
    },
  };
}

function stripMarkdownCodeFence(text) {
  if (!text.startsWith('```')) return text;
  const lines = text.split('\n');
  if (lines.length <= 2) return text.replace(/`/g, '').trim();
  const start = lines[0].startsWith('```') ? 1 : 0;
  const end = lines[lines.length - 1].trim().startsWith('```') ? lines.length - 1 : lines.length;
  return lines.slice(start, end).join('\n').trim();
}

function clampInt(val, min, max, fallback) {
  const n = Number(val);
  if (!Number.isFinite(n)) return fallback;
  return Math.max(min, Math.min(max, Math.round(n)));
}

function sanitizeShortName(rawShort, fixtureName) {
  const clean = (s) => String(s || '').toUpperCase().replace(/[^A-Z0-9]/g, '');
  let result = clean(rawShort);
  if (!result) result = clean(fixtureName);
  if (!result) return 'SCAN1';
  return result.slice(0, 8);
}

function cleanFilenameToFixtureName(fileName) {
  if (!fileName) return '';
  return String(fileName).replace(/\.[^.]+$/, '').replace(/[_-]+/g, ' ').trim();
}

function normalizePhysRange(attrKey, rawFrom, rawTo) {
  const defFrom = attrKey === 'pan' ? -270 : attrKey === 'tilt' ? -135 : 0;
  const defTo = attrKey === 'pan' ? 270 : attrKey === 'tilt' ? 135 : 1;

  if (rawFrom === null || rawFrom === undefined || rawTo === null || rawTo === undefined) {
    return { physFrom: defFrom, physTo: defTo };
  }

  const f = Number(rawFrom);
  const t = Number(rawTo);
  if (!Number.isFinite(f) || !Number.isFinite(t)) {
    return { physFrom: defFrom, physTo: defTo };
  }

  if (attrKey === 'pan' || attrKey === 'tilt') {
    if (Math.abs(f - t) < 0.0001 || (f === 0 && t === 1)) {
      return { physFrom: defFrom, physTo: defTo };
    }
    if (f === 0 && t > 1 && t <= 720) {
      return { physFrom: -t / 2, physTo: t / 2 };
    }
    return { physFrom: f, physTo: t };
  }

  if (Math.abs(f - t) < 0.0001) {
    return { physFrom: defFrom, physTo: defTo };
  }

  return { physFrom: f, physTo: t };
}

function normalizeRanges(rawRanges, chNum, warnings) {
  if (!Array.isArray(rawRanges) || rawRanges.length === 0) return [];

  const cleaned = rawRanges.map((r, idx) => {
    let from = clampInt(r?.from, 0, 255, 0);
    let to = clampInt(r?.to, 0, 255, from);
    if (from > to) [from, to] = [to, from];
    const name = String(r?.name || '').trim() || `Range ${idx + 1}`;
    return { name, from, to };
  });

  cleaned.sort((a, b) => (a.from - b.from) || (a.to - b.to));

  for (let i = 1; i < cleaned.length; i++) {
    if (cleaned[i].from <= cleaned[i - 1].to) {
      warnings.push(
        `CH ${String(chNum).padStart(2, '0')}: rentang '${cleaned[i - 1].name}' (${cleaned[i - 1].from}-${cleaned[i - 1].to}) dan '${cleaned[i].name}' (${cleaned[i].from}-${cleaned[i].to}) tumpang tindih; periksa di Range Drawer.`
      );
      break;
    }
  }

  return cleaned;
}

function reconcile16BitPairs(channels, warnings) {
  const total = channels.length;
  const claimedFineTargets = new Set();

  for (const ch of channels) {
    if (!ch.is16Bit || !ch.fineCh) {
      ch.is16Bit = false;
      ch.fineCh = null;
      continue;
    }

    const fineNum = ch.fineCh;
    if (fineNum < 1 || fineNum > total || fineNum === ch.channelNumber || claimedFineTargets.has(fineNum)) {
      warnings.push(`CH ${String(ch.channelNumber).padStart(2, '0')}: target Fine 16-bit CH ${fineNum} tidak valid/duplikat, dilepas.`);
      ch.is16Bit = false;
      ch.fineCh = null;
      continue;
    }

    claimedFineTargets.add(fineNum);
    const partner = channels[fineNum - 1];
    partner.isFinePartner = true;
    partner.is16Bit = false;
    partner.fineCh = null;

    const expectedFineMap = {
      pan: 'pan_fine',
      tilt: 'tilt_fine',
      dimmer: 'dim_fine',
    };
    const expectedFineKey = expectedFineMap[ch.attrKey];
    if (expectedFineKey && (partner.attrKey === ch.attrKey || partner.attrKey === 'dummy' || partner.attrKey === 'raw')) {
      const fineDef = findExactAttr(expectedFineKey);
      if (fineDef) {
        partner.attrKey = fineDef.key;
        partner.ma2Id = fineDef.ma2Id;
      }
    }
  }

  const fineToCoarse = {
    pan_fine: 'pan',
    tilt_fine: 'tilt',
    dim_fine: 'dimmer',
  };

  for (const fineCh of channels) {
    const coarseKey = fineToCoarse[fineCh.attrKey];
    if (!coarseKey) continue;

    fineCh.isFinePartner = true;
    fineCh.is16Bit = false;
    fineCh.fineCh = null;

    if (claimedFineTargets.has(fineCh.channelNumber)) continue;

    const candidates = channels
      .filter((c) => c.attrKey === coarseKey && !c.is16Bit && c.channelNumber !== fineCh.channelNumber)
      .sort((a, b) => {
        const aBefore = a.channelNumber < fineCh.channelNumber ? 0 : 1;
        const bBefore = b.channelNumber < fineCh.channelNumber ? 0 : 1;
        if (aBefore !== bBefore) return aBefore - bBefore;
        return Math.abs(a.channelNumber - fineCh.channelNumber) - Math.abs(b.channelNumber - fineCh.channelNumber);
      });

    const coarseCandidate = candidates[0];
    if (coarseCandidate) {
      claimedFineTargets.add(fineCh.channelNumber);
      coarseCandidate.is16Bit = true;
      coarseCandidate.fineCh = fineCh.channelNumber;
    }
  }
}

export function normalizeExtraction(raw, fileName = '') {
  const warnings = [];
  let rawChannels = Array.isArray(raw?.channels) ? raw.channels : [];
  if (rawChannels.length === 0) {
    throw new ScanApiError(422, 'NO_CHANNELS_FOUND', 'Gemini tidak menemukan baris channel DMX pada gambar yang diunggah. Pastikan tabel DMX terlihat jelas.');
  }

  if (rawChannels.length > 512) {
    warnings.push(`Jumlah channel (${rawChannels.length}) melebihi 512 DMX Universe, dipotong ke 512.`);
    rawChannels = rawChannels.slice(0, 512);
  }

  const nums = rawChannels.map((c) => Number(c?.channelNumber));
  const allHavePositiveDistinct =
    nums.every((n) => Number.isInteger(n) && n >= 1) &&
    new Set(nums).size === nums.length;

  const ordered = allHavePositiveDistinct
    ? [...rawChannels].sort((a, b) => Number(a.channelNumber) - Number(b.channelNumber))
    : [...rawChannels];

  const oldToNew = new Map();
  ordered.forEach((c, i) => {
    const newNum = i + 1;
    const origNum = Number(c?.channelNumber);
    oldToNew.set(allHavePositiveDistinct && origNum >= 1 ? origNum : newNum, newNum);
  });

  const channels = ordered.map((src, i) => {
    const chNum = i + 1;
    const manualLabel = String(src?.manualLabel || '').trim();
    const { attr, exact } = resolveAttr(src?.attrKey, manualLabel);

    if (!exact && src?.attrKey && attr.key === 'dummy' && String(src.attrKey).trim().toLowerCase() !== 'dummy') {
      warnings.push(`CH ${String(chNum).padStart(2, '0')} (${manualLabel || src.attrKey}): attribute '${src.attrKey}' tidak dikenali, dipetakan ke DUMMY.`);
    }

    const defaultVal = clampInt(src?.defaultVal, 0, 255, attr.def);
    const highlightVal = clampInt(src?.highlightVal, 0, 255, attr.hl);

    let mappedFine = null;
    const rawFine = Number(src?.fineCh);
    if (src?.is16Bit && Number.isInteger(rawFine) && rawFine >= 1) {
      if (oldToNew.has(rawFine)) mappedFine = oldToNew.get(rawFine);
      else if (rawFine <= ordered.length) mappedFine = rawFine;
    }

    const is16Bit = Boolean(src?.is16Bit && mappedFine && mappedFine !== chNum);
    const { physFrom, physTo } = normalizePhysRange(attr.key, src?.physFrom, src?.physTo);
    return {
      channelNumber: chNum,
      manualLabel: manualLabel || attr.label,
      attrKey: attr.key,
      ma2Id: attr.ma2Id,
      is16Bit,
      fineCh: is16Bit ? mappedFine : null,
      isFinePartner: attr.key.endsWith('_fine'),
      defaultVal,
      highlightVal,
      physFrom,
      physTo,
      ranges: normalizeRanges(src?.ranges, chNum, warnings),
    };
  });

  reconcile16BitPairs(channels, warnings);

  const fallbackName = cleanFilenameToFixtureName(fileName);
  const fixtureName = String(raw?.fixtureName || '').trim() || fallbackName || 'Scanned DMX Fixture';
  const shortName = sanitizeShortName(raw?.shortName, fixtureName);
  const manufacturer = String(raw?.manufacturer || '').trim() || 'Generic';
  const modeName = String(raw?.modeName || '').trim() || `${channels.length}Ch AI Scan`;
  const confidence = clampInt(raw?.confidence, 1, 100, 92);

  const rawMainCount = Number.isInteger(Number(raw?.mainChannelCount)) ? Number(raw.mainChannelCount) : 0;
  const rawBlockCount = Number.isInteger(Number(raw?.blockCount)) ? Number(raw.blockCount) : 1;
  const rawCellCount = Number.isInteger(Number(raw?.cellChannelCount)) ? Number(raw.cellChannelCount) : 0;
  const validMultiInstance = raw?.isMultiInstance === true
    && rawMainCount >= 0
    && rawCellCount >= 1
    && rawBlockCount >= 2
    && rawMainCount + rawBlockCount * rawCellCount <= channels.length;

  return {
    success: true,
    model: GEMINI_MODEL,
    fixtureName,
    shortName,
    manufacturer,
    modeName,
    confidence,
    notes: String(raw?.notes || '').trim(),
    warnings,
    isMultiInstance: validMultiInstance,
    blockCount: validMultiInstance ? rawBlockCount : 1,
    mainChannelCount: validMultiInstance ? rawMainCount : channels.length,
    cellChannelCount: validMultiInstance ? rawCellCount : 0,
    channels,
  };
}

export async function scanManualWithGemini({ base64Image, mimeType, fileName, userHint, apiKey }) {
  if (!base64Image) {
    throw new ScanApiError(400, 'EMPTY_IMAGE', 'Data gambar kosong.');
  }
  if (!apiKey) {
    throw new ScanApiError(503, 'MISSING_API_KEY', 'GEMINI_API_KEY belum diisi di Environment Variables Vercel.');
  }

  const payload = buildGeminiPayload(base64Image, mimeType, fileName, userHint);

  let response;
  try {
    response = await fetch(GEMINI_ENDPOINT, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'x-goog-api-key': apiKey,
      },
      body: JSON.stringify(payload),
    });
  } catch (err) {
    throw new ScanApiError(502, 'GEMINI_NETWORK_ERROR', `Gagal menghubungi Gemini Vision API: ${err?.message || 'Network error'}`);
  }

  const bodyText = await response.text();
  if (!response.ok) {
    let errMsg = `HTTP ${response.status}`;
    let errStatus = '';
    try {
      const parsedErr = JSON.parse(bodyText);
      errMsg = parsedErr?.error?.message || errMsg;
      errStatus = parsedErr?.error?.status || '';
    } catch {
      // ignore non-json error body
    }

    if (response.status === 401 || response.status === 403 || errStatus === 'PERMISSION_DENIED') {
      throw new ScanApiError(401, 'INVALID_API_KEY', 'GEMINI_API_KEY tidak valid atau tidak memiliki izin untuk Gemini API.');
    }
    if (response.status === 429 || errStatus === 'RESOURCE_EXHAUSTED') {
      throw new ScanApiError(429, 'RATE_LIMITED', 'Kuota / rate limit Gemini Vision API tercapai. Tunggu sebentar lalu coba lagi.');
    }
    throw new ScanApiError(response.status >= 500 ? 502 : 400, 'GEMINI_API_ERROR', `Gemini API error: ${errMsg}`);
  }

  let data;
  try {
    data = JSON.parse(bodyText);
  } catch {
    throw new ScanApiError(502, 'INVALID_AI_JSON', 'Respon dari Gemini API bukan JSON yang valid.');
  }

  const candidates = data?.candidates;
  if (!Array.isArray(candidates) || candidates.length === 0) {
    const blockReason = data?.promptFeedback?.blockReason;
    if (blockReason) {
      throw new ScanApiError(422, 'GEMINI_BLOCKED', `Gambar ditolak oleh safety filter Gemini (${blockReason}).`);
    }
    throw new ScanApiError(502, 'EMPTY_AI_RESPONSE', 'Gemini tidak mengembalikan hasil analisis.');
  }

  const first = candidates[0];
  if (first?.finishReason === 'SAFETY') {
    throw new ScanApiError(422, 'GEMINI_BLOCKED', 'Analisis dihentikan oleh filter keamanan Gemini.');
  }

  const parts = first?.content?.parts;
  if (!Array.isArray(parts)) {
    throw new ScanApiError(502, 'EMPTY_AI_RESPONSE', 'Respon Gemini tidak berisi konten JSON.');
  }

  const rawJsonText = stripMarkdownCodeFence(
    parts
      .filter((p) => !p?.thought && typeof p?.text === 'string')
      .map((p) => p.text)
      .join('')
      .trim()
  );

  if (!rawJsonText) {
    throw new ScanApiError(502, 'EMPTY_AI_RESPONSE', 'Output JSON dari Gemini kosong.');
  }

  let parsedExtraction;
  try {
    parsedExtraction = JSON.parse(rawJsonText);
  } catch (err) {
    throw new ScanApiError(502, 'INVALID_AI_JSON', `Gagal mem-parsing JSON terstruktur dari Gemini: ${err?.message || 'Invalid JSON'}`);
  }

  return normalizeExtraction(parsedExtraction, fileName);
}

export const ATTRIBUTE_COUNT = ATTRIBUTE_LIBRARY.length;

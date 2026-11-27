import { ScanApiError, getGeminiApiKey, normalizeMimeType, scanManualWithGemini } from '../lib/geminiScanner.mjs';

const MAX_IMAGE_BYTES = 15 * 1024 * 1024;

function splitDataUrl(input) {
  if (!input.startsWith('data:')) return { base64: input, mime: null };
  const commaIdx = input.indexOf(',');
  if (commaIdx < 0) return { base64: input, mime: null };
  const header = input.slice(5, commaIdx);
  const mime = header.split(';')[0].trim();
  return { base64: input.slice(commaIdx + 1), mime };
}

export async function POST(request) {
  try {
    const apiKey = getGeminiApiKey();
    if (!apiKey) {
      return Response.json(
        {
          success: false,
          code: 'MISSING_API_KEY',
          error: 'GEMINI_API_KEY belum diisi di Environment Variables (Settings → Environment Variables di Vercel, atau .env lokal).',
        },
        { status: 503 }
      );
    }

    const contentType = (request.headers.get('content-type') || '').toLowerCase();
    let base64Image = '';
    let mimeType = '';
    let fileName = '';
    let userHint = '';

    if (contentType.includes('multipart/form-data')) {
      const formData = await request.formData();
      const file = formData.get('image') || formData.get('file');
      if (!file || typeof file !== 'object' || typeof file.arrayBuffer !== 'function' || file.size === 0) {
        throw new ScanApiError(400, 'MISSING_IMAGE', "Unggah file foto tabel DMX pada field 'image'.");
      }
      if (file.size > MAX_IMAGE_BYTES) {
        throw new ScanApiError(413, 'IMAGE_TOO_LARGE', 'Ukuran gambar maksimal 15 MB.');
      }

      const arrayBuf = await file.arrayBuffer();
      base64Image = Buffer.from(arrayBuf).toString('base64');
      fileName = file.name || '';
      mimeType = normalizeMimeType(file.type, fileName);
      userHint = String(formData.get('hint') || '').trim();
    } else if (contentType.includes('application/json')) {
      let body;
      try {
        body = await request.json();
      } catch {
        throw new ScanApiError(400, 'INVALID_JSON', 'Body JSON request tidak valid.');
      }

      const rawBase64 = String(body?.imageBase64 || '').trim();
      if (!rawBase64) {
        throw new ScanApiError(400, 'MISSING_IMAGE', "Field 'imageBase64' wajib diisi.");
      }

      const { base64, mime } = splitDataUrl(rawBase64);
      const buf = Buffer.from(base64, 'base64');
      if (buf.length === 0) {
        throw new ScanApiError(400, 'EMPTY_IMAGE', 'Data gambar kosong.');
      }
      if (buf.length > MAX_IMAGE_BYTES) {
        throw new ScanApiError(413, 'IMAGE_TOO_LARGE', 'Ukuran gambar maksimal 15 MB.');
      }

      base64Image = buf.toString('base64');
      fileName = String(body?.fileName || '').trim();
      mimeType = normalizeMimeType(body?.mimeType || mime, fileName);
      userHint = String(body?.hint || '').trim();
    } else {
      throw new ScanApiError(415, 'UNSUPPORTED_MEDIA_TYPE', 'Kirim gambar menggunakan multipart/form-data atau JSON base64.');
    }

    const result = await scanManualWithGemini({
      base64Image,
      mimeType,
      fileName,
      userHint,
      apiKey,
    });

    return Response.json(result, { status: 200 });
  } catch (err) {
    if (err instanceof ScanApiError) {
      return Response.json(
        {
          success: false,
          code: err.code,
          error: err.message,
        },
        { status: err.statusCode }
      );
    }

    return Response.json(
      {
        success: false,
        code: 'INTERNAL_ERROR',
        error: `Terjadi kesalahan server saat memindai manual book: ${err?.message || 'Unknown error'}`,
      },
      { status: 500 }
    );
  }
}

import { ATTRIBUTE_COUNT, GEMINI_MODEL, getGeminiApiKey } from '../lib/geminiScanner.mjs';

export async function GET() {
  const apiKey = getGeminiApiKey();
  return Response.json(
    {
      ok: true,
      model: GEMINI_MODEL,
      apiKeyConfigured: Boolean(apiKey),
      attributeCount: ATTRIBUTE_COUNT,
    },
    {
      status: 200,
      headers: { 'Cache-Control': 'no-store' },
    }
  );
}

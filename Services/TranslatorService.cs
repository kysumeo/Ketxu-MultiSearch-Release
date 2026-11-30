using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KetxuMultiSearch
{
    public class TranslatorService
    {
        private readonly HttpClient _http;
        private readonly ConcurrentDictionary<string, string> _cache = new ConcurrentDictionary<string, string>();

        public TranslatorService(HttpClient http)
        {
            _http = http;
        }

        public async Task<string> TranslateAsync(string text, string targetLang, string geminiKey, CancellationToken ct)
        {
            text = (text ?? "").Trim();
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(targetLang) || targetLang == "vi")
                return text;

            string mode = string.IsNullOrWhiteSpace(geminiKey) ? "google" : "gemini";
            string cacheKey = $"{text.ToLowerInvariant()}|{targetLang}|{mode}";
            if (_cache.TryGetValue(cacheKey, out string cached))
                return cached;

            string translated = "";
            if (!string.IsNullOrWhiteSpace(geminiKey))
                translated = await TranslateGeminiAsync(text, targetLang, geminiKey, ct);

            if (string.IsNullOrWhiteSpace(translated))
                translated = await TranslateGoogleFreeAsync(text, targetLang, ct);

            string result = string.IsNullOrWhiteSpace(translated) ? text : translated.Trim();
            _cache[cacheKey] = result;
            return result;
        }

        private async Task<string> TranslateGeminiAsync(string text, string targetLang, string apiKey, CancellationToken ct)
        {
            try
            {
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
                string prompt = $"Translate this search query naturally into language code '{targetLang}' for a search engine. Return ONLY the translated query, no quotes, no explanation:\n{text}";
                var payload = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };

                using (var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json"))
                using (var resp = await _http.PostAsync(url, content, ct))
                {
                    if (!resp.IsSuccessStatusCode) return "";
                    string body = await resp.Content.ReadAsStringAsync();
                    var jo = JObject.Parse(body);
                    string res = jo["candidates"]?[0]?["content"]?["parts"]?[0]?["text"]?.ToString();
                    return (res ?? "").Trim().Trim('"', '\'');
                }
            }
            catch { return ""; }
        }

        private async Task<string> TranslateGoogleFreeAsync(string text, string targetLang, CancellationToken ct)
        {
            try
            {
                string url = $"https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl={Uri.EscapeDataString(targetLang)}&dt=t&q={Uri.EscapeDataString(text)}";
                using (var resp = await _http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode) return "";
                    string body = await resp.Content.ReadAsStringAsync();
                    var arr = JArray.Parse(body);
                    if (arr.Count > 0 && arr[0] is JArray segs)
                    {
                        var sb = new StringBuilder();
                        foreach (var seg in segs)
                        {
                            if (seg is JArray s && s.Count > 0 && s[0] != null)
                                sb.Append(s[0].ToString());
                        }
                        return sb.ToString();
                    }
                }
            }
            catch { }
            return "";
        }
    }
}
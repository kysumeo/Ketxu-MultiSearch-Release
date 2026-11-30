using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using HtmlAgilityPack;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace KetxuMultiSearch
{
    public class SearchEngineService
    {
        public HttpClient Http { get; }
        public TranslatorService Translator { get; }

        public static readonly string DefaultUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36";

        static SearchEngineService()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
        }

        public SearchEngineService()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
                AllowAutoRedirect = true
            };
            Http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
            Http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", DefaultUserAgent);
            Http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "vi-VN,vi;q=0.9,en-US;q=0.8");
            Translator = new TranslatorService(Http);
        }

        // ================= DANH MỤC 40 ENGINE THỦ CÔNG =================
        public static List<ManualEngineDef> GetManualEngines()
        {
            return new List<ManualEngineDef>
            {
                // 1. Quốc tế (Global)
                new ManualEngineDef { Id="g_vn", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Google VN", Lang="vi", Mode="dork", UrlTemplate="https://www.google.com/search?q={q}&gl=vn&hl=vi", DefaultOn=true },
                new ManualEngineDef { Id="g_en", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Google Global", Lang="en", Mode="dork", UrlTemplate="https://www.google.com/search?q={q}&hl=en", DefaultOn=false },
                new ManualEngineDef { Id="bing_vn", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Bing VN", Lang="vi", Mode="dork", UrlTemplate="https://www.bing.com/search?q={q}&cc=VN&setlang=vi", DefaultOn=true },
                new ManualEngineDef { Id="ddg", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="DuckDuckGo", Lang="en", Mode="dork", UrlTemplate="https://duckduckgo.com/?q={q}", DefaultOn=true },
                new ManualEngineDef { Id="brave", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Brave Search", Lang="en", Mode="dork", UrlTemplate="https://search.brave.com/search?q={q}", DefaultOn=true },
                new ManualEngineDef { Id="yahoo", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Yahoo", Lang="en", Mode="raw", UrlTemplate="https://search.yahoo.com/search?p={q}", DefaultOn=false },
                new ManualEngineDef { Id="startpage", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Startpage", Lang="en", Mode="raw", UrlTemplate="https://www.startpage.com/do/search?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="ecosia", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Ecosia", Lang="en", Mode="raw", UrlTemplate="https://www.ecosia.org/search?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="swisscows", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Swisscows", Lang="en", Mode="raw", UrlTemplate="https://swisscows.com/en/web?query={q}", DefaultOn=false },
                new ManualEngineDef { Id="mojeek", GroupTitle="Quốc tế (Global)", ShortGroup="Quốc tế", Name="Mojeek", Lang="en", Mode="raw", UrlTemplate="https://www.mojeek.com/search?q={q}", DefaultOn=false },

                // 2. Khu vực (Nga/Trung/Hàn/Nhật/EU)
                new ManualEngineDef { Id="coccoc", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Cốc Cốc (VN)", Lang="vi", Mode="raw", UrlTemplate="https://coccoc.com/search?query={q}", DefaultOn=true },
                new ManualEngineDef { Id="yandex", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Yandex (Nga)", Lang="ru", Mode="dork", UrlTemplate="https://yandex.com/search/?text={q}", DefaultOn=true },
                new ManualEngineDef { Id="mailru", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Mail.ru (Nga)", Lang="ru", Mode="raw", UrlTemplate="https://go.mail.ru/search?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="rambler", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Rambler (Nga)", Lang="ru", Mode="raw", UrlTemplate="https://nova.rambler.ru/search?query={q}", DefaultOn=false },
                new ManualEngineDef { Id="baidu", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Baidu (Trung)", Lang="zh-CN", Mode="raw", UrlTemplate="https://www.baidu.com/s?wd={q}", DefaultOn=true },
                new ManualEngineDef { Id="sogou", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Sogou (Trung)", Lang="zh-CN", Mode="raw", UrlTemplate="https://www.sogou.com/web?query={q}", DefaultOn=false },
                new ManualEngineDef { Id="so360", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="360 So (Trung)", Lang="zh-CN", Mode="raw", UrlTemplate="https://www.so.com/s?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="naver", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Naver (Hàn)", Lang="ko", Mode="raw", UrlTemplate="https://search.naver.com/search.naver?query={q}", DefaultOn=true },
                new ManualEngineDef { Id="daum", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Daum (Hàn)", Lang="ko", Mode="raw", UrlTemplate="https://search.daum.net/search?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="yahoo_jp", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Yahoo JP (Nhật)", Lang="ja", Mode="raw", UrlTemplate="https://search.yahoo.co.jp/search?p={q}", DefaultOn=true },
                new ManualEngineDef { Id="qwant", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Qwant (Pháp)", Lang="fr", Mode="raw", UrlTemplate="https://www.qwant.com/?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="metager", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="MetaGer (Đức)", Lang="de", Mode="raw", UrlTemplate="https://metager.org/meta/meta.ger3?eingabe={q}", DefaultOn=false },
                new ManualEngineDef { Id="seznam", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Seznam (Séc)", Lang="cs", Mode="raw", UrlTemplate="https://search.seznam.cz/?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="g_in", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Google Ấn Độ", Lang="en", Mode="dork", UrlTemplate="https://www.google.co.in/search?q={q}&gl=in", DefaultOn=false },
                new ManualEngineDef { Id="g_th", GroupTitle="Khu vực (Nga/Trung/Hàn/Nhật/EU)", ShortGroup="Khu vực", Name="Google Thái Lan", Lang="th", Mode="dork", UrlTemplate="https://www.google.co.th/search?q={q}&gl=th", DefaultOn=false },

                // 3. Kiến thức & Media
                new ManualEngineDef { Id="wiki_vi", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="Wikipedia VI", Lang="vi", Mode="raw", UrlTemplate="https://vi.wikipedia.org/w/index.php?search={q}", DefaultOn=false },
                new ManualEngineDef { Id="wiki_en", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="Wikipedia EN", Lang="en", Mode="raw", UrlTemplate="https://en.wikipedia.org/w/index.php?search={q}", DefaultOn=false },
                new ManualEngineDef { Id="youtube", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="YouTube", Lang="vi", Mode="raw", UrlTemplate="https://www.youtube.com/results?search_query={q}", DefaultOn=false },
                new ManualEngineDef { Id="reddit", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="Reddit", Lang="en", Mode="raw", UrlTemplate="https://www.reddit.com/search/?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="x_twitter", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="X (Twitter)", Lang="en", Mode="raw", UrlTemplate="https://x.com/search?q={q}&f=live", DefaultOn=false },
                new ManualEngineDef { Id="scholar", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="Google Scholar", Lang="en", Mode="raw", UrlTemplate="https://scholar.google.com/scholar?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="archive_tx", GroupTitle="Kiến thức & Media", ShortGroup="Kiến thức", Name="Archive.org TXT", Lang="en", Mode="raw", UrlTemplate="https://archive.org/search?query={q}&sin=TXT", DefaultOn=false },

                // 4. OSINT / Leak / Dark Web
                new ManualEngineDef { Id="gh_web", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="GitHub Code", Lang="en", Mode="raw", UrlTemplate="https://github.com/search?q={q}&type=code", DefaultOn=true },
                new ManualEngineDef { Id="intelx", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Intelligence X", Lang="en", Mode="raw", UrlTemplate="https://intelx.io/?s={q}", DefaultOn=true },
                new ManualEngineDef { Id="ahmia_web", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Ahmia (DarkWeb)", Lang="en", Mode="raw", UrlTemplate="https://ahmia.fi/search/?q={q}", DefaultOn=true },
                new ManualEngineDef { Id="tele_lyzem", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Lyzem (Tele)", Lang="en", Mode="raw", UrlTemplate="https://lyzem.com/search?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="fb_search", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Facebook", Lang="vi", Mode="raw", UrlTemplate="https://www.facebook.com/search/top/?q={q}", DefaultOn=false },
                new ManualEngineDef { Id="grayhat", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Grayhat (S3)", Lang="en", Mode="raw", UrlTemplate="https://buckets.grayhatwarfare.com/files?keywords={q}", DefaultOn=false },
                new ManualEngineDef { Id="shodan", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="Shodan", Lang="en", Mode="raw", UrlTemplate="https://www.shodan.io/search?query={q}", DefaultOn=false },
                new ManualEngineDef { Id="hibp", GroupTitle="OSINT / Leak / Dark Web", ShortGroup="OSINT / Dark", Name="HIBP (Web)", Lang="en", Mode="raw", UrlTemplate="https://haveibeenpwned.com/", DefaultOn=false }
            };
        }

        // ================= SINH TRUY VẤN & TỔ HỢP =================
        public async Task<(List<QueryTask> WebQueries, List<QueryTask> RawQueries, List<SearchField> LangFields, bool WasTranslated)>
            BuildQueriesForLanguageAsync(
                List<SearchField> baseFields,
                string targetLang,
                bool useMultilang,
                string geminiKey,
                bool dorkBasic, bool dorkFiles, bool dorkGdocs, bool dorkVndocs, bool dorkSocial, bool dorkPaste,
                CancellationToken ct)
        {
            var langFields = new List<SearchField>();
            bool wasTranslated = false;

            foreach (var f in baseFields)
            {
                if (f.Key == "custom" && useMultilang && targetLang != "vi")
                {
                    string trVal = await Translator.TranslateAsync(f.Value, targetLang, geminiKey, ct);
                    if (!string.Equals(trVal, f.Value, StringComparison.OrdinalIgnoreCase))
                        wasTranslated = true;
                    var trPat = new Regex(Regex.Escape(trVal), RegexOptions.IgnoreCase);
                    langFields.Add(new SearchField
                    {
                        Key = f.Key,
                        Name = f.Name,
                        Value = trVal,
                        Exact = f.Exact,
                        Pattern = trPat,
                        DisplayPattern = trPat,
                        QueryTerm = f.Exact ? $"\"{trVal}\"" : trVal,
                        RawVariants = new List<string> { trVal }
                    });
                }
                else
                {
                    langFields.Add(f);
                }
            }

            var webQueries = new List<QueryTask>();
            var rawQueries = new List<QueryTask>();

            foreach (var f in langFields)
            {
                var reqExact = f.Exact ? new List<SearchField> { f } : new List<SearchField>();
                string exactBadge = f.Exact ? " [Chính xác]" : "";

                foreach (var rv in f.RawVariants)
                {
                    string suffix = f.RawVariants.Count > 1 ? $" ({rv})" : "";
                    string rvQ = f.Exact ? $"\"{rv}\"" : rv;
                    rawQueries.Add(new QueryTask { Label = $"{f.Name}{suffix}{exactBadge}", Query = rvQ, RequiredExactFields = reqExact });
                }

                if (dorkBasic)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (Trực tiếp){exactBadge}", Query = f.QueryTerm, RequiredExactFields = reqExact });
                if (dorkFiles)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (PDF/Excel/Word)", Query = $"{f.QueryTerm} (filetype:pdf OR filetype:xlsx OR filetype:xls OR filetype:docx)", RequiredExactFields = reqExact });
                if (dorkGdocs)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (GG Drive/Docs/Sheets)", Query = $"(site:docs.google.com OR site:drive.google.com) {f.QueryTerm}", RequiredExactFields = reqExact });
                if (dorkVndocs)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (Scribd/123doc/Studocu)", Query = $"(site:scribd.com OR site:123docz.net OR site:studocu.com) {f.QueryTerm}", RequiredExactFields = reqExact });
                if (dorkSocial)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (FB / Telegram)", Query = $"(site:facebook.com OR site:t.me/s/) {f.QueryTerm}", RequiredExactFields = reqExact });
                if (dorkPaste)
                    webQueries.Add(new QueryTask { Label = $"{f.Name} (Pastebin/Notion/Trello)", Query = $"(site:pastebin.com OR site:notion.site OR site:trello.com) {f.QueryTerm}", RequiredExactFields = reqExact });
            }

            if (langFields.Count >= 2)
            {
                for (int r = 2; r <= langFields.Count; r++)
                {
                    foreach (var combo in GetCombinations(langFields, r))
                    {
                        string comboLabel = "Tổ hợp: " + string.Join(" + ", combo.Select(c => c.Name));
                        string comboQuery = string.Join(" ", combo.Select(c => c.QueryTerm));
                        var comboReq = combo.Where(c => c.Exact).ToList();
                        webQueries.Add(new QueryTask { Label = comboLabel, Query = comboQuery, RequiredExactFields = comboReq });

                        string rawComboQ = string.Join(" ", combo.Select(c => c.Exact ? $"\"{c.Value}\"" : c.Value));
                        rawQueries.Add(new QueryTask { Label = comboLabel, Query = rawComboQ, RequiredExactFields = comboReq });
                    }
                }
            }

            if (webQueries.Count == 0) webQueries = new List<QueryTask>(rawQueries);
            return (webQueries, rawQueries, langFields, wasTranslated);
        }

        private static IEnumerable<List<T>> GetCombinations<T>(List<T> list, int length)
        {
            if (length == 1)
            {
                foreach (var item in list) yield return new List<T> { item };
                yield break;
            }
            for (int i = 0; i <= list.Count - length; i++)
            {
                foreach (var tail in GetCombinations(list.Skip(i + 1).ToList(), length - 1))
                {
                    var res = new List<T> { list[i] };
                    res.AddRange(tail);
                    yield return res;
                }
            }
        }

        // ================= BỘ LỌC RÁC & ĐÁNH GIÁ RỦI RO =================
        public static bool MatchesFieldSmart(SearchField field, string searchableText)
        {
            if (string.IsNullOrEmpty(searchableText)) return false;
            if (field.Pattern.IsMatch(searchableText)) return true;

            if (field.Key == "cccd" || field.Key == "phone")
            {
                string compactText = Regex.Replace(searchableText, @"[\s.\-]", "");
                foreach (var v in field.RawVariants)
                {
                    string cleanV = Regex.Replace(v, @"[\s.\-]", "");
                    if (!string.IsNullOrEmpty(cleanV) && compactText.IndexOf(cleanV, StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
            return false;
        }

        public static bool IsGenericDriveOrLoginJunk(string title, string body, string url)
        {
            string tL = (title ?? "").Trim().ToLowerInvariant();
            string bL = (body ?? "").Trim().ToLowerInvariant();
            string uL = (url ?? "").Trim().ToLowerInvariant();

            string uTrim = uL.TrimEnd('/');
            if (uTrim == "https://docs.google.com" || uTrim == "https://drive.google.com" ||
                uTrim == "http://docs.google.com" || uTrim == "http://drive.google.com")
                return true;

            string[] junkUrls = { "accounts.google.com", "docs.google.com/viewer", "drive.google.com/drive/u/" };
            if (junkUrls.Any(k => uL.Contains(k)) && !uL.Contains("/document/d/") && !uL.Contains("/spreadsheets/d/") && !uL.Contains("/file/d/"))
                return true;

            string[] junkTitles =
            {
                "google docs", "google sheets", "google drive",
                "sign in - google drive", "google docs: sign-in",
                "google sheets: sign-in", "google drive - sign in"
            };
            if (junkTitles.Contains(tL)) return true;

            string[] junkBodies =
            {
                "access google drive with a google account",
                "access google docs with a personal google account",
                "create and edit web-based documents, spreadsheets, and presentations",
                "try one of the apps below to open or edit this item"
            };
            if (junkBodies.Any(jb => bL.Contains(jb))) return true;

            return false;
        }

        public static (string Tag, int Level, string Label) EvaluateRisk(string engineName, string label, string url, HashSet<string> matchedNames, bool isDark)
        {
            string urlL = (url ?? "").ToLowerInvariant();
            string labelL = (label ?? "").ToLowerInvariant();

            if (isDark || urlL.Contains(".onion") || matchedNames.Count >= 2)
                return ("risk_crit", 4, "4 - Rất cao");

            string[] highDomains = { "github.com", "gitlab.com", "pastebin.com", "ghostbin", "notion.site", "trello.com" };
            if (engineName == "GitHub Code" || highDomains.Any(d => urlL.Contains(d)) || matchedNames.Contains("CCCD"))
                return ("risk_high", 3, "3 - Cao");

            string[] medUrl = { ".pdf", ".xls", ".xlsx", ".doc", ".docx", ".csv", "drive.google.com", "docs.google.com", "scribd.com", "123doc", "studocu.com", "facebook.com", "fb.com", "t.me/" };
            string[] medLbl = { "pdf", "drive", "scribd", "telegram", "pastebin" };
            if (engineName == "Yandex" || medUrl.Any(k => urlL.Contains(k)) || medLbl.Any(k => labelL.Contains(k)))
                return ("risk_med", 2, "2 - Trung bình");

            return ("risk_low", 1, "1 - Thấp");
        }

        // ================= 9 ENGINE QUÉT TỰ ĐỘNG =================

        public async Task<EngineFetchResult> FetchGoogleSerperAsync(string query, string apiKey, CancellationToken ct, int maxPages = 5)
        {
            async Task<EngineFetchResult> CallPage(string qStr, int page)
            {
                var payload = new { q = qStr, gl = "vn", hl = "vi", num = 10, page = page, autocorrect = false };
                using (var req = new HttpRequestMessage(HttpMethod.Post, "https://google.serper.dev/search"))
                {
                    req.Headers.TryAddWithoutValidation("X-API-KEY", apiKey);
                    req.Content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
                    using (var resp = await Http.SendAsync(req, ct))
                    {
                        string text = await resp.Content.ReadAsStringAsync();
                        if (!resp.IsSuccessStatusCode)
                        {
                            string snippet = text.Length > 120 ? text.Substring(0, 120) : text;
                            if ((int)resp.StatusCode == 400 && snippet.ToLowerInvariant().Contains("not allowed for free"))
                                return new EngineFetchResult { ErrorMessage = "FREE_BLOCKED" };
                            bool abort = (int)resp.StatusCode == 401 || (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429;
                            return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}: {snippet}", AbortEngine = abort };
                        }
                        var jo = JObject.Parse(text);
                        var res = new EngineFetchResult();
                        var organic = jo["organic"] as JArray;
                        if (organic != null)
                        {
                            foreach (var r in organic)
                                res.Items.Add(new RawSearchItem { Title = r["title"]?.ToString() ?? "", Body = r["snippet"]?.ToString() ?? "", Url = r["link"]?.ToString() ?? "" });
                        }
                        return res;
                    }
                }
            }

            async Task<EngineFetchResult> FetchMultiPages(string qStr)
            {
                var combined = new EngineFetchResult();
                for (int p = 1; p <= maxPages; p++)
                {
                    if (ct.IsCancellationRequested) break;
                    var pageRes = await CallPage(qStr, p);
                    if (!string.IsNullOrEmpty(pageRes.ErrorMessage))
                    {
                        if (p == 1) return pageRes;
                        break;
                    }
                    combined.Items.AddRange(pageRes.Items);
                    if (pageRes.Items.Count < 10) break; // Hết trang thì dừng sớm
                }
                return combined;
            }

            try
            {
                var r1 = await FetchMultiPages(query);
                if ((r1.ErrorMessage == "FREE_BLOCKED" || (string.IsNullOrEmpty(r1.ErrorMessage) && r1.Items.Count == 0)) && query.Contains("\""))
                {
                    var r2 = await FetchMultiPages(query.Replace("\"", ""));
                    if (r2.Items.Count > 0) { r2.ErrorMessage = "Fallback bỏ ngoặc kép"; return r2; }
                    if (r2.ErrorMessage == "FREE_BLOCKED")
                        return new EngineFetchResult { ErrorMessage = "Gói Free Serper chặn mẫu số định danh/Dork này (mở Google bằng Tab 2)" };
                    return r2;
                }
                if (r1.ErrorMessage == "FREE_BLOCKED")
                    return new EngineFetchResult { ErrorMessage = "Gói Free Serper chặn mẫu truy vấn này (mở Google bằng Tab 2)" };
                return r1;
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchYandexSerpApiAsync(string query, string apiKey, CancellationToken ct)
        {
            try
            {
                string url = $"https://serpapi.com/search.json?engine=yandex&text={Uri.EscapeDataString(query)}&api_key={Uri.EscapeDataString(apiKey)}";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    string text = await resp.Content.ReadAsStringAsync();
                    if (!resp.IsSuccessStatusCode)
                    {
                        bool abort = (int)resp.StatusCode == 401 || (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429;
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}: {Truncate(text, 90)}", AbortEngine = abort };
                    }
                    var jo = JObject.Parse(text);
                    if (jo["error"] != null)
                    {
                        string err = jo["error"].ToString();
                        string errL = err.ToLowerInvariant();
                        if (errL.Contains("hasn't returned any results") || errL.Contains("no results"))
                            return new EngineFetchResult();
                        return new EngineFetchResult { ErrorMessage = $"API Error: {Truncate(err, 90)}", AbortEngine = true };
                    }
                    var res = new EngineFetchResult();
                    var org = jo["organic_results"] as JArray;
                    if (org != null)
                    {
                        foreach (var r in org)
                            res.Items.Add(new RawSearchItem { Title = r["title"]?.ToString() ?? "", Body = r["snippet"]?.ToString() ?? "", Url = r["link"]?.ToString() ?? "" });
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchGitHubCodeAsync(string query, string token, CancellationToken ct)
        {
            try
            {
                string url = $"https://api.github.com/search/code?q={Uri.EscapeDataString(query)}&per_page=10";
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.TryAddWithoutValidation("Authorization", $"Bearer {token}");
                    req.Headers.TryAddWithoutValidation("Accept", "application/vnd.github.text-match+json");
                    req.Headers.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");
                    using (var resp = await Http.SendAsync(req, ct))
                    {
                        if (!resp.IsSuccessStatusCode)
                        {
                            bool abort = (int)resp.StatusCode == 401 || (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429;
                            return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode} (Token/Rate limit)", AbortEngine = abort };
                        }
                        var jo = JObject.Parse(await resp.Content.ReadAsStringAsync());
                        var res = new EngineFetchResult();
                        var items = jo["items"] as JArray;
                        if (items != null)
                        {
                            foreach (var item in items)
                            {
                                string repo = item["repository"]?["full_name"]?.ToString() ?? "";
                                string path = item["path"]?.ToString() ?? "";
                                var frags = new List<string>();
                                var matches = item["text_matches"] as JArray;
                                if (matches != null)
                                    foreach (var m in matches) frags.Add((m["fragment"]?.ToString() ?? "").Replace("\n", " "));
                                res.Items.Add(new RawSearchItem
                                {
                                    Title = $"{repo} / {path}",
                                    Body = string.Join(" ... ", frags),
                                    Url = item["html_url"]?.ToString() ?? ""
                                });
                            }
                        }
                        return res;
                    }
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchBingAsync(string query, CancellationToken ct)
        {
            try
            {
                string url = $"https://www.bing.com/search?q={Uri.EscapeDataString(query)}&cc=VN&setlang=vi&count=15";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}", AbortEngine = (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429 };

                    string html = await resp.Content.ReadAsStringAsync();
                    string finalUrl = resp.RequestMessage?.RequestUri?.ToString().ToLowerInvariant() ?? "";
                    if (finalUrl.Contains("challenge") || Truncate(html, 3000).ToLowerInvariant().Contains("captcha"))
                        return new EngineFetchResult { ErrorMessage = "Bing yêu cầu Captcha/Challenge", AbortEngine = true };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(html);
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//li[contains(@class,'b_algo')]");
                    if (nodes != null)
                    {
                        foreach (var li in nodes)
                        {
                            var a = li.SelectSingleNode(".//h2//a[@href]");
                            if (a == null) continue;
                            var p = li.SelectSingleNode(".//div[contains(@class,'b_caption')]//p") ?? li.SelectSingleNode(".//p");
                            res.Items.Add(new RawSearchItem
                            {
                                Title = CleanHtmlText(a.InnerText),
                                Body = p != null ? CleanHtmlText(p.InnerText) : "",
                                Url = SystemHelper.DecodeBingUrl(WebUtility.HtmlDecode(a.GetAttributeValue("href", "")))
                            });
                        }
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchBraveAsync(string query, CancellationToken ct)
        {
            try
            {
                string url = $"https://search.brave.com/search?q={Uri.EscapeDataString(query)}&country=vn";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode} (Chặn tạm)", AbortEngine = (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429 };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(await resp.Content.ReadAsStringAsync());
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'snippet')]");
                    if (nodes != null)
                    {
                        foreach (var item in nodes)
                        {
                            var a = item.SelectSingleNode(".//a[starts-with(@href,'http')]");
                            var tEl = item.SelectSingleNode(".//*[contains(@class,'title')]");
                            var dEl = item.SelectSingleNode(".//*[contains(@class,'snippet-description')]");
                            if (a != null && tEl != null)
                            {
                                res.Items.Add(new RawSearchItem
                                {
                                    Title = CleanHtmlText(tEl.InnerText),
                                    Body = dEl != null ? CleanHtmlText(dEl.InnerText) : "",
                                    Url = WebUtility.HtmlDecode(a.GetAttributeValue("href", ""))
                                });
                            }
                        }
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchDuckDuckGoAsync(string query, CancellationToken ct)
        {
            async Task<EngineFetchResult> RunDdg(string qStr)
            {
                string url = $"https://html.duckduckgo.com/html/?q={Uri.EscapeDataString(qStr)}&kl=vn-vi";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if ((int)resp.StatusCode == 202 || (int)resp.StatusCode == 429 || (int)resp.StatusCode == 403)
                        return new EngineFetchResult { ErrorMessage = $"DDG: RateLimit HTTP {(int)resp.StatusCode}", AbortEngine = true };
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"DDG: HTTP {(int)resp.StatusCode}" };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(await resp.Content.ReadAsStringAsync());
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'result')]");
                    if (nodes != null)
                    {
                        foreach (var div in nodes.Take(12))
                        {
                            var a = div.SelectSingleNode(".//a[contains(@class,'result__a')]");
                            if (a == null) continue;
                            var sn = div.SelectSingleNode(".//*[contains(@class,'result__snippet')]");
                            string href = WebUtility.HtmlDecode(a.GetAttributeValue("href", ""));
                            href = DecodeDdgRedirect(href);
                            if (href.StartsWith("http"))
                            {
                                res.Items.Add(new RawSearchItem
                                {
                                    Title = CleanHtmlText(a.InnerText),
                                    Body = sn != null ? CleanHtmlText(sn.InnerText) : "",
                                    Url = href
                                });
                            }
                        }
                    }
                    return res;
                }
            }

            try
            {
                var r1 = await RunDdg(query);
                if (r1.Items.Count > 0 || r1.AbortEngine) return r1;

                if (query.Contains("\""))
                {
                    await Task.Delay(900, ct);
                    var r2 = await RunDdg(query.Replace("\"", ""));
                    if (r2.Items.Count > 0) { r2.ErrorMessage = "Fallback bỏ ngoặc kép"; return r2; }
                    return r2;
                }
                return r1;
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = $"DDG: {ShortErr(ex)}" }; }
        }

        public async Task<EngineFetchResult> FetchMojeekAsync(string query, CancellationToken ct)
        {
            try
            {
                string url = $"https://www.mojeek.com/search?q={Uri.EscapeDataString(query)}";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}", AbortEngine = (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429 };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(await resp.Content.ReadAsStringAsync());
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//ul[contains(@class,'results-standard')]//li");
                    if (nodes != null)
                    {
                        foreach (var li in nodes)
                        {
                            var a = li.SelectSingleNode(".//a[contains(@class,'title')]");
                            var p = li.SelectSingleNode(".//p[contains(@class,'s')]");
                            if (a != null)
                                res.Items.Add(new RawSearchItem { Title = CleanHtmlText(a.InnerText), Body = p != null ? CleanHtmlText(p.InnerText) : "", Url = WebUtility.HtmlDecode(a.GetAttributeValue("href", "")) });
                        }
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchYahooAsync(string query, CancellationToken ct)
        {
            try
            {
                string url = $"https://vn.search.yahoo.com/search?p={Uri.EscapeDataString(query)}";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}", AbortEngine = (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429 };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(await resp.Content.ReadAsStringAsync());
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//div[contains(@class,'dd') and contains(@class,'algo')]");
                    if (nodes != null)
                    {
                        foreach (var div in nodes)
                        {
                            var a = div.SelectSingleNode(".//h3//a[@href]");
                            var p = div.SelectSingleNode(".//div[contains(@class,'compText')]//p");
                            if (a != null)
                                res.Items.Add(new RawSearchItem { Title = CleanHtmlText(a.InnerText), Body = p != null ? CleanHtmlText(p.InnerText) : "", Url = WebUtility.HtmlDecode(a.GetAttributeValue("href", "")) });
                        }
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        public async Task<EngineFetchResult> FetchAhmiaDarkWebAsync(string query, CancellationToken ct)
        {
            try
            {
                string cleanQ = query.Replace("\"", "");
                string url = $"https://ahmia.fi/search/?q={Uri.EscapeDataString(cleanQ)}";
                using (var resp = await Http.GetAsync(url, ct))
                {
                    if (!resp.IsSuccessStatusCode)
                        return new EngineFetchResult { ErrorMessage = $"HTTP {(int)resp.StatusCode}", AbortEngine = (int)resp.StatusCode == 403 || (int)resp.StatusCode == 429 };

                    var doc = new HtmlDocument();
                    doc.LoadHtml(await resp.Content.ReadAsStringAsync());
                    var res = new EngineFetchResult();
                    var nodes = doc.DocumentNode.SelectNodes("//li[contains(@class,'result')]");
                    if (nodes != null)
                    {
                        foreach (var li in nodes.Take(10))
                        {
                            var a = li.SelectSingleNode(".//h4//a");
                            if (a == null) continue;
                            var p = li.SelectSingleNode(".//p");
                            var cite = li.SelectSingleNode(".//cite");
                            string onionUrl = cite != null ? CleanHtmlText(cite.InnerText) : WebUtility.HtmlDecode(a.GetAttributeValue("href", ""));
                            if (!string.IsNullOrEmpty(onionUrl) && !onionUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                                onionUrl = "http://" + onionUrl;
                            res.Items.Add(new RawSearchItem
                            {
                                Title = "[DarkWeb] " + CleanHtmlText(a.InnerText),
                                Body = p != null ? CleanHtmlText(p.InnerText) : "",
                                Url = onionUrl
                            });
                        }
                    }
                    return res;
                }
            }
            catch (Exception ex) { return new EngineFetchResult { ErrorMessage = ShortErr(ex) }; }
        }

        private static string DecodeDdgRedirect(string href)
        {
            if (string.IsNullOrEmpty(href)) return "";
            if (href.StartsWith("//")) href = "https:" + href;
            int idx = href.IndexOf("uddg=", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                string part = href.Substring(idx + 5);
                int amp = part.IndexOf('&');
                if (amp >= 0) part = part.Substring(0, amp);
                try { return Uri.UnescapeDataString(part); } catch { }
            }
            return href;
        }

        private static string CleanHtmlText(string s) =>
            Regex.Replace(WebUtility.HtmlDecode(s ?? ""), @"\s+", " ").Trim();

        private static string Truncate(string s, int max) =>
            string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s.Substring(0, max));

        private static string ShortErr(Exception ex) => Truncate(ex.Message, 80);
    }
}
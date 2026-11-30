using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace KetxuMultiSearch
{
    public static class SystemHelper
    {
        public static readonly string BaseDir = AppDomain.CurrentDomain.BaseDirectory;
        public static readonly string ConfigFile = Path.Combine(BaseDir, "osint_keys.enc");
        public static readonly string HistoryFile = Path.Combine(BaseDir, "history.json");
        public const int EstMbPerTab = 180;

        // ================= ĐỌC RAM TRỐNG =================
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public static (long? AvailMb, long? TotalMb) GetRamStatusMb()
        {
            try
            {
                var mem = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(mem))
                {
                    return ((long)(mem.ullAvailPhys / (1024 * 1024)), (long)(mem.ullTotalPhys / (1024 * 1024)));
                }
            }
            catch { }
            return (null, null);
        }

        // ================= TÌM TRÌNH DUYỆT ẨN DANH =================
        public static (string Path, string Flag) FindIncognitoBrowser()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var candidates = new (string Path, string Flag)[]
            {
                (@"C:\Program Files\Google\Chrome\Application\chrome.exe", "--incognito"),
                (@"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe", "--incognito"),
                (Path.Combine(localApp, @"Google\Chrome\Application\chrome.exe"), "--incognito"),
                (@"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "--inprivate"),
                (@"C:\Program Files\Microsoft\Edge\Application\msedge.exe", "--inprivate"),
                (@"C:\Program Files\BraveSoftware\Brave-Browser\Application\brave.exe", "--incognito"),
                (Path.Combine(localApp, @"CocCoc\Browser\Application\browser.exe"), "--incognito"),
                (@"C:\Program Files\Mozilla Firefox\firefox.exe", "-private-window")
            };

            foreach (var c in candidates)
            {
                if (!string.IsNullOrEmpty(c.Path) && File.Exists(c.Path))
                    return c;
            }
            return (null, null);
        }

        // ================= MÃ HÓA CONFIG BẰNG WINDOWS DPAPI =================
        public static void SaveEncryptedKeys(ApiKeysConfig keys)
        {
            string json = JsonConvert.SerializeObject(keys);
            byte[] raw = Encoding.UTF8.GetBytes(json);
            byte[] encrypted = ProtectedData.Protect(raw, null, DataProtectionScope.CurrentUser);
            File.WriteAllText(ConfigFile, Convert.ToBase64String(encrypted), Encoding.UTF8);
        }

        public static ApiKeysConfig LoadEncryptedKeys()
        {
            if (!File.Exists(ConfigFile)) return new ApiKeysConfig();
            try
            {
                byte[] encrypted = Convert.FromBase64String(File.ReadAllText(ConfigFile, Encoding.UTF8));
                byte[] raw = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                string json = Encoding.UTF8.GetString(raw);
                return JsonConvert.DeserializeObject<ApiKeysConfig>(json) ?? new ApiKeysConfig();
            }
            catch
            {
                return new ApiKeysConfig();
            }
        }

        public static void ClearEncryptedKeys()
        {
            if (File.Exists(ConfigFile)) File.Delete(ConfigFile);
        }

        // ================= CHUẨN HÓA & LỌC RÁC =================
        public static string MaskCccd(string val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            if (val.Length > 6)
                return val.Substring(0, 3) + new string('*', val.Length - 6) + val.Substring(val.Length - 3);
            return new string('*', val.Length);
        }

        public static string StripMissingClause(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return Regex.Replace(text, @"(?i)(?:^|[\s.,;|])(?:missing|thiếu|must include)\s*:.*$", "").Trim();
        }

        public static string NormalizeUrlForDedup(string url)
        {
            if (string.IsNullOrEmpty(url)) return "";
            string u;
            try { u = Uri.UnescapeDataString(url).Trim().TrimEnd('/').ToLowerInvariant(); }
            catch { u = url.Trim().TrimEnd('/').ToLowerInvariant(); }
            return Regex.Replace(u, @"^https?://(www\.)?", "");
        }

        public static bool IsDocumentUrl(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            string u = url.ToLowerInvariant().Split('?')[0];
            string[] exts = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".csv", ".txt" };
            return exts.Any(e => u.EndsWith(e)) || u.Contains("docs.google.com") || u.Contains("drive.google.com");
        }

        public static string DecodeBingUrl(string url)
        {
            try
            {
                if (string.IsNullOrEmpty(url) || !url.Contains("bing.com/ck/a")) return url;
                var uri = new Uri(url);
                var query = uri.Query.TrimStart('?').Split('&');
                foreach (var pair in query)
                {
                    var kv = pair.Split(new[] { '=' }, 2);
                    if (kv.Length == 2 && kv[0] == "u")
                    {
                        string rawU = Uri.UnescapeDataString(kv[1]);
                        if (rawU.StartsWith("a1"))
                        {
                            string b64 = rawU.Substring(2).Replace('-', '+').Replace('_', '/');
                            int mod = b64.Length % 4;
                            if (mod > 0) b64 += new string('=', 4 - mod);
                            string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                            if (decoded.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                                return decoded;
                        }
                    }
                }
            }
            catch { }
            return url;
        }

        public static (List<string> Variants, Regex Pattern) BuildPhoneVariantsAndRegex(string rawPhone)
        {
            string trimmed = (rawPhone ?? "").Trim();
            string digits = Regex.Replace(trimmed, @"\D", "");
            var variants = new List<string>();
            Regex pattern = null;

            if (digits.Length >= 9)
            {
                string core = null;
                if (digits.StartsWith("84") && (digits.Length == 11 || digits.Length == 12))
                {
                    core = digits.Substring(2);
                    variants.AddRange(new[] { "0" + core, "+84" + core, "84" + core });
                }
                else if (digits.StartsWith("0") && (digits.Length == 10 || digits.Length == 11))
                {
                    core = digits.Substring(1);
                    variants.AddRange(new[] { "0" + core, "+84" + core, "84" + core });
                }

                if (core != null)
                {
                    string sepCore = string.Join(@"[\s.\-]*", core.Select(c => c.ToString()));
                    pattern = new Regex($@"(?<!\d)(?:\+?84|0)[\s.\-]*{sepCore}(?!\d)", RegexOptions.IgnoreCase);
                }
            }

            if (variants.Count == 0) variants.Add(trimmed);
            if (pattern == null) pattern = new Regex(Regex.Escape(trimmed), RegexOptions.IgnoreCase);

            return (variants, pattern);
        }

        // ================= CARD GUARD (CHẶN GỬI SỐ THẺ THANH TOÁN) =================
        public static bool ContainsPaymentCardNumber(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            // Bắt chuỗi 13-19 chữ số (kể cả khi người dùng gõ kèm dấu cách hoặc gạch ngang)
            foreach (Match m in Regex.Matches(text, @"(?<!\d)(?:\d[\s\-]?){13,19}(?!\d)"))
            {
                string digits = Regex.Replace(m.Value, @"\D", "");
                if (digits.Length >= 13 && digits.Length <= 19 && PassesLuhnCheck(digits))
                    return true;
            }
            return false;
        }

        private static bool PassesLuhnCheck(string digits)
        {
            int sum = 0;
            bool alt = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int n = digits[i] - '0';
                if (alt)
                {
                    n *= 2;
                    if (n > 9) n -= 9;
                }
                sum += n;
                alt = !alt;
            }
            return (sum % 10) == 0;
        }
    }
}
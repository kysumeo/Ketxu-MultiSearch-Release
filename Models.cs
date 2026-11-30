using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace KetxuMultiSearch
{
    public class SearchField
    {
        public string Key { get; set; }          // cccd, name, phone, email, custom
        public string Name { get; set; }         // CCCD, Họ tên, SĐT, Email, Từ khóa
        public string Value { get; set; }
        public bool Exact { get; set; }
        public Regex Pattern { get; set; }
        public Regex DisplayPattern { get; set; }
        public string QueryTerm { get; set; }
        public List<string> RawVariants { get; set; } = new List<string>();
    }

    public class QueryTask
    {
        public string Label { get; set; }
        public string Query { get; set; }
        public List<SearchField> RequiredExactFields { get; set; } = new List<SearchField>();
    }

    public class ManualEngineDef
    {
        public string Id { get; set; }
        public string GroupTitle { get; set; }
        public string ShortGroup { get; set; }
        public string Name { get; set; }
        public string Lang { get; set; }
        public string Mode { get; set; }         // "dork" hoặc "raw"
        public string UrlTemplate { get; set; }
        public bool DefaultOn { get; set; }
    }

    public class RawSearchItem
    {
        public string Title { get; set; }
        public string Body { get; set; }
        public string Url { get; set; }
    }

    public class EngineFetchResult
    {
        public List<RawSearchItem> Items { get; set; } = new List<RawSearchItem>();
        public string ErrorMessage { get; set; } = "";
        public bool AbortEngine { get; set; }
    }

    public class AutoResultRow
    {
        public int Stt { get; set; }
        public int RiskLevel { get; set; }       // 1..4 dùng để sort chuẩn
        public string RiskLabel { get; set; }
        public string RiskTag { get; set; }      // risk_low, risk_med, risk_high, risk_crit
        public string Nguon { get; set; }
        public string Loai { get; set; }
        public string TieuDe { get; set; }
        public string MoTa { get; set; }
        public string UrlDisplay { get; set; }
        public string RealUrl { get; set; }
    }

    public class ManualUrlRow
    {
        public int Stt { get; set; }
        public string Nhom { get; set; }
        public string Engine { get; set; }
        public string LangBadge { get; set; }
        public string Loai { get; set; }
        public string CuPhap { get; set; }
        public string UrlDisplay { get; set; }
        public string RealUrl { get; set; }
        public string RowTag { get; set; }       // "", "translated", "osint"
    }

    public class HistorySession
    {
        public int Id { get; set; }
        public string CreatedAt { get; set; }
        public string KeywordsSummary { get; set; }
        public string EnginesUsed { get; set; }
        public int TotalResults => Results?.Count ?? 0;
        public List<AutoResultRow> Results { get; set; } = new List<AutoResultRow>();
    }

    public class ApiKeysConfig
    {
        public string Serper { get; set; } = "";
        public string SerpApi { get; set; } = "";
        public string GitHub { get; set; } = "";
        public string Gemini { get; set; } = "";
    }
}
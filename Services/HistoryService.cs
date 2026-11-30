using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace KetxuMultiSearch
{
    public class HistoryService
    {
        private readonly string _filePath;
        private readonly object _lock = new object();

        public HistoryService(string filePath)
        {
            _filePath = filePath;
        }

        private List<HistorySession> ReadAllUnsafe()
        {
            if (!File.Exists(_filePath)) return new List<HistorySession>();
            try
            {
                string json = File.ReadAllText(_filePath, Encoding.UTF8);
                return JsonConvert.DeserializeObject<List<HistorySession>>(json) ?? new List<HistorySession>();
            }
            catch
            {
                return new List<HistorySession>();
            }
        }

        private void WriteAllUnsafe(List<HistorySession> sessions)
        {
            string json = JsonConvert.SerializeObject(sessions, Formatting.Indented);
            File.WriteAllText(_filePath, json, Encoding.UTF8);
        }

        public int SaveSession(string keywordsSummary, string enginesUsed, List<AutoResultRow> rows)
        {
            if (rows == null || rows.Count == 0) return -1;
            lock (_lock)
            {
                var sessions = ReadAllUnsafe();
                int nextId = sessions.Count > 0 ? sessions.Max(s => s.Id) + 1 : 1;
                sessions.Insert(0, new HistorySession
                {
                    Id = nextId,
                    CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    KeywordsSummary = keywordsSummary,
                    EnginesUsed = enginesUsed,
                    Results = rows
                });
                WriteAllUnsafe(sessions);
                return nextId;
            }
        }

        public List<HistorySession> ListSessions()
        {
            lock (_lock)
            {
                return ReadAllUnsafe().OrderByDescending(s => s.Id).ToList();
            }
        }

        public List<AutoResultRow> GetSessionResults(int sessionId)
        {
            lock (_lock)
            {
                var s = ReadAllUnsafe().FirstOrDefault(x => x.Id == sessionId);
                return s?.Results ?? new List<AutoResultRow>();
            }
        }

        public void DeleteSession(int sessionId)
        {
            lock (_lock)
            {
                var sessions = ReadAllUnsafe();
                sessions.RemoveAll(s => s.Id == sessionId);
                WriteAllUnsafe(sessions);
            }
        }

        public void ClearAll()
        {
            lock (_lock)
            {
                WriteAllUnsafe(new List<HistorySession>());
            }
        }
    }
}
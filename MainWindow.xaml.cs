using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace KetxuMultiSearch
{
    public partial class MainWindow : Window
    {
        private readonly SearchEngineService _engineService = new SearchEngineService();
        private readonly HistoryService _historyService = new HistoryService(SystemHelper.HistoryFile);

        private readonly ObservableCollection<AutoResultRow> _autoRows = new ObservableCollection<AutoResultRow>();
        private readonly ObservableCollection<ManualUrlRow> _manualRows = new ObservableCollection<ManualUrlRow>();

        private readonly List<ManualEngineDef> _allManualEngines = SearchEngineService.GetManualEngines();
        private readonly Dictionary<string, CheckBox> _manualEngineChecks = new Dictionary<string, CheckBox>();

        private string _rawCccd = "";
        private bool _cccdMasked = false;
        private string _activeCccdMaskTarget = "";
        private List<Regex> _activeHighlightPatterns = new List<Regex>();

        private CancellationTokenSource _autoCts;
        private CancellationTokenSource _manualOpenCts;
        private DispatcherTimer _ramTimer;
        private Window _historyWin;
        private bool HasBlockedPaymentCard(List<SearchField> fields)
        {
            if (fields.Any(f => SystemHelper.ContainsPaymentCardNumber(f.Value)))
            {
                MessageBox.Show(
                    "Phát hiện chuỗi giống số thẻ thanh toán (Visa / Mastercard / JCB).\n\n" +
                    "Để bảo vệ tài sản của bạn và tránh tự làm lộ số thẻ qua log của các công cụ tìm kiếm bên thứ ba, ứng dụng đã chặn truy vấn này.\n\n" +
                    "Gợi ý: Hãy chỉ kiểm tra bằng Email hoặc Số điện thoại đăng ký thẻ.",
                    "Cảnh báo bảo mật — Card Guard",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return true;
            }
            return false;
        }
        public MainWindow()
        {
            InitializeComponent();
            GridAuto.ItemsSource = _autoRows;
            GridManual.ItemsSource = _manualRows;

            BuildManualEngineCheckboxes();
            LoadSavedKeysOnStartup();
            StartRamTimer();
        }

        // ================= KHỞI TẠO TAB 2 & RAM TIMER =================
        private void BuildManualEngineCheckboxes()
        {
            var groups = _allManualEngines.GroupBy(e => e.GroupTitle).ToList();
            for (int gIdx = 0; gIdx < groups.Count; gIdx++)
            {
                var grp = groups[gIdx];
                var rowGrid = new Grid { Margin = new Thickness(0, 2, 0, 2) };
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(215) });
                rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var leftPanel = new StackPanel { Margin = new Thickness(4, 0, 10, 0) };
                leftPanel.Children.Add(new TextBlock
                {
                    Text = grp.Key,
                    Foreground = (Brush)FindResource("Accent"),
                    FontWeight = FontWeights.Bold,
                    FontSize = 11
                });

                var btnRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
                var ids = grp.Select(x => x.Id).ToList();

                var btnAll = new Button { Content = "Chọn hết", Style = (Style)FindResource("LinkBtn"), Margin = new Thickness(0, 0, 4, 0) };
                btnAll.Click += (s, e) => SetManualGroup(ids, true);
                var btnNone = new Button { Content = "Bỏ chọn", Style = (Style)FindResource("LinkBtn") };
                btnNone.Click += (s, e) => SetManualGroup(ids, false);

                btnRow.Children.Add(btnAll);
                btnRow.Children.Add(btnNone);
                leftPanel.Children.Add(btnRow);
                Grid.SetColumn(leftPanel, 0);
                rowGrid.Children.Add(leftPanel);

                var wrap = new WrapPanel { Orientation = Orientation.Horizontal };
                foreach (var eng in grp)
                {
                    var chk = new CheckBox
                    {
                        Content = eng.Name,
                        IsChecked = eng.DefaultOn,
                        Width = 132,
                        Margin = new Thickness(4, 2, 4, 2)
                    };
                    _manualEngineChecks[eng.Id] = chk;
                    wrap.Children.Add(chk);
                }
                Grid.SetColumn(wrap, 1);
                rowGrid.Children.Add(wrap);

                ManualGroupsPanel.Children.Add(rowGrid);
                if (gIdx < groups.Count - 1)
                    ManualGroupsPanel.Children.Add(new Separator { Background = (Brush)FindResource("BorderCol"), Margin = new Thickness(0, 3, 0, 3) });
            }
        }

        private void SetManualGroup(IEnumerable<string> ids, bool state)
        {
            foreach (var id in ids)
                if (_manualEngineChecks.TryGetValue(id, out var chk))
                    chk.IsChecked = state;
        }

        private void StartRamTimer()
        {
            UpdateRamLabel();
            _ramTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _ramTimer.Tick += (s, e) => UpdateRamLabel();
            _ramTimer.Start();
        }

        private void UpdateRamLabel()
        {
            var (avail, total) = SystemHelper.GetRamStatusMb();
            TxtRam.Text = (avail.HasValue && total.HasValue)
                ? $"RAM trống: {avail.Value / 1024.0:F1} / {total.Value / 1024.0:F1} GB"
                : "RAM trống: N/A";
        }

        // ================= CHE SỐ CCCD =================
        private void TxtCccd_GotFocus(object sender, RoutedEventArgs e)
        {
            if (_cccdMasked)
            {
                TxtCccd.Text = _rawCccd;
                _cccdMasked = false;
            }
        }

        private void TxtCccd_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!_cccdMasked)
            {
                _rawCccd = (TxtCccd.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(_rawCccd))
                {
                    TxtCccd.Text = SystemHelper.MaskCccd(_rawCccd);
                    _cccdMasked = true;
                }
            }
        }

        private string MaskSensitiveText(string text)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(_activeCccdMaskTarget)) return text ?? "";
            return Regex.Replace(text, Regex.Escape(_activeCccdMaskTarget), SystemHelper.MaskCccd(_activeCccdMaskTarget), RegexOptions.IgnoreCase);
        }

        // ================= LƯU / NẠP API KEY =================
        private void LoadSavedKeysOnStartup()
        {
            var saved = SystemHelper.LoadEncryptedKeys();
            int loaded = 0;
            if (!string.IsNullOrWhiteSpace(saved.Serper)) { PwdSerper.Password = saved.Serper; ChkUseGoogle.IsChecked = true; loaded++; }
            if (!string.IsNullOrWhiteSpace(saved.SerpApi)) { PwdSerpApi.Password = saved.SerpApi; ChkUseYandex.IsChecked = true; loaded++; }
            if (!string.IsNullOrWhiteSpace(saved.GitHub)) { PwdGitHub.Password = saved.GitHub; ChkUseGitHub.IsChecked = true; loaded++; }
            if (!string.IsNullOrWhiteSpace(saved.Gemini)) { PwdGemini.Password = saved.Gemini; loaded++; }

            if (loaded > 0)
                TxtStatus.Text = $"Đã nạp tự động {loaded} API Key từ file mã hóa osint_keys.enc.";
        }

        private void BtnSaveKeys_Click(object sender, RoutedEventArgs e)
        {
            var keys = new ApiKeysConfig
            {
                Serper = PwdSerper.Password.Trim(),
                SerpApi = PwdSerpApi.Password.Trim(),
                GitHub = PwdGitHub.Password.Trim(),
                Gemini = PwdGemini.Password.Trim()
            };
            if (string.IsNullOrEmpty(keys.Serper) && string.IsNullOrEmpty(keys.SerpApi) &&
                string.IsNullOrEmpty(keys.GitHub) && string.IsNullOrEmpty(keys.Gemini))
            {
                MessageBox.Show("Chưa có API Key nào được nhập để lưu.", "Chưa có Key", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                SystemHelper.SaveEncryptedKeys(keys);
                TxtStatus.Text = "Đã mã hóa (Windows DPAPI) và lưu toàn bộ API Key vào osint_keys.enc.";
                MessageBox.Show($"API Key đã được mã hóa và lưu tại:\n{SystemHelper.ConfigFile}", "Đã lưu an toàn", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể mã hóa/lưu file: {ex.Message}", "Lỗi lưu Config", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClearKeys_Click(object sender, RoutedEventArgs e)
        {
            try { SystemHelper.ClearEncryptedKeys(); } catch { }
            PwdSerper.Password = "";
            PwdSerpApi.Password = "";
            PwdGitHub.Password = "";
            PwdGemini.Password = "";
            ChkUseGoogle.IsChecked = false;
            ChkUseYandex.IsChecked = false;
            ChkUseGitHub.IsChecked = false;
            TxtStatus.Text = "Đã xóa sạch file config và các API Key trên giao diện.";
        }

        private void PwdApi_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (sender == PwdSerper) ChkUseGoogle.IsChecked = !string.IsNullOrWhiteSpace(PwdSerper.Password);
            else if (sender == PwdSerpApi) ChkUseYandex.IsChecked = !string.IsNullOrWhiteSpace(PwdSerpApi.Password);
            else if (sender == PwdGitHub) ChkUseGitHub.IsChecked = !string.IsNullOrWhiteSpace(PwdGitHub.Password);
        }

        private void ChkApiEngine_Click(object sender, RoutedEventArgs e)
        {
            if (sender == ChkUseGoogle && ChkUseGoogle.IsChecked == true && string.IsNullOrWhiteSpace(PwdSerper.Password))
                PromptApiKey(ChkUseGoogle, PwdSerper, "Google (Serper.dev)", "https://serper.dev/");
            else if (sender == ChkUseYandex && ChkUseYandex.IsChecked == true && string.IsNullOrWhiteSpace(PwdSerpApi.Password))
                PromptApiKey(ChkUseYandex, PwdSerpApi, "Yandex (SerpApi)", "https://serpapi.com/users/sign_up");
            else if (sender == ChkUseGitHub && ChkUseGitHub.IsChecked == true && string.IsNullOrWhiteSpace(PwdGitHub.Password))
                PromptApiKey(ChkUseGitHub, PwdGitHub, "GitHub Code Search", "https://github.com/settings/tokens");
        }

        private void PromptApiKey(CheckBox chk, PasswordBox pwd, string name, string url)
        {
            chk.IsChecked = false;
            var res = MessageBox.Show($"Phương thức '{name}' bắt buộc phải có API Key / Token.\n\nBạn chưa nhập Key. Mở trang lấy Key miễn phí ngay?",
                $"Yêu cầu API Key — {name}", MessageBoxButton.YesNo, MessageBoxImage.Question);
            pwd.Focus();
            if (res == MessageBoxResult.Yes) OpenBrowserUrl(url, false);
        }

        private void BtnGetGeminiKey_Click(object sender, RoutedEventArgs e) => OpenBrowserUrl("https://aistudio.google.com/apikey", false);
        private void BtnOpenUrlTag_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is string url) OpenBrowserUrl(url, false);
        }

        // ================= NÚT CHỌN HẾT / BỎ CHỌN TAB 1 =================
        private void BtnAutoSelectAll_Click(object sender, RoutedEventArgs e)
        {
            ChkUseBing.IsChecked = true;
            ChkUseBrave.IsChecked = true;
            ChkUseDdg.IsChecked = true;
            ChkUseMojeek.IsChecked = true;
            ChkUseYahoo.IsChecked = true;
            ChkUseAhmia.IsChecked = true;

            int apiOn = 0;
            if (!string.IsNullOrWhiteSpace(PwdSerper.Password)) { ChkUseGoogle.IsChecked = true; apiOn++; }
            if (!string.IsNullOrWhiteSpace(PwdSerpApi.Password)) { ChkUseYandex.IsChecked = true; apiOn++; }
            if (!string.IsNullOrWhiteSpace(PwdGitHub.Password)) { ChkUseGitHub.IsChecked = true; apiOn++; }

            TxtStatus.Text = $"Đã bật toàn bộ 6 Engine miễn phí và {apiOn} Engine API (đã có Key).";
        }

        private void BtnAutoDeselectAll_Click(object sender, RoutedEventArgs e)
        {
            ChkUseGoogle.IsChecked = false;
            ChkUseYandex.IsChecked = false;
            ChkUseGitHub.IsChecked = false;
            ChkUseBing.IsChecked = false;
            ChkUseBrave.IsChecked = false;
            ChkUseDdg.IsChecked = false;
            ChkUseMojeek.IsChecked = false;
            ChkUseYahoo.IsChecked = false;
            ChkUseAhmia.IsChecked = false;
            TxtStatus.Text = "Đã bỏ chọn toàn bộ nguồn quét tự động.";
        }

        // ================= THU THẬP TRƯỜNG TÌM KIẾM =================
        private List<SearchField> CollectSelectedFields()
        {
            TxtCccd_LostFocus(null, null);
            var fields = new List<SearchField>();
            _activeCccdMaskTarget = "";

            if (!string.IsNullOrWhiteSpace(_rawCccd))
            {
                bool ex = ChkExactCccd.IsChecked == true;
                _activeCccdMaskTarget = _rawCccd;
                fields.Add(new SearchField
                {
                    Key = "cccd",
                    Name = "CCCD",
                    Value = _rawCccd,
                    Exact = ex,
                    Pattern = new Regex(Regex.Escape(_rawCccd), RegexOptions.IgnoreCase),
                    DisplayPattern = new Regex(Regex.Escape(SystemHelper.MaskCccd(_rawCccd)), RegexOptions.IgnoreCase),
                    QueryTerm = ex ? $"\"{_rawCccd}\"" : _rawCccd,
                    RawVariants = new List<string> { _rawCccd }
                });
            }

            if (!string.IsNullOrWhiteSpace(TxtName.Text))
            {
                string val = TxtName.Text.Trim();
                bool ex = ChkExactName.IsChecked == true;
                var pat = new Regex(Regex.Escape(val), RegexOptions.IgnoreCase);
                fields.Add(new SearchField
                {
                    Key = "name",
                    Name = "Họ tên",
                    Value = val,
                    Exact = ex,
                    Pattern = pat,
                    DisplayPattern = pat,
                    QueryTerm = ex ? $"\"{val}\"" : val,
                    RawVariants = new List<string> { val }
                });
            }

            if (!string.IsNullOrWhiteSpace(TxtPhone.Text))
            {
                string val = TxtPhone.Text.Trim();
                bool ex = ChkExactPhone.IsChecked == true;
                var (variants, pat) = SystemHelper.BuildPhoneVariantsAndRegex(val);
                string qTerm = variants.Count > 1
                    ? "(" + string.Join(" OR ", variants.Select(v => ex ? $"\"{v}\"" : v)) + ")"
                    : (ex ? $"\"{variants[0]}\"" : variants[0]);
                fields.Add(new SearchField
                {
                    Key = "phone",
                    Name = "SĐT",
                    Value = val,
                    Exact = ex,
                    Pattern = pat,
                    DisplayPattern = pat,
                    QueryTerm = qTerm,
                    RawVariants = variants
                });
            }

            if (!string.IsNullOrWhiteSpace(TxtEmail.Text))
            {
                string val = TxtEmail.Text.Trim();
                bool ex = ChkExactEmail.IsChecked == true;
                var pat = new Regex(Regex.Escape(val), RegexOptions.IgnoreCase);
                fields.Add(new SearchField
                {
                    Key = "email",
                    Name = "Email",
                    Value = val,
                    Exact = ex,
                    Pattern = pat,
                    DisplayPattern = pat,
                    QueryTerm = ex ? $"\"{val}\"" : val,
                    RawVariants = new List<string> { val }
                });
            }

            if (!string.IsNullOrWhiteSpace(TxtCustom.Text))
            {
                string val = TxtCustom.Text.Trim();
                bool ex = ChkExactCustom.IsChecked == true;
                var pat = new Regex(Regex.Escape(val), RegexOptions.IgnoreCase);
                fields.Add(new SearchField
                {
                    Key = "custom",
                    Name = "Từ khóa",
                    Value = val,
                    Exact = ex,
                    Pattern = pat,
                    DisplayPattern = pat,
                    QueryTerm = ex ? $"\"{val}\"" : val,
                    RawVariants = new List<string> { val }
                });
            }

            return fields;
        }


        // ================= TAB 1: QUÉT TỰ ĐỘNG =================
        private void LogDiag(string msg, string level = "")
        {
            Dispatcher.Invoke(() =>
            {
                Brush color = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                if (level == "err") color = new SolidColorBrush(Color.FromRgb(252, 165, 165));
                else if (level == "ok") color = new SolidColorBrush(Color.FromRgb(134, 239, 172));
                else if (level == "warn") color = new SolidColorBrush(Color.FromRgb(253, 230, 138));

                var p = new Paragraph(new Run(msg) { Foreground = color }) { Margin = new Thickness(0, 1, 0, 1) };
                RtbLog.Document.Blocks.Add(p);
                RtbLog.ScrollToEnd();
            });
        }

        private async void BtnAutoScan_Click(object sender, RoutedEventArgs e)
        {
            var baseFields = CollectSelectedFields();
            if (baseFields.Count == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 trường tìm kiếm ở mục 1 và nhập dữ liệu.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (HasBlockedPaymentCard(baseFields)) return;

            string serperKey = PwdSerper.Password.Trim();
            string serpApiKey = PwdSerpApi.Password.Trim();
            string githubKey = PwdGitHub.Password.Trim();
            string geminiKey = PwdGemini.Password.Trim();

            if (!int.TryParse(TxtSerperMaxPages.Text.Trim(), out int serperMaxPages))
                serperMaxPages = 3;
            serperMaxPages = Math.Max(1, Math.Min(10, serperMaxPages));
            TxtSerperMaxPages.Text = serperMaxPages.ToString();

            var specs = new List<(string Name, Func<string, CancellationToken, Task<EngineFetchResult>> Fn, string Lang, string Mode, bool IsDark, int DelayMs)>();
         
            if (ChkUseGoogle.IsChecked == true && !string.IsNullOrEmpty(serperKey))
                specs.Add(("Google", (q, tok) => _engineService.FetchGoogleSerperAsync(q, serperKey, tok, serperMaxPages), "vi", "dork", false, 400));

            if (ChkUseYandex.IsChecked == true && !string.IsNullOrEmpty(serpApiKey))
                specs.Add(("Yandex", (q, tok) => _engineService.FetchYandexSerpApiAsync(q, serpApiKey, tok), "ru", "dork", false, 500));
            if (ChkUseGitHub.IsChecked == true && !string.IsNullOrEmpty(githubKey))
                specs.Add(("GitHub Code", (q, tok) => _engineService.FetchGitHubCodeAsync(q, githubKey, tok), "en", "raw", false, 600));
            if (ChkUseBing.IsChecked == true)
                specs.Add(("Bing VN", (q, tok) => _engineService.FetchBingAsync(q, tok), "vi", "dork", false, 1600));
            if (ChkUseBrave.IsChecked == true)
                specs.Add(("Brave", (q, tok) => _engineService.FetchBraveAsync(q, tok), "en", "dork", false, 2200));
            if (ChkUseDdg.IsChecked == true)
                specs.Add(("DuckDuckGo", (q, tok) => _engineService.FetchDuckDuckGoAsync(q, tok), "vi", "dork", false, 1800));
            if (ChkUseMojeek.IsChecked == true)
                specs.Add(("Mojeek", (q, tok) => _engineService.FetchMojeekAsync(q, tok), "en", "raw", false, 1500));
            if (ChkUseYahoo.IsChecked == true)
                specs.Add(("Yahoo VN", (q, tok) => _engineService.FetchYahooAsync(q, tok), "vi", "raw", false, 1600));
            if (ChkUseAhmia.IsChecked == true)
                specs.Add(("Ahmia DarkWeb", (q, tok) => _engineService.FetchAhmiaDarkWebAsync(q, tok), "en", "raw", true, 1400));

            if (specs.Count == 0)
            {
                TxtStatus.Text = "Chưa chọn nguồn quét tự động nào (hoặc nguồn API chưa nhập Key).";
                return;
            }

            _autoRows.Clear();
            RtbPreview.Document.Blocks.Clear();
            RtbLog.Document.Blocks.Clear();
            _activeHighlightPatterns = baseFields.Select(f => f.DisplayPattern).ToList();

            bool useMl = ChkMultilang.IsChecked == true;
            bool strictSnip = ChkStrictSnippet.IsChecked == true;
            bool dBasic = ChkDorkBasic.IsChecked == true, dFiles = ChkDorkFiles.IsChecked == true,
                 dGdocs = ChkDorkGdocs.IsChecked == true, dVndocs = ChkDorkVndocs.IsChecked == true,
                 dSocial = ChkDorkSocial.IsChecked == true, dPaste = ChkDorkPaste.IsChecked == true;

            _autoCts = new CancellationTokenSource();
            var ct = _autoCts.Token;
            BtnAutoScan.IsEnabled = false;
            BtnAutoStop.IsEnabled = true;

            try
            {
                var langCache = new Dictionary<string, (List<QueryTask> Web, List<QueryTask> Raw, List<SearchField> Fields, bool Tr)>();
                var activeEngines = new List<(string Name, Func<string, CancellationToken, Task<EngineFetchResult>> Fn, List<QueryTask> Queries, List<SearchField> LangFields, bool IsDark, int DelayMs)>();

                foreach (var sp in specs)
                {
                    if (!langCache.ContainsKey(sp.Lang))
                        langCache[sp.Lang] = await _engineService.BuildQueriesForLanguageAsync(
                            baseFields, sp.Lang, useMl, geminiKey, dBasic, dFiles, dGdocs, dVndocs, dSocial, dPaste, ct);

                    var built = langCache[sp.Lang];
                    foreach (var lf in built.Fields)
                        if (!_activeHighlightPatterns.Any(p => p.ToString() == lf.DisplayPattern.ToString()))
                            _activeHighlightPatterns.Add(lf.DisplayPattern);

                    activeEngines.Add((sp.Name, sp.Fn, sp.Mode == "dork" ? built.Web : built.Raw, built.Fields, sp.IsDark, sp.DelayMs));
                }

                var seenUrls = new HashSet<string>();
                var collected = new List<AutoResultRow>();
                var identifierFields = baseFields.Where(f => f.Key == "cccd" || f.Key == "phone" || f.Key == "email").ToList();

                int stt = 1, done = 0;
                int totalTasks = activeEngines.Sum(x => x.Queries.Count);

                foreach (var eng in activeEngines)
                {
                    if (ct.IsCancellationRequested) break;
                    foreach (var qTask in eng.Queries)
                    {
                        if (ct.IsCancellationRequested) break;
                        done++;
                        TxtStatus.Text = $"Quét tự động [{done}/{totalTasks}] {eng.Name} -> {qTask.Label}...";

                        var fetchRes = await eng.Fn(qTask.Query, ct);

                        if (!string.IsNullOrEmpty(fetchRes.ErrorMessage) && fetchRes.Items.Count == 0)
                        {
                            string lvl = fetchRes.ErrorMessage.Contains("Gói Free") ? "warn" : "err";
                            LogDiag($"[{eng.Name}] {qTask.Label}: {fetchRes.ErrorMessage}", lvl);
                            if (fetchRes.AbortEngine)
                            {
                                LogDiag($"  -> Tạm dừng {eng.Name} lượt này để tránh bị khóa IP/Credit.", "warn");
                                break;
                            }
                            await SafeDelay(eng.DelayMs, ct);
                            continue;
                        }

                        int rawCnt = fetchRes.Items.Count, keptCnt = 0, dupCnt = 0, filteredCnt = 0;
                        bool usedFallback = (fetchRes.ErrorMessage ?? "").Contains("Fallback");

                        foreach (var item in fetchRes.Items)
                        {
                            if (string.IsNullOrWhiteSpace(item.Url)) continue;
                            string normUrl = SystemHelper.NormalizeUrlForDedup(item.Url);
                            if (!seenUrls.Add(normUrl)) { dupCnt++; continue; }

                            if (SearchEngineService.IsGenericDriveOrLoginJunk(item.Title, item.Body, item.Url))
                            {
                                seenUrls.Remove(normUrl);
                                filteredCnt++;
                                continue;
                            }

                            var missingM = Regex.Match(item.Body ?? "", @"(?i)(?:^|[\s.,;|])(?:missing|thiếu|must include)\s*:(.*)$");
                            if (missingM.Success && qTask.RequiredExactFields.Count > 0)
                            {
                                if (qTask.RequiredExactFields.Any(rf => SearchEngineService.MatchesFieldSmart(rf, missingM.Groups[1].Value)))
                                {
                                    seenUrls.Remove(normUrl);
                                    filteredCnt++;
                                    continue;
                                }
                            }

                            string cleanBody = SystemHelper.StripMissingClause(item.Body);
                            string searchable = $"{item.Title} {cleanBody} {item.Url}";

                            bool hasCccd = identifierFields.Any(f => f.Key == "cccd");
                            bool enforceFallbackFilter = usedFallback && (strictSnip || hasCccd || eng.Name != "Google");

                            if (enforceFallbackFilter && identifierFields.Count > 0 && !identifierFields.Any(idf => SearchEngineService.MatchesFieldSmart(idf, searchable)))
                            {
                                seenUrls.Remove(normUrl);
                                filteredCnt++;
                                continue;
                            }

                            var mustCheck = new List<SearchField>(qTask.RequiredExactFields);
                            foreach (var idf in identifierFields)
                                if (idf.Key == "cccd" && !mustCheck.Contains(idf)) mustCheck.Add(idf);

                            if (mustCheck.Count > 0 && (strictSnip || enforceFallbackFilter || hasCccd))
                            {
                                bool allMatched = mustCheck.All(rf => SearchEngineService.MatchesFieldSmart(rf, searchable));
                                bool keepPdfException = !usedFallback && SystemHelper.IsDocumentUrl(item.Url) && eng.Name != "Bing VN" && !hasCccd;
                                if (!allMatched && !keepPdfException)
                                {
                                    seenUrls.Remove(normUrl);
                                    filteredCnt++;
                                    continue;
                                }
                            }

                            var matchedNames = new HashSet<string>(eng.LangFields.Where(f => SearchEngineService.MatchesFieldSmart(f, searchable)).Select(f => f.Name));
                            var (rTag, rLevel, rLabel) = SearchEngineService.EvaluateRisk(eng.Name, qTask.Label, item.Url, matchedNames, eng.IsDark);

                            var row = new AutoResultRow
                            {
                                Stt = stt++,
                                RiskLevel = rLevel,
                                RiskLabel = rLabel,
                                RiskTag = rTag,
                                Nguon = eng.Name,
                                Loai = qTask.Label,
                                TieuDe = MaskSensitiveText(item.Title),
                                MoTa = MaskSensitiveText(item.Body),
                                UrlDisplay = MaskSensitiveText(item.Url),
                                RealUrl = item.Url
                            };
                            _autoRows.Add(row);
                            collected.Add(row);
                            keptCnt++;
                        }

                        string note = string.IsNullOrEmpty(fetchRes.ErrorMessage) ? "" : $" ({fetchRes.ErrorMessage})";
                        if (rawCnt > 0)
                            LogDiag($"[{eng.Name}] {qTask.Label}: Thô={rawCnt} | Giữ={keptCnt} | Trùng={dupCnt} | Lọc={filteredCnt}{note}", keptCnt > 0 ? "ok" : "warn");
                        else
                            LogDiag($"[{eng.Name}] {qTask.Label}: 0 kết quả{note}");

                        await SafeDelay(eng.DelayMs, ct);
                    }
                }

                string savedSuffix = "";
                if (collected.Count > 0)
                {
                    string kwSum = string.Join(", ", baseFields.Select(f => $"{f.Name}={(f.Key == "cccd" ? SystemHelper.MaskCccd(f.Value) : f.Value)}"));
                    string engSum = string.Join(", ", activeEngines.Select(a => a.Name));
                    int sid = _historyService.SaveSession(kwSum, engSum, collected);
                    if (sid > 0) savedSuffix = $" (Đã lưu lịch sử #{sid})";
                }

                TxtStatus.Text = ct.IsCancellationRequested
                    ? $"Đã dừng quét tự động. Thu được {collected.Count} kết quả duy nhất{savedSuffix}."
                    : $"Hoàn tất quét tự động! Tìm thấy {collected.Count} đường dẫn duy nhất từ {activeEngines.Count} nguồn{savedSuffix}.";
            }
            catch (OperationCanceledException)
            {
                TxtStatus.Text = $"Đã dừng quét tự động. Thu được {_autoRows.Count} kết quả.";
            }
            finally
            {
                BtnAutoScan.IsEnabled = true;
                BtnAutoStop.IsEnabled = false;
            }
        }

        private void BtnAutoStop_Click(object sender, RoutedEventArgs e)
        {
            _autoCts?.Cancel();
            BtnAutoStop.IsEnabled = false;
            TxtStatus.Text = "Đang dừng tiến trình quét tự động...";
        }

        private void GridAuto_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!(GridAuto.SelectedItem is AutoResultRow row)) return;
            if (_activeHighlightPatterns.Count == 0)
                _activeHighlightPatterns = CollectSelectedFields().Select(f => f.DisplayPattern).ToList();
            RtbPreview.Document.Blocks.Clear();
            var para = new Paragraph { Margin = new Thickness(0) };

            para.Inlines.Add(new Run("Tiêu đề: ") { Foreground = (Brush)FindResource("Accent"), FontWeight = FontWeights.Bold });
            AddHighlightedRuns(para, row.TieuDe + "\n");

            para.Inlines.Add(new Run("Đoạn trích: ") { Foreground = (Brush)FindResource("Accent"), FontWeight = FontWeights.Bold });
            var missingM = Regex.Match(row.MoTa ?? "", @"(?i)(?:^|[\s.,;|])(?:missing|thiếu|must include)\s*:.*$");
            if (missingM.Success)
            {
                AddHighlightedRuns(para, row.MoTa.Substring(0, missingM.Index));
                para.Inlines.Add(new Run(row.MoTa.Substring(missingM.Index) + "\n")
                {
                    Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)),
                    FontStyle = FontStyles.Italic
                });
            }
            else
            {
                AddHighlightedRuns(para, (row.MoTa ?? "") + "\n");
            }

            para.Inlines.Add(new Run("Link: ") { Foreground = (Brush)FindResource("Accent"), FontWeight = FontWeights.Bold });
            AddHighlightedRuns(para, $"{row.UrlDisplay}  [{row.RiskLabel} | {row.Nguon} | {row.Loai}]");

            if ((row.UrlDisplay ?? "").Contains(".onion"))
                para.Inlines.Add(new Run("\n(Lưu ý: Liên kết .onion cần mở bằng Tor Browser)") { Foreground = (Brush)FindResource("Accent"), FontWeight = FontWeights.Bold });

            RtbPreview.Document.Blocks.Add(para);
        }

        private void AddHighlightedRuns(Paragraph para, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var matches = new List<(int Start, int Length)>();
            foreach (var pat in _activeHighlightPatterns)
            {
                foreach (Match m in pat.Matches(text))
                    if (m.Length > 0) matches.Add((m.Index, m.Length));
            }
            if (matches.Count == 0) { para.Inlines.Add(new Run(text)); return; }

            matches = matches.OrderBy(m => m.Start).ThenByDescending(m => m.Length).ToList();
            int pos = 0;
            foreach (var m in matches)
            {
                if (m.Start < pos) continue;
                if (m.Start > pos) para.Inlines.Add(new Run(text.Substring(pos, m.Start - pos)));
                para.Inlines.Add(new Run(text.Substring(m.Start, m.Length))
                {
                    Foreground = Brushes.White,
                    Background = new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                    FontWeight = FontWeights.Bold
                });
                pos = m.Start + m.Length;
            }
            if (pos < text.Length) para.Inlines.Add(new Run(text.Substring(pos)));
        }

        private void GridAuto_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridAuto.SelectedItem is AutoResultRow row)
                OpenBrowserUrl(row.RealUrl, ChkIncognito.IsChecked == true);
        }

        // ================= CỬA SỔ LỊCH SỬ (HISTORY.JSON) =================
        private void BtnOpenHistory_Click(object sender, RoutedEventArgs e)
        {
            if (_historyWin != null && _historyWin.IsLoaded) { _historyWin.Activate(); return; }

            var win = new Window
            {
                Title = "Lịch sử quét tự động (JSON — history.json)",
                Width = 960,
                Height = 460,
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Background = (Brush)FindResource("BgMain"),
                Foreground = (Brush)FindResource("FgText")
            };
            _historyWin = win;

            var dock = new DockPanel { Margin = new Thickness(8) };
            var bar = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            DockPanel.SetDock(bar, Dock.Top);

            var grid = new DataGrid
            {
                SelectionMode = DataGridSelectionMode.Single,
                Style = (Style)FindResource(typeof(DataGrid))
            };
            grid.Columns.Add(new DataGridTextColumn { Header = "ID", Binding = new System.Windows.Data.Binding("Id"), Width = 55 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Thời gian", Binding = new System.Windows.Data.Binding("CreatedAt"), Width = 150 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Thông tin / Từ khóa (đã che CCCD)", Binding = new System.Windows.Data.Binding("KeywordsSummary"), Width = 320 });
            grid.Columns.Add(new DataGridTextColumn { Header = "Nguồn quét", Binding = new System.Windows.Data.Binding("EnginesUsed"), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            grid.Columns.Add(new DataGridTextColumn { Header = "Kết quả", Binding = new System.Windows.Data.Binding("TotalResults"), Width = 80 });

            void Refresh() => grid.ItemsSource = _historyService.ListSessions();

            void LoadSelected()
            {
                if (!(grid.SelectedItem is HistorySession s)) return;
                _autoRows.Clear();
                int idx = 1;
                foreach (var r in _historyService.GetSessionResults(s.Id))
                {
                    r.Stt = idx++;
                    _autoRows.Add(r);
                }

                // Nạp lại danh sách từ khóa từ phiên lịch sử để bôi đỏ trong khung Chi tiết
                _activeHighlightPatterns.Clear();
                foreach (var part in (s.KeywordsSummary ?? "").Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int eq = part.IndexOf('=');
                    string val = eq >= 0 ? part.Substring(eq + 1).Trim() : part.Trim();
                    if (!string.IsNullOrEmpty(val))
                        _activeHighlightPatterns.Add(new Regex(Regex.Escape(val), RegexOptions.IgnoreCase));
                }

                MainTabs.SelectedIndex = 0;
                TxtStatus.Text = $"Đã nạp lại {_autoRows.Count} kết quả từ phiên lịch sử #{s.Id}.";
                win.Close();
            }

            var btnLoad = new Button { Content = "Nạp phiên vào bảng", Style = (Style)FindResource("PrimaryBtn"), Margin = new Thickness(0, 0, 6, 0) };
            btnLoad.Click += (s, ev) => LoadSelected();
            var btnDel = new Button { Content = "Xóa phiên chọn", Style = (Style)FindResource("DangerBtn"), Margin = new Thickness(0, 0, 6, 0) };
            btnDel.Click += (s, ev) => { if (grid.SelectedItem is HistorySession hs) { _historyService.DeleteSession(hs.Id); Refresh(); } };
            var btnClear = new Button { Content = "Xóa toàn bộ lịch sử", Style = (Style)FindResource("LinkBtn") };
            DockPanel.SetDock(btnClear, Dock.Right);
            btnClear.Click += (s, ev) =>
            {
                if (MessageBox.Show("Xóa toàn bộ lịch sử tìm kiếm đã lưu?", "Xác nhận", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _historyService.ClearAll();
                    Refresh();
                }
            };

            bar.Children.Add(btnClear);
            var leftBtns = new StackPanel { Orientation = Orientation.Horizontal };
            leftBtns.Children.Add(btnLoad);
            leftBtns.Children.Add(btnDel);
            bar.Children.Add(leftBtns);

            grid.MouseDoubleClick += (s, ev) => LoadSelected();
            dock.Children.Add(bar);
            dock.Children.Add(grid);
            win.Content = dock;
            Refresh();
            win.Show();
        }

        // ================= TAB 2: SINH LINK THỦ CÔNG =================
        private void BtnManualSelectAll_Click(object sender, RoutedEventArgs e) => SetManualGroup(_manualEngineChecks.Keys, true);
        private void BtnManualDeselectAll_Click(object sender, RoutedEventArgs e) => SetManualGroup(_manualEngineChecks.Keys, false);

        private async void BtnManualGen_Click(object sender, RoutedEventArgs e)
        {
            var baseFields = CollectSelectedFields();
            if (baseFields.Count == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 trường tìm kiếm ở mục 1 và nhập dữ liệu.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (HasBlockedPaymentCard(baseFields)) return;

            var selectedEngines = _allManualEngines.Where(eng => _manualEngineChecks[eng.Id].IsChecked == true).ToList();
            if (selectedEngines.Count == 0)
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 Search Engine ở Tab Thủ công.", "Chưa chọn Engine", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _manualRows.Clear();
            BtnManualGen.IsEnabled = false;

            bool useMl = ChkMultilang.IsChecked == true;
            string geminiKey = PwdGemini.Password.Trim();
            bool dBasic = ChkDorkBasic.IsChecked == true, dFiles = ChkDorkFiles.IsChecked == true,
                 dGdocs = ChkDorkGdocs.IsChecked == true, dVndocs = ChkDorkVndocs.IsChecked == true,
                 dSocial = ChkDorkSocial.IsChecked == true, dPaste = ChkDorkPaste.IsChecked == true;

            try
            {
                var langCache = new Dictionary<string, (List<QueryTask> Web, List<QueryTask> Raw, List<SearchField> Fields, bool Tr)>();
                var seen = new HashSet<string>();
                int stt = 1;

                foreach (var eng in selectedEngines)
                {
                    if (!langCache.ContainsKey(eng.Lang))
                    {
                        if (useMl && eng.Lang != "vi")
                            TxtStatus.Text = $"Đang dịch từ khóa sang '{eng.Lang}' ({(string.IsNullOrEmpty(geminiKey) ? "Google Translate" : "Gemini")})...";
                        langCache[eng.Lang] = await _engineService.BuildQueriesForLanguageAsync(
                            baseFields, eng.Lang, useMl, geminiKey, dBasic, dFiles, dGdocs, dVndocs, dSocial, dPaste, CancellationToken.None);
                    }

                    var built = langCache[eng.Lang];
                    var qList = eng.Mode == "dork" ? built.Web : built.Raw;

                    if (eng.Id == "hibp")
                    {
                        if (seen.Add(eng.UrlTemplate))
                        {
                            _manualRows.Add(new ManualUrlRow
                            {
                                Stt = stt++,
                                Nhom = eng.ShortGroup,
                                Engine = eng.Name,
                                LangBadge = eng.Lang,
                                Loai = "Kiểm tra rò rỉ Email",
                                CuPhap = "(Nhập Email trực tiếp trên web)",
                                UrlDisplay = eng.UrlTemplate,
                                RealUrl = eng.UrlTemplate,
                                RowTag = "osint"
                            });
                        }
                        continue;
                    }

                    foreach (var qt in qList)
                    {
                        string qForUrl = (eng.Id == "ahmia_web" || eng.Id == "grayhat") ? qt.Query.Replace("\"", "") : qt.Query;
                        string realUrl = eng.UrlTemplate.Replace("{q}", Uri.EscapeDataString(qForUrl));
                        if (!seen.Add(realUrl)) continue;

                        string rowTag = eng.ShortGroup.Contains("OSINT") ? "osint" : (built.Tr ? "translated" : "");
                        _manualRows.Add(new ManualUrlRow
                        {
                            Stt = stt++,
                            Nhom = eng.ShortGroup,
                            Engine = eng.Name,
                            LangBadge = built.Tr ? $"{eng.Lang} ★" : eng.Lang,
                            Loai = qt.Label,
                            CuPhap = MaskSensitiveText(qt.Query),
                            UrlDisplay = MaskSensitiveText(realUrl),
                            RealUrl = realUrl,
                            RowTag = rowTag
                        });
                    }
                }

                TxtStatus.Text = $"Đã sinh xong {_manualRows.Count} đường dẫn cho {selectedEngines.Count} Engine. Double-click mở ngay 1 link, hoặc chọn nhiều dòng để mở hàng loạt.";
            }
            finally
            {
                BtnManualGen.IsEnabled = true;
            }
        }

        private void GridManual_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (GridManual.SelectedItem is ManualUrlRow row)
                OpenBrowserUrl(row.RealUrl, ChkIncognito.IsChecked == true);
        }

        private void MenuCopyManualUrls_Click(object sender, RoutedEventArgs e)
        {
            var urls = GridManual.SelectedItems.OfType<ManualUrlRow>().Select(r => r.RealUrl).ToList();
            if (urls.Count == 0) return;
            Clipboard.SetText(string.Join(Environment.NewLine, urls));
            TxtStatus.Text = $"Đã copy {urls.Count} đường dẫn thật vào Clipboard.";
        }

        private void MenuDeleteManualRows_Click(object sender, RoutedEventArgs e)
        {
            var toRemove = GridManual.SelectedItems.OfType<ManualUrlRow>().ToList();
            foreach (var r in toRemove) _manualRows.Remove(r);
        }

        private void BtnManualOpenSelected_Click(object sender, RoutedEventArgs e)
        {
            var items = GridManual.SelectedItems.OfType<ManualUrlRow>().ToList();
            if (items.Count == 0)
            {
                MessageBox.Show("Hãy bấm chọn (hoặc giữ Ctrl/Shift để bôi đen nhiều dòng) rồi bấm Truy cập.", "Chưa chọn dòng", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DispatchBatchOpen(items);
        }

        private void BtnManualOpenAll_Click(object sender, RoutedEventArgs e)
        {
            if (_manualRows.Count == 0)
            {
                MessageBox.Show("Hãy bấm 'Sinh danh sách URL' trước.", "Bảng trống", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DispatchBatchOpen(_manualRows.ToList());
        }

        private async void DispatchBatchOpen(List<ManualUrlRow> items)
        {
            bool incognito = ChkIncognito.IsChecked == true;
            if (items.Count == 1)
            {
                OpenBrowserUrl(items[0].RealUrl, incognito);
                TxtStatus.Text = $"Đã mở 1 liên kết ({items[0].Engine}).";
                return;
            }

            int count = items.Count;
            long estMb = count * SystemHelper.EstMbPerTab;
            var (availMb, totalMb) = SystemHelper.GetRamStatusMb();
            bool needWarn = count >= 15;

            var lines = new List<string>
            {
                $"Bạn sắp mở đồng thời {count} tab trình duyệt.",
                $"Mức tiêu thụ RAM ước tính: ~{estMb / 1024.0:F2} GB (~{SystemHelper.EstMbPerTab} MB/tab)."
            };
            if (availMb.HasValue && totalMb.HasValue)
            {
                double pct = (estMb / (double)Math.Max(availMb.Value, 1)) * 100.0;
                lines.Add($"RAM trống hiện tại: {availMb.Value / 1024.0:F2} GB / {totalMb.Value / 1024.0:F2} GB ({pct:F0}% RAM trống).");
                if (pct >= 60) needWarn = true;
                if (pct >= 85) lines.Add("\nCẢNH BÁO NẶNG: Nguy cơ tràn RAM / đơ trình duyệt! Nên chọn mở từng đợt 10–15 link.");
            }
            if (needWarn)
            {
                lines.Add("\nBạn vẫn muốn tiếp tục mở hàng loạt chứ?");
                if (MessageBox.Show(string.Join("\n", lines), "Cảnh báo RAM & Số lượng Tab", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;
            }

            if (!double.TryParse(TxtDelay.Text.Trim(), out double sameEngineDelay) || sameEngineDelay < 0)
                sameEngineDelay = 2.0;

            // Round-Robin theo từng Engine
            var buckets = new Dictionary<string, Queue<string>>();
            var orderKeys = new List<string>();
            foreach (var it in items)
            {
                if (!buckets.ContainsKey(it.Engine)) { buckets[it.Engine] = new Queue<string>(); orderKeys.Add(it.Engine); }
                buckets[it.Engine].Enqueue(it.RealUrl);
            }
            var queue = new List<(string Engine, string Url)>();
            while (orderKeys.Count > 0)
            {
                for (int i = orderKeys.Count - 1; i >= 0; i--)
                {
                    string k = orderKeys[i];
                    queue.Add((k, buckets[k].Dequeue()));
                    if (buckets[k].Count == 0) orderKeys.RemoveAt(i);
                }
            }

            _manualOpenCts = new CancellationTokenSource();
            var ct = _manualOpenCts.Token;
            BtnManualStopOpen.IsEnabled = true;

            var browserInfo = incognito ? SystemHelper.FindIncognitoBrowser() : (null, null);
            var lastOpened = new Dictionary<string, DateTime>();

            try
            {
                for (int i = 0; i < queue.Count; i++)
                {
                    if (ct.IsCancellationRequested) break;
                    var (engName, url) = queue[i];

                    if (lastOpened.TryGetValue(engName, out var lastT))
                    {
                        double waitSec = sameEngineDelay - (DateTime.Now - lastT).TotalSeconds;
                        if (waitSec > 0)
                        {
                            TxtStatus.Text = $"Chờ {waitSec:F1}s chống Captcha cho {engName} [{i + 1}/{queue.Count}]...";
                            await SafeDelay((int)(waitSec * 1000), ct);
                        }
                    }
                    if (ct.IsCancellationRequested) break;

                    TxtStatus.Text = $"Đang mở tab [{i + 1}/{queue.Count}] ({engName})...";
                    OpenBrowserUrl(url, incognito, browserInfo);
                    lastOpened[engName] = DateTime.Now;
                    await SafeDelay(i == 0 && incognito ? 1000 : 350, ct);
                }
                TxtStatus.Text = ct.IsCancellationRequested
                    ? "Đã dừng mở tab theo yêu cầu."
                    : $"Hoàn tất mở {queue.Count} tab trên trình duyệt.";
            }
            finally
            {
                BtnManualStopOpen.IsEnabled = false;
            }
        }

        private void BtnManualStopOpen_Click(object sender, RoutedEventArgs e)
        {
            _manualOpenCts?.Cancel();
            BtnManualStopOpen.IsEnabled = false;
            TxtStatus.Text = "Đang dừng mở tab...";
        }

        private void OpenBrowserUrl(string realUrl, bool incognito, (string Path, string Flag)? cachedBrowser = null)
        {
            if (string.IsNullOrWhiteSpace(realUrl)) return;
            if (realUrl.Contains(".onion"))
            {
                MessageBox.Show($"Hãy copy link sau và dán vào Tor Browser:\n\n{realUrl}", "Liên kết Dark Web (.onion)", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            try
            {
                if (incognito)
                {
                    var (bPath, bFlag) = cachedBrowser ?? SystemHelper.FindIncognitoBrowser();
                    if (!string.IsNullOrEmpty(bPath))
                    {
                        Process.Start(new ProcessStartInfo(bPath, $"{bFlag} \"{realUrl}\"") { UseShellExecute = false });
                        return;
                    }
                }
                Process.Start(new ProcessStartInfo(realUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                TxtStatus.Text = $"Không thể mở trình duyệt: {ex.Message}";
            }
        }

        private static async Task SafeDelay(int ms, CancellationToken ct)
        {
            try { await Task.Delay(ms, ct); } catch (TaskCanceledException) { }
        }

        // ================= ĐIỀU KHIỂN THANH TIÊU ĐỀ CUSTOM =================
        private void BtnMin_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void BtnMax_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            BtnMaxRestore.Content = WindowState == WindowState.Maximized ? "❐" : "☐";
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}
# Ketxu's Tools - Kiểm tra lộ CCCD, SĐT và Multi-Search Engine

Công cụ desktop OSINT & tìm kiếm đa nền tảng viết bằng **C# WPF (.NET Framework 4.8)**, đóng gói gọn trong **1 file `.exe` duy nhất (~1–1.5 MB)** bằng `Costura.Fody`, chạy tức thì trên Windows 10/11 không cần cài đặt thêm môi trường.

Kết hợp hai chế độ: **Quét tự động thu thập kết quả về bảng dữ liệu** và **Sinh liên kết tìm kiếm thủ công trên 40 Search Engine toàn cầu**, hỗ trợ dịch đa ngôn ngữ, mã hóa API Key cục bộ (Windows DPAPI), đánh giá rủi ro 4 cấp độ và lưu trữ lịch sử truy vấn siêu nhẹ bằng JSON (`history.json`).

> **Tác giả:** `@Kỹ sư Méo`

<img width="1380" height="920" alt="image" src="https://github.com/user-attachments/assets/48651bbc-e81b-471a-9ef3-d65496e11b6a" /><img width="1380" height="920" alt="image" src="https://github.com/user-attachments/assets/13cb5aa0-27d1-4981-a440-42c5b9b093e5" />
<img width="412" height="237" alt="image" src="https://github.com/user-attachments/assets/a23d9b92-cb00-486f-9985-429333b9ed7b" />

---

## Tải về phiên bản mới nhất

[![Download Latest Release](https://img.shields.io/badge/Download-Latest%20Release%20(.exe)-2563eb?style=for-the-badge&logo=windows)](https://github.com/kysumeo/Ketxu-MultiSearch-Release/releases/latest)

* **Link tải trực tiếp:** [Releases Latest](https://github.com/kysumeo/Ketxu-MultiSearch-Release/releases/latest)
* **Yêu cầu hệ thống:** Windows 10 / Windows 11 (tích hợp sẵn .NET Framework 4.8).
* **Cách sử dụng:** Tải file `KetxuMultiSearch.exe` về và chạy trực tiếp, không cần cài đặt.

---

## 1. Chức năng chính (Features)

* **Hai chế độ làm việc song song:**
  * **Tab 1 — Quét Tự Động:** Truy vấn trực tiếp qua API hoặc bóc tách kết quả web từ 9 nguồn (*Google qua Serper.dev, Yandex qua SerpApi, GitHub Code, Bing VN, Brave Search, DuckDuckGo VN, Mojeek, Yahoo VN, Ahmia.fi Dark Web*), khử trùng lặp URL, lọc nhiễu và đổ kết quả về bảng dữ liệu ngay trong ứng dụng. Hỗ trợ nút **Chọn hết Engine** (tự bật toàn bộ nguồn Free + các nguồn API đã điền Key) và **Bỏ chọn hết**.
  * **Tab 2 — Sinh Link Thủ Công (40 Engine Toàn Cầu):** Tự động sinh danh sách URL tìm kiếm chuẩn hóa cho 40 công cụ tìm kiếm chia làm 4 nhóm (*Quốc tế, Khu vực Nga/Trung/Hàn/Nhật/EU, Kiến thức & Media, OSINT/Leak/Dark Web*).
* **Chuẩn hóa & Bảo vệ dữ liệu nhạy cảm:**
  * **Che số CCCD thông minh:** Tự động che 3 ký tự đầu và 3 ký tự cuối (`031******154`) trên ô nhập, bảng kết quả, khung chi tiết và nhật ký; tự trả lại số gốc khi click vào ô nhập để chỉnh sửa và giữ URL thật ở tầng xử lý ngầm.
  * **Tự động sinh biến thể SĐT Việt Nam:** Chuyển đổi linh hoạt giữa các định dạng `0xxxxxxxxx`, `+84xxxxxxxxx`, `84xxxxxxxxx` và ghép biểu thức chính quy khớp cả trường hợp chèn dấu cách, dấu chấm hoặc gạch ngang.
* **Bộ Dorks chuyên sâu & Tổ hợp đa trường:** Hỗ trợ 6 nhóm Dork (*Tìm trực tiếp, PDF/Excel/Word, GG Drive/Docs/Sheets, Scribd/123doc/Studocu, Facebook/Telegram, Pastebin/Notion/Trello*) và tự động sinh tổ hợp từ 2 trường thông tin trở lên.
* **Dịch đa ngôn ngữ tự động:** Tự động dịch từ khóa sang ngôn ngữ bản địa của từng Engine (`ru`, `zh-CN`, `ko`, `ja`, `fr`, `de`, `cs`, `th`, `en`...) thông qua **Gemini 2.5 Flash API** (nếu nhập key) hoặc fallback sang **Google Translate miễn phí**.
* **Đánh giá & Tô màu rủi ro 4 cấp (Risk-Graded Datagrid):**
  * **1 - Thấp:** Kết quả web thông thường.
  * **2 - Trung bình:** Kết quả từ Yandex, file tài liệu (`.pdf`, `.doc`, `.xls`, `.csv`), Google Drive/Docs, hoặc mạng xã hội/Telegram.
  * **3 - Cao:** Kết quả từ GitHub, Pastebin/Notion/Trello, hoặc lộ trực tiếp số CCCD.
  * **4 - Rất cao:** Kết quả từ Dark Web (`.onion`) hoặc lộ đồng thời từ 2 trường thông tin trở lên.
* **Lưu trữ API Key mã hóa (Windows DPAPI):** Bảo vệ toàn bộ API Key trong file `osint_keys.enc` bằng `ProtectedData.Protect` (`DataProtectionScope.CurrentUser`) gắn chặt với tài khoản Windows hiện tại.
* **Lưu lịch sử quét tự động (`history.json`):** Tự động lưu thông tin từng phiên quét và toàn bộ kết quả kèm mức độ rủi ro; hỗ trợ xem lại, nạp ngược phiên cũ lên bảng chính (tự động khôi phục từ khóa để bôi đỏ trong khung chi tiết), xóa lẻ hoặc xóa toàn bộ.
* **Mở URL hàng loạt an toàn (RAM Guard & Round-Robin Delay):**
  * Đo dung lượng RAM trống thực tế của hệ thống (`GlobalMemoryStatusEx`), ước tính ~180 MB/tab và cảnh báo khi mức chiếm dụng vượt ngưỡng an toàn (≥ 60% RAM trống hoặc ≥ 15 tab).
  * Phân phối mở tab xen kẽ vòng tròn giữa các Engine và giữ khoảng cách thời gian (`Delay cùng Engine`) để tránh bật Captcha, hỗ trợ mở trực tiếp bằng cửa sổ ẩn danh của trình duyệt.
* **Bảo vệ thẻ thanh toán chủ động (Card Guard — Luhn Check):** Tự động phát hiện và chặn ngay các chuỗi có cấu trúc số thẻ Visa / Mastercard / JCB (13–19 chữ số qua thuật toán kiểm tra Luhn) trước khi gửi truy vấn, ngăn người dùng tự làm lộ số thẻ qua log của công cụ tìm kiếm bên thứ ba và gợi ý chỉ kiểm tra bằng Email hoặc SĐT đăng ký thẻ.

---

## 2. Quy tắc tìm kiếm & Lọc dữ liệu (Search & Filter Rules)

1. **Phân tách chế độ cú pháp (`dork` vs `raw`):** Các engine hỗ trợ toán tử nâng cao (*Google, Bing, DuckDuckGo, Brave, Yandex*) sử dụng cú pháp kèm Dork; các engine khu vực (*Baidu, Naver, Cốc Cốc, Yahoo JP...*) và OSINT/Dark Web (*Ahmia, Grayhat, GitHub...*) sử dụng truy vấn thuần để tránh trả về 0 kết quả.
2. **Tìm chính xác (`"..."`):** Khi bật tùy chọn tìm chính xác, cụm từ khóa được bọc ngoặc kép trước khi gửi lên engine.
3. **Loại bỏ kết quả thiếu từ khóa (`Missing:`):** Tự động phát hiện và loại bỏ các kết quả chứa mệnh đề `Missing:` / `Thiếu:` / `Must include:` đối với trường đang yêu cầu tìm chính xác.
4. **Chặn trang chủ & trang đăng nhập nhiễu:** Loại bỏ các liên kết trang chủ, trang đăng nhập hoặc template mặc định của Google Drive/Docs (`Sign in - Google Drive`, `Google Docs: Sign-in`, `accounts.google.com`...).
5. **Ràng buộc chặt với số định danh (`CCCD`, `SĐT`, `Email`):** Bắt buộc đoạn trích, tiêu đề hoặc URL phải thực sự chứa chuỗi số định danh (kể cả khi bị tách bởi dấu cách/chấm/gạch); không áp dụng ngoại lệ giữ file tài liệu khi quét CCCD để tránh lọt văn bản không liên quan.
6. **Khử trùng lặp chuẩn hóa:** Chuẩn hóa giao thức `http/https`, tiền tố `www.`, dấu `/` cuối URL và giải mã liên kết chuyển hướng của Bing (`bing.com/ck/a`) cũng như DuckDuckGo (`uddg=`) trước khi kiểm tra trùng lặp.
7. **Chặn gửi số thẻ thanh toán (Card Guard):** Áp dụng kiểm tra Regex (13–19 chữ số, kể cả khi có dấu cách/gạch ngang) kết hợp thuật toán **Luhn** trên toàn bộ trường đầu vào ở cả Tab 1 và Tab 2; lập tức chặn truy vấn và cảnh báo nếu phát hiện chuỗi khớp số thẻ thật để tránh rủi ro tự làm lộ thông tin tài chính (self-leak) và cảm giác an toàn giả.

---

## 3. Lịch sử phát triển & Nhật ký xử lý lỗi (v1.0 → v9.0)

Bảng dưới đây ghi lại toàn bộ các lỗi kỹ thuật cốt lõi đã gặp qua từng phiên bản và giải pháp đã cố định trong mã nguồn để đảm bảo người bảo trì (hoặc AI sau này) không lặp lại vòng lặp lỗi cũ:

| Phiên bản | Tính năng & Cải tiến chính | Lỗi / Vấn đề kỹ thuật đã gặp | Cách xử lý triệt để (Không được lặp lại) |
| :--- | :--- | :--- | :--- |
| **v1.0** *(Python)* | Khởi tạo giao diện Tkinter cơ bản, quét tự động qua DuckDuckGo (`duckduckgo_search`) và Bing cơ bản. | • Gọi `DDGS()` đồng loạt quá nhanh dính `Ratelimit / 202 / 429`.<br>• Bing trả về link chuyển hướng mã hóa `bing.com/ck/a?...&u=a1...` gây trùng lặp URL và không nhìn ra domain thật. | • Áp đặt delay giữa các truy vấn và cơ chế `abort_engine` ngắt ngay nguồn bị rate-limit.<br>• Viết hàm `decode_bing_url()` cắt tiền tố `a1`, bù padding Base64 và giải mã ra URL gốc trước khi khử trùng. |
| **v2.0** *(Python)* | Bổ sung các nhóm Dork chuyên sâu (PDF/Office, Google Drive/Docs, Scribd/123doc, FB/Telegram, Pastebin/Notion/Trello) và tổ hợp nhiều trường thông tin. | • Chạy tổ hợp với nhiều Dork cùng lúc làm bùng nổ số lượng truy vấn, quét rất lâu và dễ cháy IP.<br>• Tên thư viện `duckduckgo_search` đổi sang `ddgs` trên các bản Python mới gây lỗi `ImportError`. | • Cho phép bật/tắt độc lập từng nhóm Dork.<br>• Dùng khối `try/except` tương thích cả hai tên package (đến v9.0 bỏ hẳn phụ thuộc này). |
| **v3.0** *(Python)* | Tích hợp các nguồn dùng API Key (Google qua Serper.dev, Yandex qua SerpApi, GitHub Code Search) và cơ chế lưu trữ bảo mật. | • Lưu API Key dạng plain-text dễ lộ khi chia sẻ thư mục.<br>• Người dùng tích nhầm checkbox khi chưa điền Key gây lỗi gọi API. | • Mã hóa file `osint_keys.enc` bằng **Windows DPAPI** gắn chặt với tài khoản Windows hiện tại.<br>• Ràng buộc kiểm tra ô nhập trước khi cho tích chọn Engine API. |
| **v4.0** *(Python)* | Chuyển sang giao diện **Dark Theme (Slate)**, bổ sung khung **Chi tiết đoạn trích** tự động bôi đỏ từ khóa khớp và cơ chế **che số CCCD** (`031******154`). | • Số CCCD hiển thị rõ trên màn hình và trong bảng kết quả dễ lộ thông tin nhạy cảm.<br>• Khi người dùng click lại vào ô CCCD để sửa thì bị sửa đè lên chuỗi dấu `*`. | • Dùng sự kiện `FocusIn`/`GotFocus` trả lại `raw_cccd` thật và `FocusOut`/`LostFocus` tự che 3 ký tự đầu/cuối; toàn bộ bảng hiển thị và log dùng `MaskSensitiveText()`, chỉ giữ URL thật ở tầng ngầm. |
| **v5.0** *(Python)* | Bổ sung **Tab 2: Sinh Link Thủ Công** với **40 Search Engine toàn cầu** kèm biến thể SĐT (`0...`, `+84...`, `84...`). | • Mở hàng loạt 30–50 tab cùng lúc gây tràn RAM, treo trình duyệt.<br>• Bắn liên tiếp nhiều tab vào cùng một Engine (Google/Yandex) bị bật Captcha ngay lập tức. | • Viết **RAM Guard** đọc `GlobalMemoryStatusEx`, ước tính ~180 MB/tab và cảnh báo khi chiếm ≥ 60% RAM trống.<br>• Dùng thuật toán chia vòng tròn (**Round-Robin**) xen kẽ các Engine và giữ đúng khoảng cách `same_engine_delay` giữa 2 tab cùng Engine. |
| **v6.0** *(Python)* | Tích hợp **Dịch đa ngôn ngữ tự động** theo ngôn ngữ bản địa của từng Engine (Gemini 2.5 Flash API + fallback Google Translate miễn phí). | • Các Engine khu vực (Baidu, Naver, Yandex, Yahoo JP...) hoặc Dark Web (Ahmia, Grayhat) không hiểu cú pháp Dork phức tạp hoặc dấu ngoặc kép `"..."`, trả về 0 kết quả. | • Phân tách rõ `mode="dork"` (dùng `WebQueries`) và `mode="raw"` (dùng `RawQueries`), đồng thời tự động tước bỏ ngoặc kép với `ahmia_web` và `grayhat`. |
| **v7.0** *(Python)* | Bổ sung hệ thống **Phân loại rủi ro 4 cấp** (`1 - Thấp` đến `4 - Rất cao`), **Nhật ký chẩn đoán Engine** và mở trình duyệt ẩn danh tự động. | • Bing tự động nới lỏng truy vấn và trả về hàng loạt trang rác (kể cả web 18+) kèm dòng `Missing: <từ khóa>` ở cuối đoạn trích.<br>• SerpApi Yandex trả về chuỗi `"Yandex hasn't returned any results..."` bị code nhầm là lỗi nghiêm trọng và ngắt luôn cả Engine. | • Bắt buộc dùng regex `StripMissingClause()` chặn mọi kết quả có từ khóa nằm sau `Missing:` và bật mặc định **Lọc cứng đoạn trích**.<br>• Bắt riêng thông báo `hasn't returned any results` của SerpApi để coi là 0 kết quả bình thường, không kích hoạt `AbortEngine`. |
| **v8.0** *(Python)* | Hoàn thiện chuẩn hóa tìm kiếm số định danh (CCCD/SĐT), lưu trữ **Lịch sử quét** và bộ lọc chặn trang đăng nhập/trang chủ Google Drive/Docs. | • Gói Free của Serper.dev trả `HTTP 400 ("not allowed for free")` khi truy vấn số CCCD thuần.<br>• Dork `GG Drive/Docs/Sheets` trên DuckDuckGo trả về toàn trang chủ/trang đăng nhập (`Sign in - Google Drive`, `Google Docs: Sign-in`) do ngoại lệ `keep_pdf_exception` nới lỏng quá mức. | • Bắt riêng lỗi `FREE_BLOCKED` của Serper để thử fallback bỏ ngoặc kép hoặc thông báo chuyển Tab 2.<br>• Viết hàm `IsGenericDriveOrLoginJunk()` chặn tuyệt đối các URL/tiêu đề trang chủ/login Drive/Docs và **cấm dùng ngoại lệ PDF/Docs** khi đang quét trường định danh (`cccd`). |
| **v9.0** *(C# WPF .NET 4.8)* | **Chuyển toàn bộ mã nguồn từ Python sang C# WPF (.NET Framework 4.8)**, đóng gói 1 file `.exe` duy nhất (~1–1.5 MB) bằng `Costura.Fody`, đổi SQLite sang `history.json`, thanh tiêu đề Dark tùy biến (`WindowChrome`), nút **Chọn hết Engine** ở Tab 1, nút **Bắt đầu quét** nền đỏ nổi bật và đặt **Xem lịch sử quét** ngoài cùng bên phải.<br> • Bổ sung cơ chế **Card Guard (Luhn Check)** chặn gửi số thẻ thanh toán (Visa/Mastercard/JCB).| • Đóng gói Python bằng PyInstaller phình dung lượng lên ~30 MB và khởi động chậm.<br>• SQLite kéo theo DLL native nặng không cần thiết.<br>• Gọi HTTPS trên .NET 4.8 có thể lỗi TLS nếu không ép giao thức.<br>• Đặt `app.ico` chỉ là `Resource` giúp hiện icon trên Title Bar/Taskbar nhưng file `.exe` ngoài Explorer vẫn bị icon trắng.<br>• Nạp lại phiên từ Lịch sử không bôi đỏ từ khóa trong khung Chi tiết do `_activeHighlightPatterns` bị rỗng.<br>• Cột chứa nút `Lưu toàn bộ Key (Mã hóa)` khóa cứng `Width="165"` làm cắt chữ ở màn hình DPI cao. <br>• Người dùng có thể nhập trực tiếp số thẻ Visa vào ô Từ khóa gây tự làm lộ thẻ qua log bên thứ ba/API dịch hoặc lưu thô vào history.json.| • Viết lại bằng C# WPF .NET 4.8 (`async/await` + `CancellationToken`), gộp `HtmlAgilityPack` + `Newtonsoft.Json` bằng `Costura.Fody` -> file `.exe` chỉ còn ~1–1.5 MB.<br>• Chuyển lưu lịch sử sang `history.json`, xóa bỏ toàn bộ phụ thuộc SQLite.<br>• Bắt buộc cấu hình `ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12` trong static constructor và parse DuckDuckGo trực tiếp qua `html.duckduckgo.com/html/` kèm giải mã `uddg=`.<br>• Khai báo `app.ico` ở cả **Build Action = Resource** lẫn **Project Properties -> Application -> Icon**.<br>• Khi nạp lịch sử (`LoadSelected`), tự động tách `KeywordsSummary` nạp lại vào `_activeHighlightPatterns`, đồng thời fallback lấy từ ô nhập nếu danh sách rỗng.<br>• Đặt `Width="Auto"` cho cột nút lưu Key để tự giãn vừa khít chữ trên mọi tỷ lệ DPI. <br>• Tích hợp kiểm tra chuỗi 13–19 chữ số kết hợp thuật toán Luhn trong SystemHelper.ContainsPaymentCardNumber() và chặn ngay ở cả Tab 1 lẫn Tab 2 kèm cảnh báo hướng dẫn dùng Email/SĐT thay thế.|
|**v10.0**|**• Tối ưu nhập liệu thông minh (Bỏ Checkbox thừa):** Loại bỏ 5 ô tích chọn trường thông tin. Người dùng chỉ cần gõ dữ liệu vào ô nào thì ô đó **tự động kích hoạt và sáng nền xanh lá đậm + chữ trắng nổi bật**, xóa trống sẽ tự tắt — loại bỏ hoàn toàn tình trạng quên tích hoặc tích nhầm ô trống.<br>• **Hỗ trợ phân trang cho Google (Serper.dev):** Bổ sung ô tùy chỉnh **`Max trang` (1–10)** ngay cạnh ô nhập Key Serper để lấy nhiều trang kết quả hơn (mặc định 3 trang ≈ 30 kết quả, tự dừng sớm nếu hết trang).<br>

---

## 4. Các lỗi đã phát hiện & Hạn chế hiện tại (Known Issues)

* **Serper.dev gói Free chặn truy vấn số định danh thuần:** Khi quét số CCCD đơn lẻ qua API Google (Serper), máy chủ thường trả `HTTP 400` theo chính sách chống dò dữ liệu cá nhân của gói miễn phí; người dùng cần mở qua **Tab 2 (Google VN / Global)** hoặc kết hợp thêm họ tên/địa danh.
* **Brave Search / Mojeek dễ chặn IP khi quét liên tục:** Hai engine này giới hạn tần suất khá gắt nếu quét nhiều Dork liên tiếp từ một IP dân cư.
* **Liên kết `.onion` từ Ahmia:** Chỉ hiển thị và cho phép copy URL, không mở trực tiếp bằng trình duyệt thường (cần dán vào Tor Browser).
* **Lưu lịch sử hiện áp dụng cho Tab 1:** Tab 2 (Sinh link thủ công) chưa lưu lịch sử danh sách URL đã sinh.

---

## 5. Lộ trình tính năng chưa xử lý (Pending Features)

* **Xuất báo cáo (Export):** Xuất kết quả Tab 1 và danh sách URL Tab 2 ra file `.csv`, `.xlsx` hoặc báo cáo `.html`.
* **Hỗ trợ Proxy Rotation (`proxies.txt`):** Cho phép người dùng nạp danh sách HTTP/SOCKS5 proxy riêng để xoay vòng khi gặp `403`/`429` (không dùng proxy miễn phí trôi nổi).
* **Lưu lịch sử cho Tab 2 & Tìm kiếm/Lọc nhanh trong `history.json`:** Cho phép lọc lại các phiên cũ theo từ khóa hoặc mức độ rủi ro.
* **Kiểm tra trạng thái sống (HTTP Status Check) cho URL:** Tùy chọn ping nhanh kiểm tra link còn tồn tại hay đã bị gỡ bỏ.

---

## 6. Bản quyền (License)

Dự án được phát hành theo giấy phép **[Non-Commercial Source-Available License](LICENSE)** — Copyright © 2026 **`@Kỹ sư Méo`**.

* **Được phép:** Tải về sử dụng miễn phí, đọc mã nguồn, học tập và tùy biến cho mục đích cá nhân / nghiên cứu phi thương mại.
* **Nghiêm cấm:** Thương mại hóa, mua bán lại dưới mọi hình thức, hoặc xóa/ẩn/sửa đổi thông tin tác giả **`@Kỹ sư Méo`** trên giao diện (UI) và tài liệu của phần mềm.
* Không được phép thương mại hóa, bán lại hoặc chỉnh sửa xóa bỏ thông tin tác giả `@Kỹ sư Méo`.
```[cite: 2]



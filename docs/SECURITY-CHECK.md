# 安全檢查紀錄

## 檢查對象

| 項目 | 內容 |
|---|---|
| 檢查日期 | 2026-12-23 |
| 版本 | 20261223_143958（檔案版本 2026.1223.1439.58） |
| 檔案 | `NetworkIndicatorTW.exe`，x64，64,728 位元組 |
| SHA-256 | `d5da832339492935770161661674e2abaa0861761567bfee00882388a51961f9` |
| 簽署者 | `CN=NetworkIndicatorTW`（自簽，Windows 不信任） |
| 憑證指紋（SHA-1） | `EE1A6DCED66D080798F1E68CB3E890A4C732102A` |
| 時間戳記 | DigiCert（`http://timestamp.digicert.com`），2026-12-23 14:39:59 |

## 結果

原始碼檢查未發現木馬行為。這是人工閱讀與關鍵字搜尋的結果，不等於防毒掃描或動態分析通過。

| 面向 | 原始碼中的實際行為 |
|---|---|
| 網路 | 只讀取本機網卡清單與位元組計數、TCP／UDP／ICMP 計數。沒有建立 socket、HTTP 或 DNS 查詢的程式碼。 |
| 啟動其他程式 | 只有使用者點選「網路連線」時，開啟 `System32\ncpa.cpl`。 |
| 登錄檔 | 只使用 `HKCU`。只在沒有任何 XML 設定檔時讀取 `HKCU\SOFTWARE\NetworkIndicatorTW`（移轉舊設定），不寫入也不刪除該機碼。在設定視窗按「確定」時，依「隨 Windows 啟動時載入」是否勾選，寫入或刪除 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `NetworkIndicatorTW`。 |
| 檔案 | 讀寫 `%APPDATA%\NetworkIndicatorTW\NetworkIndicatorTW.xml`（主檔名取自執行檔）。該檔不存在而舊版 `settings.xml` 存在時，複製一份沿用。儲存時建立該資料夾，寫入 `NetworkIndicatorTW.xml.tmp`、覆蓋原檔後刪除暫存檔。啟動時若沒有設定檔就會寫入一次。沒有其他檔案讀寫。 |
| P/Invoke | 只有 `GetTcpStatistics`（iphlpapi.dll）與 `DestroyIcon`（user32.dll）。 |
| 權限 | manifest 宣告 `asInvoker`，不要求系統管理員權限。 |
| 其他 | 未發現鍵盤或滑鼠掛鉤、剪貼簿存取、螢幕擷取、程序注入、動態載入程式碼或混淆。 |

另在執行檔中搜尋 `System.Net.Sockets`、`System.Net.Http`、`WebClient`、`WebRequest`、`TcpClient`、`UdpClient`、`SetWindowsHook`、`GetAsyncKeyState`、`WriteProcessMemory`，皆無符合。

## 已修正

- 「網路連線」原本以 `ncpa.cpl` 檔名開啟，改用 `System32` 完整路徑，避免開到其他位置的同名檔案。
- 讀取 XML 設定檔時停用外部實體解析。

## 防毒掃描

**未掃描。** 以 Microsoft Defender 的 `MpCmdRun.exe` 掃描本檔失敗（`0x80004005`；記錄檔顯示 `Product/Feature disabled`，`WinDefend` 服務為停止狀態）。沒有使用其他防毒軟體或線上服務掃描。

## 未涵蓋

- 動態分析（執行時的網路流量、檔案與登錄檔監控）。
- 本版執行檔的啟動測試：檢查時電腦上已有另一個安裝的程式實例在執行，因單一實例限制未啟動本版。
- .NET Framework 與 Windows 本身的元件。

# 網路活動指示器 NetworkIndicatorTW

Windows 系統匣的網路收發燈號。介面為正體中文，全程使用 Unicode，原始碼為 UTF-8。

功能參考 ITSamples 的 Network Activity Indicator，程式碼為重新撰寫，兩者沒有程式碼關係。

| 設定 | 網路流量 |
|---|---|
| ![設定](settings.png) | ![網路流量](traffic.png) |

| 網路統計 | 關於 |
|---|---|
| ![網路統計](stats.png) | ![關於](about.png) |

下載：[Releases](https://github.com/mybobtw/NetworkIndicatorTW/releases)。變更紀錄見 [CHANGELOG.md](CHANGELOG.md)，安全檢查見 [SECURITY-CHECK.md](SECURITY-CHECK.md)。

## 功能

- **系匣燈號**：接收與傳送分開閃爍，提供「兩台電腦」、「上下箭頭」、「雙燈號」三種樣式。
- **指示對象**
  - 全部介面：可勾選 TCP、UDP、ICMP 封包。
  - 所選介面：最多 3 個，各自一個系匣圖示，已選過的介面卡不會重複列出。
  - 所選介面未連線時，可顯示灰色圖示。
  - 「全部介面」的提示文字與「所有介面」流量不計入篩選驅動與虛擬網卡，避免重複計算。
- **閃爍時間**：全部介面 50 毫秒至 3 秒，個別介面 250 毫秒至 3 秒。
- **隨 Windows 啟動**。
- **網路流量視窗**：已接收、已傳送、即時速率、連線速度，可切換介面。
- **網路統計視窗**：TCP、UDP、ICMP 的各項計數。
- **右鍵選單**：關於、設定、網路流量、網路統計、網路連線、結束。雙擊圖示開啟網路流量。
- **設定頁**：圓弧頁籤，每頁用不同顏色區分；按鈕依功能分色（確定綠、取消紅、關閉藍灰）。

## 系統需求

- 64 位元 Windows 7 SP1 以後、Windows Server 2016 以後。不支援 32 位元系統與 Windows XP。
- .NET Framework 4.0 以上（Windows 8 以後內建）。
- 只在 Windows 11 實測過。

## 建置

不需要 Visual Studio，使用系統內建的 `csc.exe`（C# 5）。在命令提示字元切換到專案根目錄後執行（不簽章）：

```bat
set SIGN_NAME=none
build.cmd
```

產出：

- `build\NetworkIndicatorTW.exe`：x64 執行檔。
- `build\SHA256SUMS.txt`：執行檔的 SHA-256。

簽章：

- `SIGN_NAME` 是目前使用者「個人」憑證存放區（`CurrentUser\My`）內程式碼簽章憑證的主體名稱，未設定時為 `NetworkIndicatorTW`，設為 `none` 則略過簽章。
- 簽章需要 Windows SDK 的 `signtool.exe`，以及可連線到時間戳記伺服器 `timestamp.digicert.com` 的網路。

版本號碼依建置時間產生：產品版本為 `yyyyMMdd_HHmmss`，檔案版本為 `年.月日.時分.秒`。

## 驗證下載檔案

```bat
certutil -hashfile NetworkIndicatorTW.exe SHA256
```

結果應與 Release 附的 `SHA256SUMS.txt` 相同。

執行檔使用自簽憑證簽章，Windows 不信任此憑證，所以 SmartScreen 或簽章檢視畫面可能出現警告。不需要、也請不要為此安裝任何根憑證。

## 檔案

| 檔案 | 說明 |
|---|---|
| `src/NetworkIndicatorTW.cs` | 主要程式碼 |
| `src/AssemblyInfo.cs` | 執行檔的檔案資訊 |
| `src/NetworkIndicatorTW.manifest` | 視覺樣式、DPI、作業系統相容宣告 |
| `src/app.ico` | exe 圖示（16／24／32／48） |
| `build.cmd` | 建置、簽章、產生 SHA-256 |
| `docs/` | 說明文件（本檔）、變更紀錄、安全檢查紀錄與截圖 |
| `build/` | 建置產出，不納入版本控制 |

## 設定與資料

- 設定存放於 `%APPDATA%\NetworkIndicatorTW\NetworkIndicatorTW.xml`（主檔名與執行檔相同），不讀取舊版 ITSamples 的設定。儲存時會先寫入同目錄的 `NetworkIndicatorTW.xml.tmp`，再覆蓋原檔。
- 沒有 `NetworkIndicatorTW.xml` 時，啟動時先沿用同目錄舊版的 `settings.xml`（複製，原檔保留）；兩者都沒有時讀取先前版本在 `HKCU\SOFTWARE\NetworkIndicatorTW` 的設定（沒有則用預設值）並寫成 XML。原登錄檔機碼不會刪除。
- 開機啟動項為 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `NetworkIndicatorTW`。
- 不連線到任何外部網路，只讀取本機網卡與 TCP／UDP／ICMP 計數。

## 已知限制

- 「全部介面」模式依 TCP／UDP／ICMP 計數判斷活動，本機迴路流量也會讓燈號閃爍。
- 系匣燈號每 50 毫秒輪詢一次，閒置時 CPU 用量極低。

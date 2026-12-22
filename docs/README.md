# 網路活動指示器 NetworkIndicatorTW

Windows 系統匣的網路收發燈號。介面為正體中文，全程使用 Unicode，原始碼為 UTF-8。

功能參考 ITSamples 的 Network Activity Indicator，程式碼為重新撰寫，兩者沒有程式碼關係。

| 設定 | 網路流量 |
|---|---|
| ![設定](settings.png) | ![網路流量](traffic.png) |

| 網路統計 | 關於 |
|---|---|
| ![網路統計](stats.png) | ![關於](about.png) |

## 功能

- **系匣燈號**：接收與傳送分開閃爍，提供「兩台電腦」、「上下箭頭」、「雙燈號」三種樣式。
- **指示對象**
  - 全部介面：可勾選 TCP、UDP、ICMP 封包。
  - 所選介面：最多 3 個，各自一個系匣圖示，已選過的介面卡不會重複列出。
  - 所選介面未連線時，可顯示灰色圖示。
- **閃爍時間**：全部介面 50 毫秒至 3 秒，個別介面 250 毫秒至 3 秒。
- **隨 Windows 啟動**。
- **網路流量視窗**：已接收、已傳送、即時速率、連線速度，可切換介面。
- **網路統計視窗**：TCP、UDP、ICMP 的各項計數。
- **右鍵選單**：關於、設定、網路流量、網路統計、網路連線、結束。雙擊圖示開啟網路流量。
- **設定頁**：圓弧頁籤，每頁用不同顏色區分；按鈕依功能分色（確定綠、取消紅、關閉藍灰）。

## 系統需求

- Windows XP SP3 以後、Windows Server 2016 以後。
- .NET Framework 4.0 以上。Win7 以後與 Server 2016 內建，XP 需另外安裝。
- 只在 Windows 11 實測過。XP 與 Server 2016 是依 API 能力推斷，尚未驗證。

## 建置

不需要 Visual Studio，使用系統內建的 `csc.exe`（C# 5）。在專案根目錄執行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

產生 `build\NetworkIndicatorTW.exe`。刪除 `src\app.ico` 後重新建置，會自動重新產生圖示。

## 檔案

| 檔案 | 說明 |
|---|---|
| `src/NetworkIndicatorTW.cs` | 全部程式碼 |
| `src/NetworkIndicatorTW.manifest` | 視覺樣式、DPI、作業系統相容宣告 |
| `src/app.ico` | exe 圖示（16／24／32／48，XP 相容格式） |
| `build.ps1` | 建置腳本 |
| `makeico.ps1` | 由程式內的繪圖函式產生 `app.ico` |
| `build/` | 編譯產出的 exe（不納入版控） |
| `docs/` | 說明文件（本檔）與截圖 |

## 設定與資料

- 設定存放於 `HKCU\SOFTWARE\NetworkIndicatorTW`，不讀取舊版 ITSamples 的設定。
- 開機啟動項為 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 下的 `NetworkIndicatorTW`。
- 不連線到任何外部網路，只讀取本機網卡與 TCP／UDP／ICMP 計數。

## 已知限制

- XP 的網卡位元組計數為 32 位元，約 4 GB 會繞回。燈號不受影響，但流量速率偶爾會顯示「—」。
- 「全部介面」模式依 TCP／UDP／ICMP 計數判斷活動，本機迴路流量也會讓燈號閃爍。
- 系匣燈號每 50 毫秒輪詢一次，閒置時 CPU 用量極低。

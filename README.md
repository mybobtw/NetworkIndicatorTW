# 網路活動指示器（NetworkIndicatorTW）

Windows 系統匣網路收發燈號，介面為正體中文，全程使用 Unicode，原始碼為 UTF-8。
功能參考 ITSamples 的 Network Activity Indicator，程式碼為重新撰寫。

## 功能
- 系匣燈號：接收與傳送分開閃爍，3 種圖示樣式。
- 指示全部介面（TCP / UDP / ICMP 可勾選），或最多 3 個所選介面；介面未連線時可顯示灰色圖示。
- 閃爍時間、隨 Windows 啟動。
- 右鍵選單：關於、設定、網路流量、網路統計、網路連線、結束。雙擊圖示開啟網路流量。

## 需求
- Windows XP SP3 以後、Windows Server 2016 以後。
- .NET Framework 4.0 以上（Win7 以後、Server 2016 內建；XP 需另外安裝）。
- 只在 Windows 11 測試過，XP 與 Server 2016 為依 API 推斷。

## 建置
```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```
使用系統內建的 `csc.exe`（C# 5），不需要 Visual Studio。刪除 `app.ico` 後重建會重新產生圖示。

## 設定
存放於 `HKCU\SOFTWARE\NetworkIndicatorTW`；開機啟動項為 `HKCU\...\Run\NetworkIndicatorTW`。

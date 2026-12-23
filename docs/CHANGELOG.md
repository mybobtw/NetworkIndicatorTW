## 20261223_143958

- 設定檔改名為與程式主檔名相同（`NetworkIndicatorTW.xml`）；舊的 `settings.xml` 會複製沿用，原檔保留。

SHA-256（`NetworkIndicatorTW.exe`）：

```
d5da832339492935770161661674e2abaa0861761567bfee00882388a51961f9
```

## 20261223_143908

- 讀取 `settings.xml` 時停用外部實體解析（`XmlResolver = null`）。

SHA-256（`NetworkIndicatorTW.exe`）：

```
0a8638ff901dad806b49108c99e62c9dfe7e137f304e85351427023062d1ccd0
```

## 20261223_143656

- 目錄整理：原始碼放在 `src`、文件放在 `docs`、編譯後的執行檔放在 `build`。
- 建置改用 `build.cmd`，刪除舊建置與圖示產生腳本。
- 執行檔改為 x64，不支援 32 位元系統與 Windows XP。
- 加入檔案資訊、時間戳記版本號碼、自簽數位簽章（Windows 不信任此憑證）與 `SHA256SUMS.txt`。
- 「網路連線」改用 `System32\ncpa.cpl` 完整路徑開啟。
- 新增安全檢查紀錄。
- 提示文字限制為 63 字；計時器例外不再彈出當機對話框。
- 「全部介面」的位元組統計排除篩選驅動與虛擬網卡。
- 補償 32 位元位元組計數器回繞。
- 設定改存 `%APPDATA%\NetworkIndicatorTW\settings.xml`，先前存在登錄檔的設定會自動移轉。

SHA-256（`NetworkIndicatorTW.exe`）：

```
3a2b714ae5d2ec45724bad56613a2121712339e1f25ba25147eae1ab4c663b36
```

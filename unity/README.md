# Sand Tilt (Unity)

Game xếp xô hứng cát, 3D, cho Android. Unity 2022.3.62f3, URP 14. Có ba màn chơi, mỗi màn một tranh: thắng, thua, chơi lại, sang màn, tiếng, nhạc, rung, màn loading, bảng tạm dừng.

- Mở `Assets/_Project/Scenes/Game.unity`, bấm Play. `BucketSample.unity` là cảnh thử riêng cái xô.
- Chạy bài thử: đóng Unity rồi chạy `tools/test.ps1`; thêm `-Mode PlayMode` để máy chơi thật 20 giây và đo tiếng ra loa.
- Xem tranh, đo và chỉnh độ khó không cần mở Unity: `dotnet run -c Release` trong `../tools/man-choi` (các lệnh ghi ở đầu `Program.cs`).
- Dựng lại cảnh và vật liệu: menu **Sand Tilt > Rebuild scenes**. Không sửa `.unity`, `.asset`, `.mat`, `.meta` như file chữ.

## Chia phần

| Nơi | Việc |
|---|---|
| `Rules/` | Luật chơi thuần C#, không đụng tới Unity: cát rơi, băng chuyền, khay, tường, băng, khoá. Một bước là 1/60 giây |
| `Rules/Level.cs` | Ba màn (`All`), khay vẽ bằng chữ; `Samples` là năm khay thử để so với bản web |
| `Rules/PicturePainter.cs`, `Reef.cs`, `Seaside.cs`, `SandCastle.cs` | Tranh cát: mỗi điểm một màu, kèm chuyển động sau khi thắng |
| `Scripts/GameView.cs` | Nghe luật báo gì rồi diễn: xô lật, trượt, nhảy, nổ, thắng, thua |
| `Scripts/SandBoard.cs` | Khung tranh: cát đang rơi và bức tranh sống lúc thắng |
| `Prefabs/Toys/` | Xô (một gốc, bốn bản màu), bàn chơi, khung tranh, tường, băng, ổ khoá, chìa |
| `Art/Models/` | 52 file mô hình các prefab trên dùng |
| `Editor/ModelBaker.cs`, `Scripts/ToyMesh.cs` | Xưởng nặn mô hình: đổi số đo rồi chạy **Sand Tilt > Rebuild models**, file cũ được ghi đè nên cảnh không mất liên kết. Chỉnh tay trong prefab sẽ bị ghi đè |
| `Scripts/Bucket.cs`, `IceBlock.cs`, `Padlock.cs`, `Table.cs` | Cách các prefab đó cử động. Chỉ miệng xô, hạt cát và cát xoáy lúc thắng là hình tính lúc chơi |
| `Scripts/UI/Hud.cs` | Nút, số màn, số phần trăm, bàn tay chỉ và dòng nhắc cho người mới |
| `Scripts/UI/EndPanel.cs`, `LetterWord.cs` | Bảng sau khi thắng hoặc thua, có nút cất bảng đi để xem lại bàn; chữ lớn rơi từng cái |
| `Scripts/UI/RoundOutline.cs` | Viền chữ tròn đều, thay cho `Outline` có sẵn làm chữ nhỏ bị lem |
| `Languages/words.csv` | Mọi chữ trong game, mỗi cột một ngôn ngữ. Sửa ở đây rồi chạy **Sand Tilt > Update words from the file**; đừng sửa tay các bảng bên cạnh |
| `Languages/sheet-link.txt`, `Editor/WordSheet.cs` | Tạo file `sheet-link.txt` (không nằm trong repo), dán link Google Sheet vào (cùng các cột như `words.csv`, chia sẻ "ai có link đều xem được") rồi bấm **Sand Tilt > Pull words from Google Sheet**. Đóng APK cũng tự kéo. Sheet có lỗi thì giữ chữ cũ và báo lỗi. Có link thì chỉ sửa trên Sheet, vì lần kéo sau ghi đè file |
| `Scripts/UI/Language.cs`, `LocalText.cs` | Đổi ngôn ngữ và nhớ lựa chọn; chữ tự đổi theo |
| `Audio/`, `Scripts/Sounds.cs` | File tiếng và nơi phát; mỗi tên là một khoảnh khắc, kèm nhịp rung. Thu lại từ bản web: `node ../tools/thu-tieng/thu.mjs` |
| `Scripts/Haptics.cs` | Rung có độ mạnh trên Android 8 trở lên |
| `Prefabs/UI/`, `Scenes/Loading.unity` | Giao diện: sửa trực tiếp trong Unity. Menu **Sand Tilt > Reset menus** trả về bố cục gốc và xoá mọi chỉnh tay |
| `Art/UI/` | Ảnh nút, khung, biểu tượng, logo, icon. Vẽ lại: `node ../tools/ve-giao-dien/ve.mjs`; ảnh xô chụp từ xô 3D bằng **Sand Tilt > Bake bucket pictures** |
| `Fonts/` | Nunito Black, giấy phép OFL đi kèm |
| `Shaders/` | Nhựa bóng, hạt cát, băng, cát xoáy lúc thắng, viền đậm quanh xô bấm được |
| `Tests/` | So luật với bản web từng hạt (`web-trace.txt`, ghi lại bằng `node ../tools/web-trace.mjs`), hai luật chính, và máy chơi cẩn thận thắng được mọi màn |
| `Editor/Shots.cs` | Máy tự chơi và chụp ảnh ở mọi cỡ màn |

Mô hình 3D, nút và tiếng tự làm bằng công cụ trong repo, lưu thành file. Bốn tranh (cảnh biển, xô tím mở mắt, xô tím cười, icon) vẽ bằng AI Nano Banana theo lời tả và xô 3D của game; ba xô bạn trên màn loading là xô của icon đổi màu bằng code; logo do ChatGPT vẽ chữ và Gemini vẽ cát rồi ghép lại; bản gốc cùng lời tả ở `../tools/ve-giao-dien/goc`. Phông chữ Nunito dùng theo giấy phép OFL.

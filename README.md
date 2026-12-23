# Museum Companion: Bảo tàng Cổ vật Việt Nam (AR 26107)

App AR đồng hành tại triển lãm: quét thẻ hiện vật để xem mô hình 3D, đọc thông tin theo độ tuổi, nghe thuyết minh, làm quiz và chơi trò truy tìm "Hành trình nhà khảo cổ".

- **Unity:** `6000.5.0f1`, cài kèm module **Android Build Support** (gồm OpenJDK và Android SDK/NDK). **Cả nhóm phải dùng cùng một phiên bản.**
- **Máy để build:** Windows hoặc macOS. Vuforia không có thư viện cho Unity Editor trên Linux nên **không build được trên Linux**; máy Linux vẫn sửa mã nguồn, dùng Git và cài file APK có sẵn bằng `adb install -r MuseumCompanion.apk`.
- **AR:** Vuforia Engine, dùng Image Target. Không cần Google Play Services for AR.
- **Thảo** (nhóm trưởng): AR, nội dung, đánh giá. **Nam:** giao diện, trò chơi truy tìm, thử trên điện thoại. **Đức:** mô hình 3D, tương tác với mô hình.

---

## 0. Chạy nhanh (không cần Unity)

1. Tải `MuseumCompanion.apk` ở mục **Releases** của repo này, cài lên điện thoại Android 10 trở lên, 64-bit (cho phép cài từ nguồn không xác định).
2. In bộ thẻ `TheHienVat_A5_DenTrang.pdf` (cũng ở mục Releases): giấy A4 ngang, in đen trắng, tỉ lệ 100%, cắt theo dấu góc.
3. Mở app, cho phép camera, chọn độ tuổi, xem hướng dẫn nhanh (bấm nút **?** để xem lại), rồi quét thẻ.

## 1. Mở mã nguồn trong Unity

> **Clone xong chưa mở được ngay.** Repo không kèm gói Vuforia (138 MB, giấy phép của PTC không cho đăng lại) và license key. Mở Unity trước khi làm bước 2 sẽ gặp lỗi *Project has invalid dependencies*. Nếu chỉ muốn dùng thử app, làm theo mục 0.

**Bước 1. Clone bằng Git.** File *Download ZIP* có thể thiếu mô hình, ảnh và âm thanh, vì các file này nằm trong Git LFS.

```bash
git lfs install                 # chỉ cần làm 1 lần trên mỗi máy
git clone https://github.com/b1uekuns/MuseumCompanionAR-26107.git
```

> Nếu ảnh và mô hình chỉ là file text vài dòng, máy đó chưa cài Git LFS. Chạy `git lfs install` rồi `git lfs pull`.

**Bước 2. Thêm gói Vuforia 11.4.4.** Đăng nhập developer.vuforia.com, vào **Downloads**, tải bản cho Unity: `add-vuforia-package-11-4-4.unitypackage`. Gói `.tgz` cần dùng nằm bên trong file này. Chép file vừa tải vào thư mục `MuseumCompanionAR-26107`, mở PowerShell tại thư mục đó rồi chạy:

```powershell
tar -xzf add-vuforia-package-11-4-4.unitypackage "*4bbe65a3189fc4fd2ab6216ed72509fb/asset"
Move-Item 4bbe65a3189fc4fd2ab6216ed72509fb\asset Packages\com.ptc.vuforia.engine-11.4.4.tgz
```

Xong bước này, `Packages/` có file `com.ptc.vuforia.engine-11.4.4.tgz` nặng khoảng 138 MB. Trên macOS, thay dòng thứ hai bằng `mv 4bbe65a3189fc4fd2ab6216ed72509fb/asset Packages/com.ptc.vuforia.engine-11.4.4.tgz`.

**Bước 3. Thêm license key.** Tạo key miễn phí (Basic) ở developer.vuforia.com > **Plan & Licenses**, tạo file `Tools/vuforia_license.txt` (tự tạo thư mục `Tools/` nếu chưa có) và dán key vào đó.

**Bước 4. Mở project.** Mở **Unity Hub**, chọn **Add**, trỏ tới thư mục `MuseumCompanionAR-26107`, rồi mở bằng Unity `6000.5.0f1`. Lần mở đầu tiên mất vài phút để Unity tạo thư mục `Library`.

## 2. Vuforia Engine 11.4.4

- Package khai báo trong `Packages/manifest.json` là `file:com.ptc.vuforia.engine-11.4.4.tgz`, nên file `.tgz` phải có trong `Packages/` trước khi mở Unity (mục 1, bước 2).
- **License key không có trong repo.** Key nằm trong `Tools/vuforia_license.txt` (mục 1, bước 3), file này đã có trong `.gitignore`. Lệnh build **Museum > Build > Android APK** tự gán key trước khi build và xóa lại sau khi build xong, nên key không bao giờ bị commit.
- Muốn chạy thử trong Editor: chạy **Museum > Setup > Apply Vuforia license**; trước khi commit chạy **Museum > Setup > Clear Vuforia license from project**.
- Scene `ARScan` đã có **ARCamera** và **TargetLoader**. Target được tạo lúc chạy từ ảnh `Assets/_Project/Resources/Targets/<targetName>.jpg`, nên **không cần database từ Target Manager**.
- Test bằng webcam: chọn ARCamera, bấm *Open Vuforia Engine Configuration*, mục **Play Mode** chọn **Webcam**, rồi bấm Play và giơ thẻ trước webcam.

## 3. Build APK cho Android

1. Bật **Tùy chọn nhà phát triển** trên điện thoại (vào *Giới thiệu điện thoại*, chạm 7 lần vào *Số hiệu bản tạo*), rồi bật **Gỡ lỗi USB**.
2. Cắm cáp, chấp nhận hộp thoại "Cho phép gỡ lỗi USB" trên điện thoại.
3. Trong Unity:
   - Vào **File > Build Profiles**, chọn **Android**, bấm **Switch Platform** (chỉ lần đầu).
   - Chạy **Museum > Setup > Apply Android player settings**. Lệnh này đặt IL2CPP, ARM64, Android 10+ (Vuforia 11.4 yêu cầu API 29), màn hình dọc và package `com.nhom26107.museumcompanion`.
   - Kiểm tra *Scene List* có đủ `MainMenu`, `ARScan`, `Collection` theo đúng thứ tự.
   - Chạy menu **Museum > Build > Android APK**. File ra là `Builds/MuseumCompanion.apk` (thư mục `Builds/` đã được bỏ qua trong Git).
   - Cài lên điện thoại: `adb install -r Builds/MuseumCompanion.apk`, hoặc chép file APK sang điện thoại rồi mở để cài.
   - **Không dùng nút Build And Run của Unity:** nút này không tự gán license key nên app cài ra sẽ không quét được thẻ.
4. Lần build đầu mất 5–15 phút vì phải biên dịch IL2CPP. Các lần sau nhanh hơn.

**Lỗi thường gặp**

| Lỗi | Cách xử lý |
|---|---|
| `Project has invalid dependencies`, `com.ptc.vuforia.engine ... cannot be found` | Chưa có gói Vuforia trong `Packages/`: làm bước 2 ở mục 1 |
| `adb devices` không thấy điện thoại | Đổi cáp hoặc cổng USB, chấp nhận lại hộp thoại gỡ lỗi; hoặc chép file APK sang điện thoại để cài |
| `Android SDK not found` | Cài lại module Android Build Support trong Unity Hub (tick cả OpenJDK và SDK/NDK) |
| App mở ra màn hình đen ở scene quét | Chưa cấp quyền camera, hoặc build khi chưa có `Tools/vuforia_license.txt` (hay build bằng nút Build And Run) |
| `DllNotFoundException: VuforiaEngine.dll` | Đang mở project trên Linux. Build trên Windows hoặc macOS |
| Không nhận diện được thẻ | Thẻ in bị co giãn, nhăn, bóng hoặc thiếu sáng: in lại ở tỉ lệ 100%, giấy không bóng. Thẻ mới thêm: kiểm tra có ảnh `Resources/Targets/<targetName>.jpg` trùng `targetName` trong `artifacts.json` |

### Không có điện thoại bên cạnh
- **Test bằng webcam:** trong *Vuforia Engine Configuration > Play Mode*, chọn **Webcam**, rồi Play trong Editor và giơ thẻ trước webcam.

## 4. Cấu trúc thư mục

```
Assets/_Project/
  Scripts/Core/      Lớp lõi (Thảo): ArtifactData, ArtifactRegistry, AgeModeManager, ProgressManager, SceneFlow
  Scripts/UI/        Giao diện (Nam): AgeSelectUI, GuideUI, InfoPanelUI, QuizUI, HuntUI, CollectionUI, TimelineUI...
  Scripts/AR/        Code Vuforia (Thảo): RuntimeTargetLoader, ExhibitTarget
  Scripts/Interaction/  Xoay, phóng to, điểm chạm (Đức)
  Scripts/Editor/    Công cụ editor: ContentImporter, ProjectSetup, CoreSmokeTest
  Content/artifacts.json   NỘI DUNG GỐC: chỉ sửa nội dung ở đây
  Data/Artifacts/    ArtifactData asset (sinh tự động; gán model, ảnh, âm thanh ở đây)
  Resources/ArtifactDatabase.asset
  Scenes/            MainMenu (Nam), ARScan (Thảo), Collection (Nam)
  Art/Models|Textures|Materials   (Đức)
  Art/Audio          Thuyết minh: <id>_child.mp3, <id>_student.mp3, <id>_adult.mp3
  Prefabs/           Prefab mô hình: <id>.prefab
  Resources/Targets/ Ảnh thẻ, Vuforia tạo target từ đây lúc chạy
```

## 5. Dùng các lớp lõi

```csharp
using MuseumCompanion.Core;

// Tìm hiện vật theo tên Image Target của Vuforia
if (ArtifactRegistry.TryGetByTarget(targetName, out ArtifactData a)) { ... }

// Nội dung theo độ tuổi đang chọn
AgeLevel age = AgeModeManager.Current;
string text = a.GetDescription(age);
AudioClip clip = a.GetNarration(age);
List<QuizQuestion> quiz = a.GetQuiz(age);
AgeModeManager.Changed += lv => Refresh();   // nhớ hủy đăng ký trong OnDisable

// Tiến độ (KHÔNG tự lưu file riêng)
ProgressManager.Unlock(a);                    // true nếu đây là lần đầu
ProgressManager.RecordQuiz(a.id, correct, total);
ProgressManager.AwardBadge("zone_dongson");
ProgressManager.HuntStep++;                   // bước trò chơi truy tìm
ArtifactData next = ArtifactRegistry.NextAfter(a);

// Chuyển scene
SceneFlow.GoToScan();
```

Muốn sửa hoặc thêm hàm trong `Scripts/Core`, báo Thảo trước để không làm vỡ code của người khác.

## 6. Quy trình nội dung

1. Sửa `Assets/_Project/Content/artifacts.json` (UTF-8). Mỗi hiện vật có `description` và `clue` cho 3 mức tuổi, `hotspots` và `quiz`. Trường `ages` của câu hỏi nhận `All`, `Child`, `Student,Adult`...
2. Chạy **Museum > Content > Import artifacts.json**. Phần văn bản được cập nhật; model, ảnh, âm thanh và vị trí hotspot đã chỉnh tay được giữ nguyên.
3. Chạy **Museum > Content > Validate content** để xem các mục còn thiếu hoặc sai.
4. Chạy **Museum > Debug > Run core smoke test** để kiểm tra các lớp lõi.

Quy ước `targetName`: `A01_...` cho khu Đông Sơn, `B01_...` cho khu Gốm, `C01_...` cho khu Điêu khắc. Tên này **phải trùng chính xác** tên file ảnh thẻ trong `Assets/_Project/Resources/Targets/`.

## 7. Công cụ có sẵn (menu `Museum`)

| Menu | Việc |
|---|---|
| Content > Import / Validate | Nạp nội dung từ `artifacts.json`, kiểm tra mục thiếu |
| Cards > Configure target textures | Bật Read/Write cho ảnh thẻ (Vuforia tạo target lúc chạy) |
| Art > Setup models | Tạo vật liệu và prefab từ `Art/Models`, gán vào dữ liệu hiện vật, đặt điểm chạm trống |
| Art > Render previews | Xuất ảnh xem trước mô hình vào `Docs/Previews/` |
| Setup > Build ARScan UI | Dựng bảng thông tin và bộ giả lập quét thẻ trong scene ARScan |
| Setup > Install Vuforia scene | Sau khi import Vuforia: chép script AR, thêm AR Camera và TargetLoader (chạy 2 lần: lần 2 sau khi Unity biên dịch xong) |
| Debug > Run core smoke test | Test các lớp lõi |

**Test không cần điện thoại:** mở scene `MainMenu`, bấm Play, chọn tuổi. Ở scene ARScan, nhấn phím **1–0** để giả lập quét thẻ hiện vật 1–10, phím **Backspace** để giả lập mất thẻ.

**Lưu ý:** repo công khai chỉ gồm project Unity (mã nguồn, nội dung, mô hình, ảnh thẻ). Các script Python dựng mô hình, tạo thẻ và tài liệu nội bộ của nhóm không đưa vào đây; ứng dụng vẫn build và chạy đầy đủ.

## 8. Quy ước làm việc nhóm

- Nhánh `main` luôn build được. Mỗi người làm trên nhánh riêng, ví dụ `nam/exhibit-target`, `duc/drum-model`, `thao/core`, rồi merge sau khi chạy thử.
- **Mỗi scene có một người phụ trách**, không sửa scene của người khác. Muốn thêm gì vào scene người khác thì làm thành prefab rồi nhờ người đó kéo vào.
- Commit nhỏ, message rõ, dùng **đúng tên của mình** (`git config user.name "Ten Ban"`). Commit được dùng làm bằng chứng cho mục *Personal contribution* trong báo cáo tuần.
- Namespace: `MuseumCompanion.Core`, `MuseumCompanion.UI`, `MuseumCompanion.AR`, `MuseumCompanion.Interaction`.

# Ứng dụng Android Express Sky17 (Khách hàng · Tài xế · Cửa hàng · Quản trị)

Bốn ứng dụng Android độc lập, mỗi app là một "vỏ" bọc trang web Express Sky17 đã được host (Blazor Server) trong một WebView. Cả 4 dùng chung một mã nguồn C# (.NET 10 `net10.0-android`, thư mục `Sky17.Android/`). Ứng dụng nào được build do tham số `Sky17App` quyết định.

**Mỗi app mở thẳng vào trang đăng nhập của riêng nó.** Nếu người dùng đã đăng nhập đúng vai trò, trang đăng nhập tự chuyển vào trang chủ của app. Bên trong app không có nút chuyển sang trang đăng nhập của vai trò khác.

| App | `Sky17App` | Package | Mở trang | Sau khi đăng nhập | File APK | Icon |
|---|---|---|---|---|---|---|
| **Express Sky17** (khách hàng) | `customer` | `vn.sky17.customer` | `/login` | `/` | `sky17-customer.apk` | icon-customer |
| **Sky17 Tài xế** | `driver` | `vn.sky17.driver` | `/driver/login` | `/driver` | `sky17-driver.apk` | icon-driver |
| **Sky17 Cửa hàng** | `seller` | `vn.sky17.merchant` | `/seller/login` | `/seller` | `sky17-merchant.apk` | icon-store |
| **Sky17 Quản trị** | `admin` | `vn.sky17.admin` | `/admin/login` | `/admin` | `sky17-admin.apk` | icon-admin |

Icon lấy từ bộ nhận diện Express Sky17 (`branding/source`). `branding/generate.ps1` chuyển ảnh gốc (có nền và góc bo vẽ sẵn) thành adaptive icon tràn viền, để launcher của từng máy tự cắt theo hình tròn hoặc squircle. Quản trị viên vẫn có thể dùng web admin trên máy tính như cũ.

Mọi tính năng nằm trên web, nên **cập nhật web là app có tính năng mới ngay, không cần cài lại**. Phần native chỉ làm những việc trang web không tự làm được:

- **Chuông báo gốc** (`window.Sky17Native.ring/stopRing`, gọi từ `wwwroot/js/ringer.js`): phát nhạc chuông của điện thoại lặp lại, rung, hiện thông báo dạng heads-up hoặc toàn màn hình trên màn hình khóa. Có tác dụng **cả khi app đang chạy nền**.
- **Luôn kết nối (chỉ Tài xế, Cửa hàng)**: một foreground service ("Đang trực tuyến · sẵn sàng nhận chuyến") cùng partial wake lock giữ kết nối realtime khi tắt màn hình hoặc chuyển app. WebView không bị tạm dừng. Nút Back ở trang gốc chỉ đưa app xuống nền chứ không thoát. Màn hình luôn sáng khi app đang mở.
- **Quyền**: vị trí (hỏi ngay khi mở app Tài xế; khách hàng được hỏi khi bấm "Vị trí hiện tại") và thông báo (Android 13+). Có chọn ảnh khi tải ảnh món, gọi điện qua `tel:`. Bản đồ và chỉ đường mở bằng app bản đồ.
- **Giữ trong app**: chỉ trang thuộc máy chủ đã cấu hình được mở trong app; các trang khác mở bằng trình duyệt hoặc app tương ứng.
- **Mất mạng**: hiện trang "Không kết nối được máy chủ" có nút *Thử lại* và *Đổi địa chỉ máy chủ*.
- Hiển thị tràn viền (Android 15+), màu thanh trạng thái theo màu app. User-Agent có thêm `Sky17App/<app>/<version>`.

## Build

Yêu cầu: .NET SDK 10, workload Android (`dotnet workload install android`, hoặc `maui-android`), Android SDK (API 36) và JDK 17 trở lên.

```powershell
# 4 APK, địa chỉ web thật của bạn (https khuyến nghị):
./mobile/build-android.ps1 -BaseUrl https://sky17.ten-mien.vn

# Kèm chép APK vào wwwroot/downloads để người dùng tải ở <web>/tai-app:
./mobile/build-android.ps1 -BaseUrl https://sky17.ten-mien.vn -CopyToWeb

# Ký bằng keystore phát hành (bắt buộc dùng CÙNG một keystore cho mọi bản cập nhật):
keytool -genkeypair -v -keystore sky17.keystore -alias sky17 -keyalg RSA -keysize 2048 -validity 10000
./mobile/build-android.ps1 -BaseUrl https://sky17.ten-mien.vn -KeyStore .\sky17.keystore -KeyAlias sky17 -KeyPassword ***
```

Kết quả nằm ở `artifacts/android/`: `sky17-customer.apk`, `sky17-driver.apk`, `sky17-merchant.apk`, `sky17-admin.apk`. Mỗi APK chứa sẵn bản cho arm, arm64 và x64.

Build lẻ một hoặc vài app: `./mobile/build-android.ps1 -Apps driver,admin -BaseUrl https://...` (hoặc `dotnet publish mobile/Sky17.Android -c Release -f net10.0-android -p:Sky17App=admin -p:Sky17BaseUrl=https://...`).

Đổi logo/icon: thay file trong `branding/source` rồi chạy `powershell -ExecutionPolicy Bypass -File branding/generate.ps1`, sau đó build lại.

Lưu ý:
- **`https://` là bắt buộc trong thực tế**: điện thoại chỉ cho lấy GPS (vị trí tài xế, "vị trí hiện tại") trên trang https hoặc `localhost`. `http://` chỉ dùng để thử trong mạng nội bộ.
- Địa chỉ đã build sẵn chỉ là mặc định. Người dùng có thể đổi trong app (trang mất kết nối → *Đổi địa chỉ máy chủ*). Build với `Sky17BaseUrl` rỗng thì app hỏi địa chỉ ở lần mở đầu tiên.
- Không có `-KeyStore` thì APK được ký bằng khóa debug của máy build. Dùng để thử thì được, nhưng điện thoại chỉ cập nhật được app khi bản mới ký **cùng khóa** với bản cũ.

## Cài lên điện thoại

1. Mở `<web>/tai-app` trên điện thoại (hoặc gửi file APK) → *Tải APK*.
2. Mở file, cho phép *Cài ứng dụng không rõ nguồn gốc* cho trình duyệt hoặc trình quản lý file.
3. Mở app, cho phép **Thông báo** và **Vị trí**.
4. Tài xế và cửa hàng: vào *Cài đặt → Ứng dụng → Sky 17 Tài xế/Cửa hàng → Pin → Không hạn chế* để máy không tắt app khi tắt màn hình. Một số hãng (Xiaomi, Oppo, Vivo…) còn có mục *Tự khởi chạy* hoặc *Khóa app trong đa nhiệm*.

## Kiểm thử tự động

- `tests/e2e/full-flow.js`: toàn bộ quy trình trên trình duyệt (khách → cửa hàng nghe chuông → tài xế nghe chuông → giao, thu COD → admin đối soát) và kiểm tra không tràn ngang trên khổ điện thoại.
- `tests/e2e/android-apps.js`: điều khiển **chính các app trên máy ảo hoặc điện thoại** qua WebView (cần build với `-p:Sky17WebDebug=true` và `adb reverse tcp:<port> tcp:<port>`). Kiểm tra: app mở web, đăng nhập, chuông gốc khi có chuyến, **chuông khi app đang chạy nền**, hoàn thành chuyến trong app, khách đặt đơn bằng app.
- `tests/e2e/screenshots.js`: chụp các màn hình chính để duyệt giao diện.

Cả 3 script cần `playwright-core` (`npm i -g playwright-core`, hoặc biến `PLAYWRIGHT_CORE` trỏ tới gói) và Chrome đã cài.

## Giới hạn

- Khi app bị **đóng hẳn** (vuốt khỏi đa nhiệm và hệ điều hành dừng service), hoặc điện thoại tắt mạng, sẽ không có chuông. Muốn đánh thức app đã đóng hẳn thì cần Firebase Cloud Messaging (FCM). Phần này chưa làm, cần tài khoản Firebase.
- Bản iPhone: xem phần dưới.

# Ứng dụng iPhone (iOS)

Thư mục `Sky17.iOS/` là bản iPhone của 4 app trên: cùng cách làm (một mã nguồn C# .NET 10 `net10.0-ios`, WKWebView bọc trang web đã host), cùng tham số `Sky17App`, cùng bundle id, cùng trang mở đầu (trang đăng nhập riêng của từng app) và icon riêng cho từng app (`Icons/<app>/`, tạo bằng `branding/generate.ps1`).

| App | `Sky17App` | Bundle id | Mở trang |
|---|---|---|---|
| Express Sky17 | `customer` | `vn.sky17.customer` | `/login` |
| Sky17 Tài xế | `driver` | `vn.sky17.driver` | `/driver/login` |
| Sky17 Cửa hàng | `seller` | `vn.sky17.merchant` | `/seller/login` |
| Sky17 Quản trị | `admin` | `vn.sky17.admin` | `/admin/login` |

Phần native: `window.Sky17Native` cùng API với Android (`ring`, `stopRing`, `isRinging`, `notify`…), nên chuông "có chuyến/đơn mới" trên web tự dùng chuông của app: âm "ding-dong" lặp lại (kêu cả khi gạt im lặng), rung, banner thông báo. Ngoài ra: quyền vị trí/camera/ảnh, gọi điện (`tel:`), mở bản đồ và trang ngoài bằng app tương ứng, kéo xuống để tải lại, vuốt từ mép trái để quay lại, trang "Không kết nối được máy chủ" (Thử lại / Đổi địa chỉ máy chủ), màn hình luôn sáng khi mở app Tài xế/Cửa hàng. User-Agent có `Sky17App/<app>/<version>` như Android.

## Build (bắt buộc trên máy Mac)

Apple chỉ cho build, ký và cài app iPhone bằng Xcode trên macOS. Trên Windows chỉ biên dịch được phần C# để kiểm tra lỗi.

Chuẩn bị trên Mac: Xcode (bản mới nhất, mở một lần để cài thêm thành phần), .NET 10 SDK, `dotnet workload install ios`.

```bash
# Chạy thử trên Simulator (không cần tài khoản Apple):
open -a Simulator
./mobile/build-ios.sh --simulator --url http://localhost:5271            # cả 4 app
./mobile/build-ios.sh --simulator --apps driver --url https://sky17.ten-mien.vn

# File .ipa để cài lên iPhone thật / TestFlight / App Store:
./mobile/build-ios.sh --url https://sky17.ten-mien.vn \
  --sign "Apple Distribution: Ten cong ty (TEAMID)" \
  --profile-customer "Sky17 Customer" --profile-driver "Sky17 Driver" \
  --profile-seller "Sky17 Store" --profile-admin "Sky17 Admin"
```

Kết quả nằm ở `artifacts/ios/` (`sky17-<app>.ipa`, hoặc `sky17-<app>-simulator.app`).

## Cài lên iPhone

iPhone **không cài được file tải từ web** như APK. Có 3 cách, đều cần tài khoản Apple Developer (99 USD/năm):

1. **TestFlight** (khuyến nghị để thử với tài xế, cửa hàng): tải .ipa lên App Store Connect (app *Transporter*), mời người dùng qua email hoặc link công khai, tối đa 10.000 người, mỗi bản dùng 90 ngày.
2. **App Store**: phát hành công khai, cần Apple duyệt. App bọc web phải có chức năng riêng của app (chuông, thông báo, vị trí…) để không bị từ chối theo mục 4.2.
3. **Ad Hoc**: đăng ký UDID từng máy (tối đa 100 máy/năm), cài qua Apple Configurator hoặc link nội bộ.

Các bước một lần trên developer.apple.com: tạo 4 App ID (`vn.sky17.customer`, `vn.sky17.driver`, `vn.sky17.merchant`, `vn.sky17.admin`), chứng chỉ *Apple Distribution*, 4 provisioning profile (App Store hoặc Ad Hoc) và cài chúng vào máy Mac (mở file .mobileprovision).

## Giới hạn của bản iPhone

- iOS tạm dừng app khi ở nền sau vài giây, nên **chuông chỉ kêu khi app đang mở**. Để tài xế/cửa hàng nhận chuông khi app ở nền hoặc đã đóng cần push notification qua APNs (chứng chỉ push + gửi từ server). Phần này chưa làm.
- Chưa được build và chạy thử trên máy Mac/iPhone thật (dự án được viết và biên dịch trên Windows).

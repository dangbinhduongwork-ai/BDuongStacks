# Thành phần bên thứ ba

BDSharp.exe là bản dựng riêng của [scrcpy 5.1](https://github.com/Genymobile/scrcpy/tree/v5.1) theo Apache 2.0 (LICENSE.txt trong engine). scripts/build-sharp.ps1 đánh dấu và sửa screen.c để gọi bộ lọc của BDuongStacks, giữ nguyên server Android. Mã dựng ở Native/, shader dùng [NVIDIA Image Scaling](https://github.com/NVIDIAGameWorks/NVIDIAImageScaling/tree/35e13ba316c98eeecf16f37eae70ce88019911f6/NIS) (MIT, licenses/NIS.txt). Xem thêm licenses/llvm-mingw.txt cho công cụ [LLVM-MinGW](https://github.com/mstorsjo/llvm-mingw).

Xem [kiểm kê cho bản thử nghiệm](docs/COMMERCIAL.md). Danh sách dưới đây mô tả các thành phần dự kiến. Đối chiếu đúng tệp và mã nguồn tương ứng trước khi phân phối thương mại.

Giấy phép đi kèm nằm trong licenses và engine/LICENSE.txt. Không đóng gói mã thực thi của QtScrcpy hoặc DarkStacks.

- scrcpy 5.1, Genymobile, Apache-2.0. [Mã nguồn](https://github.com/Genymobile/scrcpy/tree/v5.1) · [Bản Windows](https://github.com/Genymobile/scrcpy/releases/tag/v5.1).
- DLL và ADB được lấy nguyên trạng từ gói trên. [Hướng dẫn build chính xác của upstream](https://github.com/Genymobile/scrcpy/tree/v5.1/app/deps).
- FFmpeg 9.1 · [mã nguồn](https://ffmpeg.org/releases/ffmpeg-9.1.tar.xz), LGPL 2.1 hoặc mới hơn. libusb 1.0.30 · [mã nguồn](https://github.com/libusb/libusb/archive/refs/tags/v1.0.30.tar.gz), LGPL 2.1 hoặc mới hơn. Thư viện được liên kết động và có thể thay bằng bản tương thích.
- BDSharp liên kết tĩnh bản SDL 3.4.22 đã sửa riêng. Phần chọn adapter Direct3D 11 và thử lại GPU mặc định nằm trong scripts/player-sdl.ps1 và Native/SelectAdapter.h. Giữ nguyên SDL3.dll của scrcpy chính thức.
- SDL 3.4.22 · [mã nguồn](https://github.com/libsdl-org/SDL/tree/release-3.4.22), zlib. dav1d 1.5.5 · [mã nguồn](https://downloads.videolan.org/pub/videolan/dav1d/1.5.5/dav1d-1.5.5.tar.xz), BSD 2-Clause.
- Android Debug Bridge, Android platform-tools 37.0.4 · [Android Open Source Project](https://android.googlesource.com/platform/packages/modules/adb/). Xem licenses/android-platform-tools.txt.
- Microsoft .NET 10 và WPF · [Runtime](https://github.com/dotnet/runtime) · [WPF](https://github.com/dotnet/wpf). Xem licenses/dotnet*.txt và licenses/desktop.txt.
- Microsoft.Windows.SDK.NET.Ref 10.0.19041 · Microsoft.Windows.SDK.NET.dll và WinRT.Runtime.dll phục vụ Windows Graphics Capture. [Điều khoản Windows SDK](https://aka.ms/WinSDKLicenseURL) · [C#/WinRT](https://github.com/microsoft/CsWinRT).
- Bộ cài được tạo bằng [Inno Setup](https://jrsoftware.org/isinfo.php).
- Định dạng bố cục được tham khảo từ [QtScrcpy](https://github.com/barry-ran/QtScrcpy/tree/dev/keymap) và [ví dụ BlueStacks](https://github.com/potpet07/free-fire-pc-bluestacks-cfg). Không phân phối cấu hình trò chơi của bên thứ ba.

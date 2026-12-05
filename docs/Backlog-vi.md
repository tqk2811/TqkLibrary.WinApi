# Backlog TqkLibrary.WinApi

Mục `[Cao]` xếp đầu. Xử lý xong mục nào thì xoá mục đó trong cùng commit với bản sửa.

### [Vừa] `SendWmTouch` truyền con trỏ `TOUCHINPUT` vào `WM_TOUCH`, không đúng hợp đồng của API

- **Vấn đề**: `lParam` của `WM_TOUCH` phải là handle `HTOUCHINPUT` để bên nhận gọi `GetTouchInputInfo`, không phải con trỏ tới struct `TOUCHINPUT`. Hơn nữa con trỏ này nằm trong bộ nhớ của process gọi, process khác không đọc được.
- **Vị trí**: `TqkLibrary.WinApi/Extensions.Touch.cs:63-72`.
- **Vì sao**: `ControlTouchAsync` gần như không bao giờ tạo được thao tác touch thật trên app đích. Nên dùng `InjectTouchInput`/`InjectSyntheticPointerInput`, hoặc ghi rõ hạn chế này trong doc.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `ScriptEngine.Dispose` không gọi `IActiveScript.Close`

- **Vấn đề**: `Close()` có khai báo trong interface nhưng không được gọi ở đâu cả. `Dispose` chỉ `ReleaseComObject` engine, trong khi engine vẫn giữ tham chiếu vòng tới `ScriptSite` và các named item.
- **Vị trí**: `TqkLibrary.WinApi/WindowsScriptEngine/ScriptEngine.cs:62,653-672`.
- **Vì sao**: theo hợp đồng Active Scripting, host phải gọi `Close` để phá vòng tham chiếu; không gọi thì rò engine cùng các object .NET đã đưa vào `SetNamedItem`. Kèm theo đó, `IntPtr dispatch` lấy từ `GetScriptDispatch` không được `Marshal.Release` (`ScriptEngine.cs:628,645`) nên mỗi lần `Parse`/`Eval` rò thêm một tham chiếu COM.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `RegisterSchemeUri.Register` hardcode mô tả và ghi vào HKCR (cần quyền admin)

- **Vấn đề**: mô tả scheme luôn là chuỗi mẫu `"URL: Foo Protocol"`; key ghi vào `HKEY_CLASSES_ROOT` nên cần quyền admin. (Phần so tên phân biệt hoa thường và thiếu `"%1"`/quote đã sửa 2026-12-06.)
- **Vị trí**: `TqkLibrary.WinApi/RegisterSchemeUri.cs:32`, `:28`.
- **Vì sao**: cần đổi API công khai (thêm tham số mô tả, tuỳ chọn ghi `HKCU\Software\Classes`), chờ user quyết.
- **Ngày ghi**: 2026-11-30.

### [Thấp] `GetProcessHandle` mở handle cho phép kế thừa

- **Vấn đề**: `OpenProcess_SafeHandle(standardRight, true, ProcessId)` đặt `bInheritHandle = true`.
- **Vị trí**: `TqkLibrary.WinApi/Helpers/ProcessHelper.cs:218`.
- **Vì sao**: mọi process con khởi chạy trong lúc handle còn mở đều kế thừa nó, giữ process đích không giải phóng được. Không có lý do gì cần kế thừa ở đây; nên đặt `false`.
- **Ngày ghi**: 2026-11-30.

### [Thấp] `HardWareId` không dispose object WMI và NRE khi thuộc tính null

- **Vấn đề**: `ManagementObject`/`ManagementObjectSearcher`/`ManagementObjectCollection` không được dispose. `dsk["VolumeSerialNumber"].ToString()` và `mo["SerialNumber"].ToString()` ném `NullReferenceException` khi WMI trả null (máy ảo hay gặp `SerialNumber` null). Ổ `c:` cũng bị hardcode.
- **Vị trí**: `TqkLibrary.WinApi/HardWareId.cs:18-49`.
- **Vì sao**: kiểu trả về đã là `string?` nhưng thực tế vẫn ném lỗi; rò COM object WMI.
- **Ngày ghi**: 2026-11-30.

### [Thấp] File chỉ còn code comment

- **Vấn đề**: `IPC/COPYDATA.cs` và `HookKeyRawInput.cs` bị comment toàn bộ (vẫn dùng API của gói `PInvoke` cũ).
- **Vị trí**: `TqkLibrary.WinApi/IPC/COPYDATA.cs`, `TqkLibrary.WinApi/HookKeyRawInput.cs`.
- **Vì sao**: code chết gây nhiễu; nên xoá hoặc port lại.
- **Ngày ghi**: 2026-11-30.

### [Thấp] Project test chỉ có một test rỗng

- **Vấn đề**: `TestMethod1` không assert gì (thân hàm bị comment), nên CI `test.yml` lúc nào cũng xanh mà không kiểm được gì.
- **Vị trí**: `TqkLibrary.WinApi.Test/UnitTest1.cs:9-14`.
- **Vì sao**: các phần thuần logic (`ScriptEngine.Eval`, `RegisterSchemeUri` trên HKCU, `BaseWmiDataQueryHelper`) test được mà không cần UI.
- **Ngày ghi**: 2026-11-30.

### [Thấp] `Capture(BitBlt)` xoá bitmap còn đang được select vào DC khi BitBlt lỗi

- **Vấn đề**: chỉ nhánh thành công mới `SelectObject(hdcDest, hOld)`; nhánh lỗi vào `finally` gọi `DeleteObject(hBitmap)` khi bitmap vẫn được chọn vào `hdcDest` (DeleteObject thất bại). Cửa sổ thu nhỏ (rect 0x0) làm `new Bitmap(0, 0)` ở nhánh PrintWindow ném `ArgumentException`.
- **Vị trí**: `TqkLibrary.WinApi/Extensions.Capture.cs:62-78`, `:29`.
- **Vì sao**: rò GDI object khi chụp lỗi lặp lại. Sửa: luôn select lại `hOld` trong `finally` trước khi xoá; trả `null` khi width/height <= 0.
- **Ngày ghi**: 2026-11-30.

### [Thấp] `MonitorHelper.GetLocationApp` lệch chỉ số màn hình khi một màn hình lỗi `GetMonitorInfo`/`GetDpiForMonitor`

- **Vấn đề**: `GetMonitorsInfo` và `GetMonitorsScale` bỏ qua phần tử lỗi nên hai danh sách không còn cùng chỉ số với `monitors`; `Skip(screenIndex).First()` có thể ném. Không có màn hình nào thì chia cho 0.
- **Vị trí**: `TqkLibrary.WinApi/Helpers/MonitorHelper.cs:58-80`, `:98-106`.
- **Vì sao**: lấy info màn hình này với scale của màn hình khác. Sửa: trả cặp (info, scale) theo từng HMONITOR, scale lỗi thì mặc định 1.0.
- **Ngày ghi**: 2026-11-30.

### [Thấp] `ProcessHelper.AllProcesses`/`GetProcessesByName` không dispose `Process`

- **Vấn đề**: `Process.GetProcesses()` trả các object giữ handle, chỉ lấy `Id` rồi bỏ, không `Dispose`.
- **Vị trí**: `TqkLibrary.WinApi/Helpers/ProcessHelper.cs:263-277`.
- **Vì sao**: rò handle tới khi GC finalize. Sửa: dispose từng `Process` sau khi lấy `Id`, hoặc dùng Toolhelp snapshot sẵn có.
- **Ngày ghi**: 2026-11-30.

### [Thấp] WMI: `Query` không dispose `ManagementObject`, parse ngày giờ sai với múi giờ âm lẻ phút

- **Vấn đề**: vòng `foreach (ManagementObject mo ...)` không dispose `mo`. Trong parse `DateTime`, offset âm không chẵn giờ (vd `-330`) cho `min = -30` nên chuỗi thành `-05:-30` và `TryParseExact` thất bại, thuộc tính để null.
- **Vị trí**: `TqkLibrary.WinApi/WmiHelpers/BaseWmiDataQueryHelper.cs:78-83`; `TqkLibrary.WinApi/WmiHelpers/BaseWmiData.cs:35-40`.
- **Vì sao**: rò COM object; mất giá trị ngày ở một số múi giờ. Sửa: `using (mo)`; dùng `Math.Abs` cho giờ/phút và tự thêm dấu, hoặc `ManagementDateTimeConverter.ToDateTime`.
- **Ngày ghi**: 2026-11-30.

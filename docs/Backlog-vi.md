# Backlog TqkLibrary.WinApi

Mục `[Cao]` xếp đầu. Xử lý xong mục nào thì xoá mục đó trong cùng commit với bản sửa.

### [Cao] `KeyboardHook` đọc `lParam` sau khi hook callback đã trả về

- **Vấn đề**: `HookCallback` đẩy việc lên `ThreadPool.QueueUserWorkItem`, và lambda gọi `Marshal.ReadInt32(lParam)` trên thread pool. Con trỏ `KBDLLHOOKSTRUCT` chỉ hợp lệ trong lúc callback đang chạy; lúc lambda chạy thì callback đã gọi `CallNextHookEx` và trả về rồi.
- **Vị trí**: `TqkLibrary.WinApi/HookEvents/KeyboardHook.cs:87-91`.
- **Vì sao**: `VirtualKeyCode` có thể ra phím sai hoặc rác, tệ nhất là access violation. `MouseHook` đã làm đúng (chép struct trước khi queue, `MouseHook.cs:78`); keyboard cần đọc `vkCode` ra biến local trước khi queue.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `RegisterSchemeUri.Register` so tên scheme phân biệt hoa thường nên ghi đè handler của app khác

- **Vấn đề**: kiểm tồn tại bằng `x.Equals(scheme)` (phân biệt hoa thường), trong khi key registry không phân biệt. Gọi với `"MyApp"` khi đã có `"myapp"` thì kiểm tra bị lọt, `CreateSubKey` mở lại key cũ và ghi đè `shell\open\command`. Thêm nữa, command được ghi đúng nguyên `exePath`: không bọc nháy, không có `"%1"`, nên app không nhận được URI, và đường dẫn có dấu cách sẽ bị Windows tách sai (lỗ hổng unquoted path). Mô tả cũng bị hardcode là `"URL: Foo Protocol"`.
- **Vị trí**: `TqkLibrary.WinApi/RegisterSchemeUri.cs:24,31,34`, `TqkLibrary.WinApi/RegisterSchemeUri.cs:47`.
- **Vì sao**: phá handler của ứng dụng khác, và scheme đăng ký xong thì không dùng được với URI có tham số. Nên dùng `OpenSubKey` (không phân biệt hoa thường), ghi `"\"{exePath}\" \"%1\""`, và cân nhắc ghi vào `HKCU\Software\Classes` (không cần quyền admin).
- **Ngày ghi**: 2026-11-30.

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

### [Vừa] `KeyState.IsDown` kiểm sai bit

- **Vấn đề**: `GetKeyState` báo phím đang nhấn bằng bit cao (`0x8000`), nhưng code kiểm `(Val >> 8 & 0x1)` tức bit 8.
- **Vị trí**: `TqkLibrary.WinApi/Structs/KeyState.cs:24`.
- **Vì sao**: `IsDown` gần như luôn `false`. Sửa: `Val < 0` hoặc `(Val & 0x8000) != 0`.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `SendCharAsKey` đảo ngược Shift cho chữ cái và không bao giờ nhả Shift

- **Vấn đề**: nhánh `97..122` (chữ thường) bật Shift khi CapsLock tắt, nhánh `65..90` (chữ hoa) không bao giờ bật Shift (comment cũng ghi ngược A-Z/a-z). Shift được gửi `WM_KEYDOWN` sau phím chính, và dòng "nhả" Shift lại gửi `WM_KEYDOWN` lần nữa thay vì `WM_KEYUP`. `'/'` và `'?'` map vào `VK_DIVIDE` (phím `/` của numpad) thay vì `VK_OEM_2` (`0xBF`).
- **Vị trí**: `TqkLibrary.WinApi/Extensions.Keyboard.cs:57-65`, `:92-96`, `:30`, `:41`.
- **Vì sao**: app đích đọc `WM_KEYDOWN`/trạng thái Shift sẽ nhận sai hoa/thường và kẹt Shift. Sửa: Shift khi (chữ hoa XOR CapsLock), gửi Shift down trước phím, Shift up bằng `WM_KEYUP`, dùng `VK_OEM_2`.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `Extensions.Resize` chỉ đổi kích thước khi cả rộng lẫn cao đều khác, và đổi Z-order

- **Vấn đề**: điều kiện `size.Width != width && size.Height != height` nên chỉ khác một chiều thì bỏ qua mà vẫn trả `true`. `SetWindowPos` truyền `hWndInsertAfter = default` (`HWND_TOP`) mà không có `SWP_NOZORDER`/`SWP_NOMOVE`.
- **Vị trí**: `TqkLibrary.WinApi/Extensions.cs:24-30`.
- **Vì sao**: `LdPlayer/MemuAndroidEmulatorHelper.Resize` báo thành công mà cửa sổ không đổi; cửa sổ bị đưa lên trên. Sửa: dùng `||`, thêm `SWP_NOZORDER | SWP_NOMOVE | SWP_NOACTIVATE`.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `ControlTouchSwipeAsync` chia cho 0 khi `duration < step`

- **Vấn đề**: `times = duration / step` không chặn dưới, rồi `(to.X - from.X) / times`. Ngoài ra bước nguyên bị làm tròn về 0 khi `times` lớn hơn quãng dịch (bản chuột `ControlLSwipeAsync` đã sửa bằng `Math.Max(1, ...)` và nhân trước chia sau).
- **Vị trí**: `TqkLibrary.WinApi/Extensions.Touch.cs:92-103`.
- **Vì sao**: `DivideByZeroException`; swipe ngắn đứng yên rồi nhảy ở bước cuối. Sửa: làm giống `Extensions.Mouse.cs:43-55`.
- **Ngày ghi**: 2026-11-30.

### [Vừa] Hook không báo lỗi khi `SetWindowsHookEx` thất bại và sự kiện có thể tới sai thứ tự

- **Vấn đề**: `SetupHook` gán thẳng kết quả `SetWindowsHookEx` vào `WindowsHookExHandle` mà không kiểm `IsInvalid`/`GetLastWin32Error`; handle invalid khác null nên các lần `SetupHook` sau cũng không thử lại. Mỗi sự kiện được `ThreadPool.QueueUserWorkItem` riêng nên `KeyDown`/`KeyUp`, `LBUTTONDOWN`/`MOUSEMOVE` có thể tới handler đảo thứ tự và song song.
- **Vị trí**: `TqkLibrary.WinApi/HookEvents/MouseHook.cs:55-66`, `:78-84`; `TqkLibrary.WinApi/HookEvents/KeyboardHook.cs:54-65`, `:87-91`.
- **Vì sao**: hook im lặng không chạy; logic phụ thuộc thứ tự (combo phím, kéo chuột) sai ngẫu nhiên. Sửa: ném `Win32Exception` khi handle invalid; đẩy sự kiện qua một queue/channel tuần tự (một consumer).
- **Ngày ghi**: 2026-11-30.

### [Vừa] `WindowHelper.Title` dùng `SendMessage(WM_GETTEXT)` không timeout, treo nếu cửa sổ đích bị treo

- **Vấn đề**: khi `GetWindowText` trả 0, code gửi `WM_GETTEXTLENGTH`/`WM_GETTEXT` bằng `SendMessage` đồng bộ tới cửa sổ có thể thuộc process khác. `ToString()` và `IsAltTabWindow`/`AllAltTabWindows` đều gọi `Title`.
- **Vị trí**: `TqkLibrary.WinApi/Helpers/WindowHelper.cs:63-70`, `:268`, `:407`.
- **Vì sao**: liệt kê cửa sổ (hoặc debugger hiện `ToString`) treo vô hạn khi gặp app "Not Responding". Sửa: `SendMessageTimeout` với `SMTO_ABORTIFHUNG` và timeout ngắn.
- **Ngày ghi**: 2026-11-30.

### [Vừa] `RegisterSchemeUri.Register` ghi lệnh mở không có `"%1"` và không quote đường dẫn

- **Vấn đề**: `shell\open\command` được đặt bằng đúng `exePath`, không có `"%1"` nên app không nhận URI; đường dẫn có dấu cách không được bọc nháy. Mô tả cũng là chuỗi mẫu `"URL: Foo Protocol"`.
- **Vị trí**: `TqkLibrary.WinApi/RegisterSchemeUri.cs:31-34`.
- **Vì sao**: scheme đăng ký xong mở app nhưng mất tham số URI; đường dẫn có cách có thể chạy nhầm file. Sửa: ghi `"<exePath>" "%1"`, cho truyền mô tả.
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

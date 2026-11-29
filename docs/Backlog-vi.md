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

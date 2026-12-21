# WakeMe

WakeMe giúp laptop Windows tự thức từ **Sleep** hoặc **Hibernate** theo lịch. Bạn cũng có thể giữ máy thức khi cần chạy công việc lâu.

> **Hãy cắm sạc và giữ dây sạc kết nối đến giờ hẹn.** Khi chỉ dùng pin, bạn vẫn có thể chỉnh và lưu lịch. Để tránh hao pin, WakeMe không hỗ trợ tự đánh thức hoặc giữ máy thức khi dùng pin.

![Giao diện WakeMe với Quick Wake, Daily schedule và Keep awake](docs/wakeme.png)

## 1. Mở WakeMe

1. Trên GitHub, chọn **Code → Download ZIP** rồi giải nén.
2. Mở thư mục vừa giải nén và nhấp đúp `Run.cmd`. Máy cần có .NET Framework 4.x. Bạn không cần cài Visual Studio.
3. Từ lần sau, mở `WakeMe.exe`. Khi cập nhật mã nguồn, đóng WakeMe rồi chạy lại `Run.cmd`.

## 2. Kiểm tra Allow wake timers trong Windows

**Allow wake timers** cho phép Windows đánh thức máy theo lịch. Kiểm tra mục này trước khi dùng **Quick Wake** hoặc **Daily schedule**. Nếu chỉ dùng **Keep awake**, bạn có thể bỏ qua bước này.

1. Nhấn **Win + R**, nhập `powercfg.cpl` rồi nhấn **Enter** để mở **Power Options**.
2. Ở dòng có dấu chọn, bấm **Change plan settings**.
3. Bấm **Change advanced power settings**.
4. Mở **Sleep** rồi mở **Allow wake timers**.
5. Ở **Plugged in**, chọn **Enable**. Nếu đã là **Enable**, bạn không cần chỉnh gì thêm. Giữ nguyên **On battery**.
6. Nếu đã thay đổi, bấm **Apply** rồi **OK**.

WakeMe không tự thay đổi **Power Options**. Nếu máy không hiển thị **Allow wake timers**, hãy thử tại chỗ trước khi dùng từ xa.

## 3. Sử dụng WakeMe

| Trên giao diện | Cách dùng |
| --- | --- |
| **One-time wake → Quick Wake** | Lưu công việc rồi bấm **Quick Wake**. Máy vào **Sleep** ngay và được hẹn thức sau 1 phút. |
| **Daily schedule** | Bấm vào giờ, chọn giờ và phút rồi bấm **Save**. Chuyển công tắc sang **On**. Lịch mới mặc định là **08:00**, trạng thái **Off**. |
| **Keep awake** | Chuyển sang **On** để ngăn máy tự vào **Sleep** khi bạn không thao tác. Có thể thu nhỏ app. Màn hình vẫn có thể tắt. |

- Nếu **Quick Wake** bị mờ, hãy kiểm tra dây sạc, chuyển **Keep awake** sang **Off** và kiểm tra xem còn lịch một lần đang chờ hay không.
- Với **Daily schedule**, bạn có thể đóng WakeMe sau khi lưu. Giữ tài khoản Windows đăng nhập. Bạn có thể khóa màn hình bằng **Win + L**.
- **Keep awake** dừng khi bạn chọn **Off**, rút sạc hoặc đóng app. Nếu thao tác gập nắp được đặt thành **Sleep**, máy vẫn ngủ khi bạn gập nắp.

## 4. Thử trước khi dùng từ xa

Thử **Quick Wake** khi bạn đang ở cạnh máy. Để thử **Hibernate**, đặt **Daily schedule** sau giờ hiện tại vài phút, bật **On** rồi chọn **Hibernate** trong Windows. Giờ thức thực tế tùy máy. WakeMe không bật máy sau **Shut down**.

Ở lần mở đầu tiên, WakeMe tự tạo các tác vụ còn thiếu trong **Task Scheduler Library**. `AutoWake_Once_me` dùng cho **Quick Wake** và `AutoWake_Daily_me` dùng cho **Daily schedule**. Bạn không cần xóa tác vụ sau mỗi lần dùng.

## Mã nguồn và cách chạy

- **WakeMe.cs** chứa giao diện C# WinForms và phần điều khiển Windows Task Scheduler. **WakeMe.ico** là biểu tượng của app.
- **build.ps1** gọi **build.cmd** để biên dịch mã nguồn thành **WakeMe.exe** bằng trình biên dịch .NET Framework 4.x trên Windows. Đóng bản đang chạy trong thư mục này trước khi biên dịch lại.
- **check.ps1** là công cụ kiểm thử tùy chọn. Nó đặt thử lịch một lần sau 3 và 15 phút rồi xóa giờ hẹn thử. Chỉ chạy trong thư mục dự án trên tài khoản thử nghiệm vì script dùng tác vụ Windows thật.

Mở PowerShell trong thư mục dự án và chạy từng dòng sau để biên dịch rồi mở ứng dụng.

```powershell
.\build.ps1
.\WakeMe.exe
```

## Phụ lục · Tạo lịch thủ công (tùy chọn)

Bỏ qua phần này nếu bạn chạy app bình thường. Hai cách thủ công dưới đây tạo lịch hằng ngày **đang bật** nếu lịch chưa tồn tại.

### Cách 1 · Dán lệnh vào Windows PowerShell

Đăng nhập bằng tài khoản Windows sẽ dùng WakeMe. Mở **Windows PowerShell**, sao chép cả khối dưới đây rồi nhấn Enter. Có thể đổi `08:00` trước khi chạy. Lệnh bỏ qua tác vụ đã tồn tại, kể cả lịch đang tắt.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $hour = '08:00'
    $user = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive -RunLevel Limited
    $action = New-ScheduledTaskAction -Execute "$env:SystemRoot\System32\cmd.exe" -Argument '/d /c exit 0'
    $settings = New-ScheduledTaskSettingsSet -WakeToRun -ExecutionTimeLimit (New-TimeSpan -Minutes 1)
    $start = [datetime]::Today.Add([TimeSpan]::ParseExact($hour, 'hh\:mm', $null))
    if ($start -le (Get-Date)) { $start = $start.AddDays(1) }
    $trigger = New-ScheduledTaskTrigger -Daily -At $start -DaysInterval 1
    $existing = (Get-ScheduledTask -TaskPath '\').TaskName

    if ($existing -notcontains 'AutoWake_Once_me') {
        Register-ScheduledTask -TaskPath '\' -TaskName 'AutoWake_Once_me' -Action $action -Principal $principal -Settings $settings -Description 'WakeMe | One-time wake for current user | AC only'
    }
    if ($existing -notcontains 'AutoWake_Daily_me') {
        Register-ScheduledTask -TaskPath '\' -TaskName 'AutoWake_Daily_me' -Action $action -Principal $principal -Settings $settings -Trigger $trigger -Description "WakeMe | Daily at $hour | AC only"
    }
}
```

### Cách 2 · Dùng giao diện

1. Thực hiện trước lần chạy đầu tiên nếu muốn tự cấu hình. App sẽ tự tạo lịch một lần nếu bạn chỉ tạo lịch hằng ngày.
2. Nhấn **Win + R**, nhập `taskschd.msc`, nhấn Enter. Chọn **Task Scheduler Library** ở bên trái. Nếu đã có `AutoWake_Daily_me`, kiểm tra cấu hình trước khi sửa để tránh ghi đè lịch khác.
3. Chọn **Create Task…**. Trong **General**, nhập tên `AutoWake_Daily_me`, dùng tài khoản hiện tại, chọn **Run only when user is logged on** và bỏ chọn **Run with highest privileges**.
4. Trong **Triggers → New…**, chọn **On a schedule → Daily**, đặt giờ, nhập `1` vào **Recur every**, đánh dấu **Enabled** và bấm **OK**. Chỉ tạo một trigger.
5. Trong **Actions → New…**, chọn **Start a program**. Nhập `C:\Windows\System32\cmd.exe` vào **Program/script** (điều chỉnh nếu Windows nằm ở ổ khác). Nhập chính xác `/d /c exit 0` vào **Add arguments (optional)** rồi bấm **OK**. Lệnh này kết thúc ngay sau khi máy thức.
6. Trong **Conditions**, chọn **Start the task only if the computer is on AC power**, **Stop if the computer switches to battery power** và **Wake the computer to run this task**. Bỏ chọn **Start the task only if the computer is idle for** và **Start only if the following network connection is available**. Nhấn **OK**.
7. Quay lại WakeMe để xem giờ đã lưu. Nếu danh sách trong Task Scheduler chưa cập nhật, nhấn **F5**.

Nếu muốn tạo cả lịch một lần bằng tay, dùng **Create Task…** với tên `AutoWake_Once_me`. Sao chép chính xác dòng dưới vào **Description**, để trống **Triggers** và dùng cùng thiết lập General, Actions, Conditions như trên. WakeMe sẽ thêm giờ chạy khi bạn bấm **Quick Wake**.

```text
WakeMe | One-time wake for current user | AC only
```

# WakeMe

Hẹn giờ đánh thức laptop Windows từ Sleep hoặc Hibernate khi cắm sạc.

![Giao diện WakeMe với hai mục hẹn một lần và hằng ngày](docs/wakeme.png)

## Chạy nhanh trên Windows

1. Clone repo hoặc chọn **Code → Download ZIP** trên GitHub và giải nén.
2. Mở thư mục chứa mã nguồn rồi nhấp đúp **Run.cmd**. Script biên dịch WakeMe bằng .NET Framework 4.x có trên máy và mở app. Không cần Visual Studio. Nếu thiếu trình biên dịch, kiểm tra .NET Framework 4.x.
3. Từ lần sau, mở **WakeMe.exe**. Sau khi cập nhật mã nguồn, đóng app rồi chạy **Run.cmd** lần nữa.

Lần đầu mở, app tự tạo các tác vụ còn thiếu trong **Task Scheduler Library** của tài khoản Windows hiện tại. App giữ nguyên các lịch đã có. Nếu lịch hằng ngày đang tắt, bấm **Bật lịch** trước khi chỉnh giờ.

| Tác vụ | Khi mới tạo | Trong WakeMe |
| --- | --- | --- |
| `AutoWake_Once_me` | Chưa có giờ hẹn | Nhập số phút rồi bấm **Đặt hẹn** hoặc **Hủy hẹn** |
| `AutoWake_Daily_me` | Tắt, giờ mặc định 10:00 | Chọn giờ rồi bấm **Lưu giờ**, hoặc chọn **Tắt lịch** / **Bật lịch** |

## Kiểm tra trước khi dùng từ xa

- Nhấn **Win + R**, nhập `powercfg.cpl`. Vào **Change plan settings → Change advanced power settings → Sleep → Allow wake timers**. Nếu có mục này, đặt **Plugged in** thành **Enable**.
- Cắm sạc, giữ phiên Windows đăng nhập và thử **Đặt hẹn** sau 3 phút. Bạn có thể đóng app rồi chọn Sleep hoặc Hibernate. Thử riêng từng chế độ trước khi dùng từ xa vì khả năng đánh thức tùy máy.
- Sau khi chạy, lịch một lần có thể vẫn hiện trong thư viện. Không cần xóa. WakeMe dùng lại nó cho lần hẹn sau. Hai lịch này không bật máy từ Shutdown.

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

Đăng nhập bằng tài khoản Windows sẽ dùng WakeMe. Mở **Windows PowerShell**, sao chép cả khối dưới đây rồi nhấn Enter. Có thể đổi `10:00` trước khi chạy. Lệnh bỏ qua tác vụ đã tồn tại, kể cả lịch đang tắt.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    $hour = '10:00'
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
4. Trong **Triggers → New…**, chọn **On a schedule → Daily**, đặt giờ, chọn **Recur every 1 days**, đánh dấu **Enabled** và bấm **OK**. Chỉ tạo một trigger.
5. Trong **Actions → New…**, chọn **Start a program**. Nhập `C:\Windows\System32\cmd.exe` vào **Program/script** (điều chỉnh nếu Windows nằm ở ổ khác). Nhập chính xác `/d /c exit 0` vào **Add arguments** rồi bấm **OK**. Lệnh này kết thúc ngay sau khi máy thức.
6. Trong **Conditions**, chọn **Start the task only if the computer is on AC power**, **Stop if the computer switches to battery power** và **Wake the computer to run this task**. Bỏ các điều kiện Idle và Network. Nhấn **OK**.
7. Quay lại WakeMe để xem giờ đã lưu. Nếu danh sách trong Task Scheduler chưa cập nhật, nhấn **F5**.

Nếu muốn tạo cả lịch một lần bằng tay, dùng **Create Task…** với tên `AutoWake_Once_me`. Sao chép chính xác dòng dưới vào **Description**, để trống **Triggers** và dùng cùng thiết lập General, Actions, Conditions như trên. WakeMe sẽ thêm giờ chạy khi bạn bấm **Đặt hẹn**.

```text
WakeMe | One-time wake for current user | AC only
```

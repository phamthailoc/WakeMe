# WakeMe

WakeMe hẹn đánh thức laptop Windows từ Sleep hoặc Hibernate và giúp máy hoạt động khi bạn không thao tác.

**Cắm sạc để máy tự thức hoặc giữ máy thức. Khi dùng pin, bạn vẫn có thể mở app, chỉnh giờ và bật/tắt lịch.** Máy chỉ cần nhận nguồn điện ngoài, kể cả khi pin đã đầy hoặc đang giới hạn mức sạc.

## Cắm sạc và dùng pin

| Chức năng | Cắm sạc | Dùng pin |
| --- | --- | --- |
| Quick Wake | Vào Sleep ngay, hẹn thức sau 1 phút. Giữ sạc kết nối đến khi máy thức. | Nút bị khóa. |
| Daily schedule | Khi lịch bật, máy có thể thức từ Sleep hoặc Hibernate vào giờ đã chọn. | Vẫn lưu giờ và bật/tắt được. Windows không cho tác vụ chạy bằng pin. |
| Keep awake | Ngăn Sleep do không hoạt động khi app đang chạy. Màn hình vẫn có thể tắt. | Không bật được. Rút sạc sẽ dừng chế độ này. Cắm lại cần bật lại bằng tay. |
| Mở Task Scheduler | Dùng được. | Dùng được. |

**On** ở dòng **Daily schedule** cho biết lịch đang bật. Hãy cắm sạc trước khi cho máy ngủ và giữ kết nối đến giờ hẹn. Nếu đã lỡ giờ, đừng trông chờ máy tự thức ngay khi cắm lại. Bạn có thể đóng WakeMe sau khi lưu lịch, nhưng phải giữ app mở hoặc thu nhỏ nếu dùng **Keep awake**.

| Cắm sạc | Dùng pin (mô phỏng) |
| --- | --- |
| ![WakeMe khi cắm sạc](docs/wakeme.png) | ![WakeMe khi dùng pin, chỉ có thể chỉnh lịch và mở Task Scheduler](docs/battery.png) |

## Chạy nhanh trên Windows

1. Clone repo hoặc chọn **Code → Download ZIP** trên GitHub và giải nén.
2. Mở thư mục chứa mã nguồn rồi nhấp đúp **Run.cmd**. Script biên dịch WakeMe bằng .NET Framework 4.x có trên máy và mở app. Không cần Visual Studio. Nếu thiếu trình biên dịch, kiểm tra .NET Framework 4.x.
3. Từ lần sau, mở **WakeMe.exe**. Sau khi cập nhật mã nguồn, đóng app rồi chạy **Run.cmd** lần nữa.

Lần đầu mở, app tự tạo các tác vụ còn thiếu trong **Task Scheduler Library** của tài khoản Windows hiện tại. App giữ nguyên các lịch đã có. Bạn có thể chỉnh giờ khi lịch đang tắt. Bật công tắc **Daily schedule** để sử dụng.

| Tác vụ | Khi mới tạo | Trong WakeMe |
| --- | --- | --- |
| `AutoWake_Once_me` | Chưa có giờ hẹn | Bấm **Quick Wake** để Sleep và hẹn thức sau 1 phút |
| `AutoWake_Daily_me` | Tắt, giờ mặc định 08:00 | Bấm vào giờ để chỉnh và chọn **Save** |

## Quick Wake

Trong **One-time wake**, bấm **Quick Wake** một lần để hẹn thức sau 1 phút. App xác nhận lịch với Windows, hiện giờ hẹn và chuyển sang Sleep ngay. Lưu công việc trước khi bấm. Cần cắm sạc, bật bộ hẹn giờ đánh thức, dừng Keep Awake và không có lịch một lần đang chờ. Bạn có thể để nắp mở hoặc gập nắp khi máy đã Sleep. Giờ thức thực tế phụ thuộc vào máy.

## Hẹn giờ và giữ máy thức

- **Daily schedule** — bấm vào giờ hiện tại, chọn giờ và phút rồi bấm **Save** để thay thế giờ cũ. **Cancel** giữ nguyên lịch. Bật hoặc tắt bằng công tắc bên phải. Nếu đã có nhiều giờ từ bản cũ, hãy quản lý chúng trong Task Scheduler.
- **Keep awake** — khi cắm sạc, bật công tắc để giữ máy thức không giới hạn thời gian. Có thể thu nhỏ app. Máy vẫn được phép tắt màn hình. Tắt công tắc, rút sạc hoặc đóng app sẽ trả quyền quản lý giấc ngủ cho Windows. Tính năng này không tự chạy theo lịch và không ngăn thao tác gập nắp để ngủ hoặc Hibernate thủ công.

## Kiểm tra trước khi dùng từ xa

- Nhấn **Win + R**, nhập `powercfg.cpl`. Vào **Change plan settings → Change advanced power settings → Sleep → Allow wake timers**. Nếu có mục này, đặt **Plugged in** thành **Enable**. Có thể giữ **On battery** ở **Disable**. WakeMe không tự đổi hai cài đặt này.
- Cắm sạc, giữ phiên Windows đăng nhập và thử **Quick Wake** khi ở cạnh máy. Để thử Hibernate, dùng lịch hằng ngày rồi chọn Hibernate thủ công.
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

Bỏ qua phần này nếu bạn chạy app bình thường. Cả hai tác vụ đều yêu cầu nguồn điện ngoài. Hai cách thủ công dưới đây tạo lịch hằng ngày **đang bật** nếu lịch chưa tồn tại.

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
4. Trong **Triggers → New…**, chọn **On a schedule → Daily**, đặt giờ, chọn **Recur every 1 days**, đánh dấu **Enabled** và bấm **OK**. Chỉ tạo một trigger.
5. Trong **Actions → New…**, chọn **Start a program**. Nhập `C:\Windows\System32\cmd.exe` vào **Program/script** (điều chỉnh nếu Windows nằm ở ổ khác). Nhập chính xác `/d /c exit 0` vào **Add arguments** rồi bấm **OK**. Lệnh này kết thúc ngay sau khi máy thức.
6. Trong **Conditions**, chọn **Start the task only if the computer is on AC power**, **Stop if the computer switches to battery power** và **Wake the computer to run this task**. Bỏ các điều kiện Idle và Network. Nhấn **OK**.
7. Quay lại WakeMe để xem giờ đã lưu. Nếu danh sách trong Task Scheduler chưa cập nhật, nhấn **F5**.

Nếu muốn tạo cả lịch một lần bằng tay, dùng **Create Task…** với tên `AutoWake_Once_me`. Sao chép chính xác dòng dưới vào **Description**, để trống **Triggers** và dùng cùng thiết lập General, Actions, Conditions như trên. WakeMe sẽ thêm giờ chạy khi bạn bấm **Quick Wake**.

```text
WakeMe | One-time wake for current user | AC only
```

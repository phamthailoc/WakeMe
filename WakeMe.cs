using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows.Forms;

public static class WakeTask {
    public const string Name = "AutoWake_Once_me";
    const string Marker = "WakeMe | One-time wake for current user | AC only";
    static readonly string User = WindowsIdentity.GetCurrent().Name;
    static dynamic service, root;
    public const string DailyName = "AutoWake_Daily_me";
    static dynamic Lookup(string name) {
        if (root == null) {
            service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
            service.Connect();
            root = service.GetFolder("\\");
        }
        dynamic task;
        try { task = root.GetTask(name); }
        catch (Exception e) {
            if (e.HResult == unchecked((int)0x80070002)) return null;
            throw;
        }
        return task;
    }
    static dynamic Find() {
        dynamic task=Lookup(Name);
        if (task!=null && (string)task.Definition.RegistrationInfo.Description != Marker)
            throw new InvalidOperationException("Đã có tác vụ khác trùng tên. WakeMe sẽ không ghi đè.");
        return task;
    }
    static dynamic DailyTask() {
        dynamic task=Lookup(DailyName);
        if(task==null) throw new InvalidOperationException("Không tìm thấy "+DailyName);
        dynamic d=task.Definition;
        string owner=d.Principal.UserId;
        if(d.Triggers.Count!=1 || d.Triggers[1].Type!=2 ||
           d.Triggers[1].DaysInterval!=1 || !d.Triggers[1].Enabled ||
           !d.Settings.WakeToRun || !d.Settings.DisallowStartIfOnBatteries ||
           d.Principal.LogonType!=3 || d.Principal.RunLevel!=0 ||
           !(owner==WindowsIdentity.GetCurrent().User.Value || WindowsIdentity.GetCurrent().User.Equals(new NTAccount(owner).Translate(typeof(SecurityIdentifier)))) ||
           d.Actions.Count!=1 || d.Actions[1].Type!=0 ||
           !System.IO.Path.Combine(Environment.SystemDirectory,"cmd.exe").Equals((string)d.Actions[1].Path,StringComparison.OrdinalIgnoreCase) ||
           d.Actions[1].Arguments!="/d /c exit 0")
            throw new InvalidOperationException("Kiểm tra lại cấu hình lịch trong Task Scheduler.");
        return task;
    }
    public static bool DailyEnabled() {return DailyTask().Enabled;}
    public static void SetDailyEnabled(bool enabled) {
        dynamic task=DailyTask();
        task.Enabled=enabled;
        if(DailyEnabled()!=enabled) throw new InvalidOperationException("Windows chưa cập nhật trạng thái lịch.");
    }
    public static DateTime DailyTime() {
        return DateTime.Parse((string)DailyTask().Definition.Triggers[1].StartBoundary,CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal);
    }
    public static DateTime DailyNext() {return Lookup(DailyName).NextRunTime;}
    public static void SaveDaily(DateTime choice) {
        dynamic task=DailyTask();
        if(!task.Enabled) throw new InvalidOperationException("Hãy bật lịch trước khi đổi giờ.");
        dynamic d=task.Definition;
        DateTime start=DateTime.Today.AddHours(choice.Hour).AddMinutes(choice.Minute);
        if(start<=DateTime.Now) start=start.AddDays(1);
        d.Triggers[1].StartBoundary=start.ToString("yyyy-MM-ddTHH:mm:sszzz",CultureInfo.InvariantCulture);
        d.RegistrationInfo.Description="Wake from Sleep or Hibernate daily at "+start.ToString("HH:mm")+" on AC power.";
        root.RegisterTaskDefinition(DailyName,d,4,User,null,3,null);
        if(DailyTime().TimeOfDay!=start.TimeOfDay || DailyNext()!=start)
            throw new InvalidOperationException("Vui lòng kiểm tra giờ chạy trong Task Scheduler.");
    }
    public static DateTime? Next() {
        dynamic task = Find();
        if(task == null || !task.Enabled || task.Definition.Triggers.Count == 0) return null;
        DateTime when = task.NextRunTime;
        return when > DateTime.Now ? (DateTime?)when : null;
    }
    public static void Initialize() {
        if (Find() == null) Save(null);
        if (Lookup(DailyName) != null) return;
        dynamic d = NewDefinition();
        d.RegistrationInfo.Description = "WakeMe | Daily at 10:00 | AC only";
        d.Settings.Enabled = false;
        dynamic trigger = d.Triggers.Create(2);
        trigger.DaysInterval = (short)1;
        trigger.StartBoundary = DateTime.Today.AddHours(10).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        trigger.Enabled = true;
        root.RegisterTaskDefinition(DailyName,d,2,User,null,3,null);
    }
    static dynamic NewDefinition() {
        dynamic d = service.NewTask(0);

        d.Principal.UserId = User;
        d.Principal.LogonType = 3; // InteractiveToken, không lưu mật khẩu
        d.Principal.RunLevel = 0;
        d.Settings.WakeToRun = true;
        d.Settings.Enabled = true;
        d.Settings.DisallowStartIfOnBatteries = true;
        d.Settings.StopIfGoingOnBatteries = true;
        d.Settings.StartWhenAvailable = false;
        d.Settings.ExecutionTimeLimit = "PT1M";
        d.Settings.AllowDemandStart = false;
        dynamic action = d.Actions.Create(0);
        action.Path = System.IO.Path.Combine(Environment.SystemDirectory,"cmd.exe");
        action.Arguments = "/d /c exit 0";
        return d;
    }
    public static void Save(DateTime? when) {
        if (when.HasValue && when.Value <= DateTime.Now) throw new ArgumentException("Hãy chọn thời gian trong tương lai.");
        bool exists = Find() != null;
        dynamic d = NewDefinition();
        d.RegistrationInfo.Description = Marker;
        if (when.HasValue) {
            dynamic trigger = d.Triggers.Create(1); // TIME, chạy đúng một lần
            trigger.StartBoundary = when.Value.ToString("yyyy-MM-ddTHH:mm:ss",CultureInfo.InvariantCulture);
            trigger.Enabled = true;
        }
        root.RegisterTaskDefinition(Name,d,exists ? 4 : 2,User,null,3,null);
        DateTime? next = Next();
        if (when.HasValue != next.HasValue || (when.HasValue && Math.Abs((next.Value-when.Value).TotalSeconds)>1))
            throw new Exception("Giờ chạy Windows ghi nhận khác giờ đã chọn. Kiểm tra Task Scheduler.");
    }
    public static DateTime After(int minutes) {
        if (minutes < 1 || minutes > 10080) throw new ArgumentOutOfRangeException("minutes");
        return DateTime.Now.AddMinutes(minutes);
    }
}

class WakeForm : Form {
    readonly Color ink=Color.FromArgb(26,40,59), muted=Color.FromArgb(75,93,113), blue=Color.FromArgb(29,85,185);
    ComboBox minutes=new ComboBox();
    DateTimePicker clock=new DateTimePicker();
    Label onceInfo,dailyInfo;
    Button setOnce,cancel,saveDaily,toggleDaily;
    bool dailyEnabled;
    Timer timer=new Timer();
    DateTime? active;
    DateTime saved,next;
    bool onceOk,dailyOk;
    int Minutes {get {int n;return int.TryParse(minutes.Text,out n)&&n>=1&&n<=10080?n:0;}}
    Label Line(string text,int y,int h,bool heading=false) {
        var l=new Label{Text=text,Bounds=new Rectangle(22,y,398,h),ForeColor=heading?ink:muted,
            Font=new Font("Segoe UI",heading?17:14,heading?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel),
            TextAlign=ContentAlignment.MiddleLeft};
        Controls.Add(l);return l;
    }
    Button Btn(string title,int x,int y,int w,Action action){
        var b=new Button{Text=title,Bounds=new Rectangle(x,y,w,35),FlatStyle=FlatStyle.Flat,
            BackColor=blue,ForeColor=Color.White,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(23,70,158);
        b.FlatAppearance.MouseDownBackColor=Color.FromArgb(17,52,121);
        b.EnabledChanged+=(s,e)=>{
            b.BackColor=b.Enabled?blue:Color.FromArgb(235,239,245);
            b.Cursor=b.Enabled?Cursors.Hand:Cursors.Default;
        };
        b.Click+=(s,e)=>action();Controls.Add(b);return b;
    }
    void Heading(string title,string name,int y){
        Line(title,y,26,true).Width=165;
        var tag=Line(name,y,26);
        tag.SetBounds(190,y,228,26);
        tag.TextAlign=ContentAlignment.MiddleRight;
        tag.Font=new Font("Segoe UI",12,GraphicsUnit.Pixel);
    }
    void Divider(int y){Controls.Add(new Panel{Bounds=new Rectangle(24,y,392,1),BackColor=Color.FromArgb(223,229,237)});}
    public WakeForm(){
        SuspendLayout();
        Text="WakeMe";StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel);
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(440,292);BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Heading("Một lần",WakeTask.Name,13);
        minutes.Items.AddRange(new object[]{"1","3","5","15","30","60"});
        minutes.Bounds=new Rectangle(24,50,80,30);minutes.MaxLength=5;minutes.SelectedIndex=0;minutes.AccessibleName="Số phút chờ";
        Controls.Add(minutes);
        Line("phút",48,29).SetBounds(110,48,54,29);
        setOnce=Btn("Đặt hẹn",172,46,116,()=>Change(true));
        cancel=Btn("Hủy hẹn",300,46,116,()=>Change(false));
        onceInfo=Line("",85,28);
        Divider(124);
        Heading("Hằng ngày",WakeTask.DailyName,136);
        clock.Format=DateTimePickerFormat.Custom;clock.CustomFormat="HH:mm";clock.ShowUpDown=true;
        clock.Bounds=new Rectangle(24,173,130,30);clock.AccessibleName="Giờ đánh thức hằng ngày";
        Controls.Add(clock);
        saveDaily=Btn("Lưu giờ",172,169,116,SaveClock);
        toggleDaily=Btn("Tắt lịch",300,169,116,ToggleDaily);
        dailyInfo=Line("",208,28);
        Divider(247);
        var scheduler=Btn("\uE823",380,252,36,()=>{
            try{System.Diagnostics.Process.Start(System.IO.Path.Combine(Environment.SystemDirectory,"taskschd.msc"));}
            catch(Exception ex){MessageBox.Show(ex.Message,"Task Scheduler");}
        });
        scheduler.Font=new Font("Segoe MDL2 Assets",19,GraphicsUnit.Pixel);
        scheduler.AccessibleName="Mở Task Scheduler";
        var tip=new ToolTip();
        tip.SetToolTip(scheduler,scheduler.AccessibleName);
        Disposed+=(s,e)=>tip.Dispose();
        minutes.TextChanged+=(s,e)=>UpdateOnce();
        minutes.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;setOnce.PerformClick();}};
        clock.ValueChanged+=(s,e)=>UpdateDaily();
        clock.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;saveDaily.PerformClick();}};
        Activated+=(s,e)=>{RefreshTask();RefreshClock(false);};
        timer.Interval=1000;
        timer.Tick+=(s,e)=>{
            if(active.HasValue&&active<=DateTime.Now)RefreshTask();else UpdateOnce();
            if(dailyOk && dailyEnabled && next<=DateTime.Now)RefreshClock(false);
        };
        Shown+=(s,e)=>{RefreshTask();RefreshClock(true);timer.Start();};
        ResumeLayout();
    }
    void UpdateOnce(){
        bool ac=SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online;
        setOnce.Enabled=onceOk&&ac&&Minutes>0;cancel.Enabled=onceOk&&active.HasValue;
        setOnce.Text=active.HasValue?"Đổi hẹn":"Đặt hẹn";
        onceInfo.Text=!onceOk?"Không đọc được lịch một lần.":active.HasValue?"Đã hẹn lúc "+active.Value.ToString("HH:mm:ss  ·  dd/MM"):
            !ac?"Cắm sạc để đặt hẹn.":Minutes==0?"Nhập từ 1 đến 10.080 phút.":"Nếu đặt bây giờ, máy sẽ thức lúc "+WakeTask.After(Minutes).ToString("HH:mm:ss");
    }
    void RefreshTask(){
        try{active=WakeTask.Next();onceOk=true;}catch{active=null;onceOk=false;}
        UpdateOnce();
    }
    void Change(bool set){
        try{
            if(set && (Minutes==0 || SystemInformation.PowerStatus.PowerLineStatus!=PowerLineStatus.Online))return;
            WakeTask.Save(set?(DateTime?)WakeTask.After(Minutes):null);
        }catch(Exception ex){MessageBox.Show(ex.Message,"WakeMe");}
        RefreshTask();
    }
    void UpdateDaily(){
        clock.Enabled=dailyOk&&dailyEnabled;
        saveDaily.Enabled=clock.Enabled&&clock.Value.TimeOfDay!=saved.TimeOfDay;
        toggleDaily.Enabled=dailyOk;
        toggleDaily.Text=!dailyOk?"Bật / Tắt":dailyEnabled?"Tắt lịch":"Bật lịch";
        dailyInfo.Text=!dailyOk?"Không đọc được lịch hằng ngày.":dailyEnabled?
            "Đang bật  ·  Lần tới "+next.ToString("HH:mm  ·  dd/MM/yyyy"):"Đã tắt  ·  Giờ đã lưu "+saved.ToString("HH:mm");
    }
    void ToggleDaily(){
        try{WakeTask.SetDailyEnabled(!dailyEnabled);}
        catch(Exception ex){MessageBox.Show(ex.Message,"WakeMe");}
        RefreshClock(false);
    }
    void RefreshClock(bool reset){
        bool dirty=dailyOk&&saveDaily.Enabled;
        try{
            saved=WakeTask.DailyTime();dailyEnabled=WakeTask.DailyEnabled();
            if(dailyEnabled)next=WakeTask.DailyNext();
            dailyOk=true;if(reset||!dirty||!dailyEnabled)clock.Value=saved;
        }catch{dailyOk=false;}
        UpdateDaily();
    }
    void SaveClock(){
        try{WakeTask.SaveDaily(clock.Value);RefreshClock(true);}
        catch(Exception ex){MessageBox.Show(ex.Message,"WakeMe");RefreshClock(false);}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try{WakeTask.Initialize();Application.Run(new WakeForm());}
        catch(Exception e){MessageBox.Show(e.Message,"WakeMe");}
    }
}

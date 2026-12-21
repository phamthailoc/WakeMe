using System.Linq;
using Schedule = System.Collections.Generic.SortedDictionary<string,bool>;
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
            throw new InvalidOperationException("Another task already uses this name. WakeMe will leave it unchanged.");
        return task;
    }
    static dynamic DailyTask() {
        dynamic task=Lookup(DailyName);
        if(task==null) throw new InvalidOperationException("Task not found: "+DailyName);
        dynamic d=task.Definition;
        string owner=d.Principal.UserId;
        for(int i=1;i<=d.Triggers.Count;i++){
            dynamic t=d.Triggers[i];
            if(t.Type!=2 || t.DaysInterval!=1 || !string.IsNullOrEmpty((string)t.EndBoundary) ||
               !string.IsNullOrEmpty((string)t.Repetition.Interval))
                throw new InvalidOperationException("Only daily triggers are supported.");
        }
        if(d.Triggers.Count<1 ||
           !d.Settings.WakeToRun || !d.Settings.DisallowStartIfOnBatteries ||
           d.Principal.LogonType!=3 || d.Principal.RunLevel!=0 ||
           !(owner==WindowsIdentity.GetCurrent().User.Value || WindowsIdentity.GetCurrent().User.Equals(new NTAccount(owner).Translate(typeof(SecurityIdentifier)))) ||
           d.Actions.Count!=1 || d.Actions[1].Type!=0 ||
           !System.IO.Path.Combine(Environment.SystemDirectory,"cmd.exe").Equals((string)d.Actions[1].Path,StringComparison.OrdinalIgnoreCase) ||
           d.Actions[1].Arguments!="/d /c exit 0")
            throw new InvalidOperationException("Check the schedule settings in Task Scheduler.");
        return task;
    }
    public static bool DailyEnabled() {return DailyTask().Enabled;}
    public static void SetDailyEnabled(bool enabled) {
        dynamic task=DailyTask();
        task.Enabled=enabled;
        if(DailyEnabled()!=enabled) throw new InvalidOperationException("Windows could not update the schedule.");
    }
    public static Schedule DailyTimes() {
        dynamic triggers=DailyTask().Definition.Triggers;
        var times=new Schedule(StringComparer.Ordinal);
        for(int i=1;i<=triggers.Count;i++){
            DateTime t=DateTime.Parse((string)triggers[i].StartBoundary,CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal);
            times.Add(t.ToString("HH:mm",CultureInfo.InvariantCulture),(bool)triggers[i].Enabled);
        }
        return times;
    }
    // NextRunTime có thể vẫn trỏ tới một trigger đã bỏ chọn.
    public static DateTime DailyNext() {
        dynamic triggers=DailyTask().Definition.Triggers;
        DateTime now=DateTime.Now, earliest=DateTime.MaxValue;
        for(int i=1;i<=triggers.Count;i++){
            dynamic t=triggers[i];
            if(!t.Enabled)continue;
            DateTime start=DateTime.Parse((string)t.StartBoundary,CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal);
            DateTime candidate=start>now?start:now.Date.Add(start.TimeOfDay);
            if(candidate<=now)candidate=candidate.AddDays(1);
            if(candidate<earliest)earliest=candidate;
        }
        return earliest==DateTime.MaxValue?DateTime.MinValue:earliest;
    }
    public static void SaveDaily(Schedule times) {
        if(times.Count<1 || times.Count>32)throw new ArgumentException("Choose between 1 and 32 wake times.");
        dynamic task=DailyTask();
        dynamic d=task.Definition;
        bool enabled=task.Enabled;
        d.Triggers.Clear();
        foreach(string part in times.Keys){
            DateTime start=DateTime.ParseExact(part.Trim(),"HH:mm",CultureInfo.InvariantCulture);
            if(start<=DateTime.Now) start=start.AddDays(1);
            dynamic t=d.Triggers.Create(2);
            t.DaysInterval=(short)1;
            t.Enabled=times[part];
            t.StartBoundary=start.ToString("yyyy-MM-ddTHH:mm:ss",CultureInfo.InvariantCulture);
        }
        d.Settings.Enabled=enabled;
        d.RegistrationInfo.Description="WakeMe | Daily "+string.Join(", ",times.Where(x=>x.Value).Select(x=>x.Key))+" | AC only";
        root.RegisterTaskDefinition(DailyName,d,4,User,null,3,null);
        if(!DailyTimes().SequenceEqual(times) || DailyEnabled()!=enabled)
            throw new InvalidOperationException("Check the schedule in Task Scheduler.");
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
        d.RegistrationInfo.Description = "WakeMe | Daily at 08:00 | AC only";
        d.Settings.Enabled = false;
        dynamic trigger = d.Triggers.Create(2);
        trigger.DaysInterval = (short)1;
        trigger.StartBoundary = DateTime.Today.AddHours(8).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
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
        if (when.HasValue && when.Value <= DateTime.Now) throw new ArgumentException("Choose a future time.");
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
            throw new Exception("The scheduled time differs from your selection. Check Task Scheduler.");
    }
    public static DateTime After(int minutes) {
        if (minutes < 1 || minutes > 10080) throw new ArgumentOutOfRangeException("minutes");
        return DateTime.Now.AddMinutes(minutes);
    }
}

sealed class WakeSwitch : CheckBox {
    public WakeSwitch(){
        AutoCheck=false;
        AutoSize=false;
        DoubleBuffered=true;
        Cursor=Cursors.Hand;
        AccessibleName="Keep awake";
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int h=Height-8,w=2*h,x=Width-w-4,y=4;
        Color track=!Enabled?Color.LightGray:Checked?Color.FromArgb(29,85,185):Color.FromArgb(127,142,161);
        using(var brush=new SolidBrush(track)){
            g.FillEllipse(brush,x,y,h,h);
            g.FillEllipse(brush,x+w-h,y,h,h);
            g.FillRectangle(brush,x+h/2,y,w-h,h);
        }
        g.FillEllipse(Brushes.White,Checked?x+w-h+3:x+3,y+3,h-6,h-6);
        TextRenderer.DrawText(g,Checked?"On":"Off",Font,new Rectangle(0,0,x-8,Height),
            ForeColor,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
class WakeForm : Form {
    readonly Color ink=Color.FromArgb(26,40,59), muted=Color.FromArgb(75,93,113), blue=Color.FromArgb(29,85,185);
    Label onceInfo;
    Button setOnce,timeButton;
    readonly WakeSwitch toggleDaily=new WakeSwitch();
    bool dailyEnabled;
    Timer timer=new Timer();
    DateTime? active;
    Schedule saved=new Schedule(StringComparer.Ordinal);
    bool onceOk;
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
    void Divider(int y){Controls.Add(new Panel{Bounds=new Rectangle(24,y,392,1),BackColor=Color.FromArgb(223,229,237)});}
    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint flags);
    readonly WakeSwitch keepSwitch=new WakeSwitch();
    Label keepInfo,powerInfo;
    bool keepingAwake;
    void Keep(bool start){
        if(start && SystemInformation.PowerStatus.PowerLineStatus!=PowerLineStatus.Online)return;
        if(SetThreadExecutionState(start?0x80000001u:0x80000000u)==0){
            keepInfo.Text="Error";
            return;
        }
        keepingAwake=start;
        UpdateKeep();
        UpdateOnce();
    }
    void UpdateKeep(){
        bool ac=SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online;
        if(keepingAwake&&!ac){Keep(false);return;}
        keepSwitch.Enabled=ac;
        keepSwitch.Checked=keepingAwake;
        keepInfo.Text="";
    }
    [DllImport("powrprof.dll")]
    static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr scheme);
    [DllImport("powrprof.dll")]
    static extern uint PowerReadACValueIndex(IntPtr root,IntPtr scheme,ref Guid group,ref Guid setting,out uint value);
    static bool WakeTimersOn(){
        IntPtr scheme;
        if(PowerGetActiveScheme(IntPtr.Zero,out scheme)!=0)return false;
        try{
            Guid group=new Guid("238c9fa8-0aad-41ed-83f4-97be242c8f20");
            Guid setting=new Guid("bd3b718a-0680-4d9d-8ab2-e1d2b4ac806d");
            uint value;
            return PowerReadACValueIndex(IntPtr.Zero,scheme,ref group,ref setting,out value)==0 && value==1;
        }finally{Marshal.FreeHGlobal(scheme);}
    }
    void QuickWake(){
        if(keepingAwake || SystemInformation.PowerStatus.PowerLineStatus!=PowerLineStatus.Online)return;
        DateTime? booked=null;
        try{
            if(!WakeTimersOn())throw new Exception("Enable wake timers for AC power in Windows Power Options.");
            if(WakeTask.Next().HasValue)throw new Exception("A one-time wake is already scheduled. Wait until it runs.");
            setOnce.Enabled=false;
            DateTime target=WakeTask.After(1);
            target=target.AddTicks(-(target.Ticks%TimeSpan.TicksPerSecond));
            WakeTask.Save(target);
            booked=target;
            if(WakeTask.Next()!=target)throw new Exception("Windows could not confirm the wake time.");
            onceInfo.Text="Wake at "+target.ToString("HH:mm:ss");
            onceInfo.Refresh();
            System.Threading.Thread.Sleep(700);
            if(WakeTask.Next()!=target || target<=DateTime.Now.AddSeconds(10) ||
               SystemInformation.PowerStatus.PowerLineStatus!=PowerLineStatus.Online || !WakeTimersOn())
                throw new Exception("Check your schedule, wake timers and AC power.");
            if(!Application.SetSuspendState(PowerState.Suspend,false,false))
                throw new Exception("Windows could not enter sleep mode.");
        }catch(Exception ex){
            string message=ex.Message;
            try{if(booked.HasValue && WakeTask.Next()==booked)WakeTask.Save(null);}
            catch(Exception cleanup){message+="\n"+cleanup.Message;}
            MessageBox.Show(message,"Quick Wake");
        }finally{RefreshTask();}
    }

    public WakeForm(){
        SuspendLayout();
        Text="WakeMe";StartPosition=FormStartPosition.CenterScreen;
        Font=new Font("Segoe UI",15,FontStyle.Regular,GraphicsUnit.Pixel);
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(440,218);BackColor=Color.White;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var title=Line("One-time wake",18,26,true);
        title.Width=202;
        onceInfo=Line("",30,22);
        onceInfo.Width=204;
        onceInfo.Visible=false;
        onceInfo.TextChanged+=(s,e)=>{onceInfo.Visible=onceInfo.Text.Length>0;title.Top=onceInfo.Text.Length==0?18:4;};
        setOnce=Btn("Quick Wake",230,13,138,QuickWake);
        setOnce.TabStop=false;
        setOnce.Enabled=false;
        Divider(62);
        Line("Daily schedule",80,26,true).Width=143;
        timeButton=Btn("--:--",169,76,102,EditTime);
        timeButton.BackColor=Color.FromArgb(234,242,255);
        timeButton.ForeColor=blue;
        timeButton.Font=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel);
        timeButton.FlatAppearance.MouseOverBackColor=Color.FromArgb(215,231,255);
        timeButton.FlatAppearance.MouseDownBackColor=Color.FromArgb(197,219,255);
        timeButton.AccessibleName="Edit daily wake time";
        toggleDaily.Bounds=new Rectangle(277,75,143,36);
        toggleDaily.ForeColor=ink;
        toggleDaily.AccessibleName="Daily schedule";
        toggleDaily.Click+=(s,e)=>ToggleDaily();
        Controls.Add(toggleDaily);
        Divider(124);
        Line("Keep awake",141,26,true).Width=148;
        keepInfo=Line("",141,26);
        keepInfo.SetBounds(172,141,80,26);
        keepSwitch.Bounds=new Rectangle(277,136,143,36);
        keepSwitch.ForeColor=ink;
        keepSwitch.Click+=(s,e)=>Keep(!keepingAwake);
        Controls.Add(keepSwitch);
        Divider(184);
        powerInfo=Line("",188,25);
        powerInfo.Font=new Font("Segoe UI",13,GraphicsUnit.Pixel);
        powerInfo.AccessibleName="Power source and availability";
        UpdateKeep();
        FormClosed+=(s,e)=>{timer.Stop();if(keepingAwake)SetThreadExecutionState(0x80000000u);};

        var scheduler=Btn("\uE823",380,13,36,()=>{
            try{System.Diagnostics.Process.Start(System.IO.Path.Combine(Environment.SystemDirectory,"taskschd.msc"));}
            catch(Exception ex){MessageBox.Show(ex.Message,"Task Scheduler");}
        });
        scheduler.Font=new Font("Segoe MDL2 Assets",19,GraphicsUnit.Pixel);
        scheduler.AccessibleName="Open Task Scheduler";
        var tip=new ToolTip();
        tip.SetToolTip(timeButton,"Edit the schedule on battery or AC. Stay plugged in for wake-up.");
        tip.SetToolTip(toggleDaily,"On means scheduled. Wake-up requires AC power.");
        tip.SetToolTip(setOnce,"Sleep now and schedule a wake in 1 minute. Keep the charger connected.");
        tip.SetToolTip(keepSwitch,"AC only. Unplugging, turning this off or closing WakeMe ends Keep awake.");
        tip.SetToolTip(scheduler,scheduler.AccessibleName);
        Disposed+=(s,e)=>tip.Dispose();
        Activated+=(s,e)=>{RefreshTask();RefreshClock();};
        timer.Interval=1000;
        timer.Tick+=(s,e)=>{
            UpdateKeep();
            if(active.HasValue&&active<=DateTime.Now)RefreshTask();else UpdateOnce();
        };
        Shown+=(s,e)=>{RefreshTask();RefreshClock();timer.Start();};
        ResumeLayout();
    }
    void UpdateOnce(){
        bool ac=SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Online;
        powerInfo.Text=ac?"Plugged in  ·  Wake and Keep awake require AC power.":
            SystemInformation.PowerStatus.PowerLineStatus==PowerLineStatus.Offline?
            "On battery  ·  You can edit schedules. Plug in to wake.":
            "Power unknown  ·  Connect AC power to use WakeMe.";
        setOnce.Enabled=onceOk&&ac&&!active.HasValue&&!keepingAwake;
        onceInfo.Text=!onceOk?"Schedule unavailable":active.HasValue?"Wake at "+active.Value.ToString("HH:mm:ss"):
            keepingAwake?"Keep awake is on":
            "";
    }
    void RefreshTask(){
        try{active=WakeTask.Next();onceOk=true;}catch{active=null;onceOk=false;}
        UpdateOnce();
    }
    void RefreshClock(){
        try{
            saved=WakeTask.DailyTimes();
            dailyEnabled=WakeTask.DailyEnabled() && saved.Values.Any(v=>v);
            timeButton.Text=saved.Count==1?saved.Keys.First():"Multiple";
            timeButton.Enabled=toggleDaily.Enabled=true;
            toggleDaily.Checked=dailyEnabled;
        }catch{
            timeButton.Enabled=toggleDaily.Enabled=false;
            timeButton.Text="--:--";
            toggleDaily.Checked=false;
        }
    }
    void ToggleDaily(){
        try{
            if(!dailyEnabled&&!saved.Values.Any(v=>v)){
                if(saved.Count!=1||!saved.SequenceEqual(WakeTask.DailyTimes()))
                    throw new Exception("Review your wake times in Task Scheduler.");
                WakeTask.SaveDaily(new Schedule{{saved.Keys.First(),true}});
            }
            WakeTask.SetDailyEnabled(!dailyEnabled);
        }catch(Exception ex){MessageBox.Show(ex.Message,"WakeMe");}
        RefreshClock();
    }
    ComboBox Choice(int x,int count,int selected,string label){
        var box=new ComboBox{Bounds=new Rectangle(x,20,92,32),DropDownStyle=ComboBoxStyle.DropDownList,
            Font=new Font("Segoe UI",18,GraphicsUnit.Pixel),AccessibleName=label,MaxDropDownItems=10};
        for(int i=0;i<count;i++)box.Items.Add(i.ToString("00",CultureInfo.InvariantCulture));
        box.SelectedIndex=selected;
        return box;
    }
    void EditTime(){
        if(saved.Count!=1){
            MessageBox.Show("Multiple times are configured. Review them in Task Scheduler.","WakeMe");
            return;
        }
        Schedule original=saved;
        var parts=original.Keys.First().Split(':');
        using(var dialog=new Form{Text="Daily wake time",StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(254,116),BackColor=Color.White,Font=Font,ShowInTaskbar=false,
            FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false}){
            var hours=Choice(20,24,int.Parse(parts[0]),"Hours");
            var minutes=Choice(142,60,int.Parse(parts[1]),"Minutes");
            var save=new Button{Text="Save",Bounds=new Rectangle(130,66,104,34),DialogResult=DialogResult.OK,
                FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=blue};
            var cancel=new Button{Text="Cancel",Bounds=new Rectangle(20,66,102,34),DialogResult=DialogResult.Cancel};
            dialog.Controls.AddRange(new Control[]{hours,minutes,new Label{Text=":",Bounds=new Rectangle(112,19,30,30),
                TextAlign=ContentAlignment.MiddleCenter},save,cancel});
            dialog.AcceptButton=save;
            dialog.CancelButton=cancel;
            if(dialog.ShowDialog(this)==DialogResult.OK)SaveTime(original,hours.Text+":"+minutes.Text);
        }
    }
    void SaveTime(Schedule original,string time){
        try{
            if(!original.SequenceEqual(WakeTask.DailyTimes()))throw new Exception("Schedule changed. Please try again.");
            if(!original.ContainsKey(time))WakeTask.SaveDaily(new Schedule{{time,original.Values.First()}});
        }catch(Exception ex){MessageBox.Show(ex.Message,"WakeMe");}
        RefreshClock();
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        try{WakeTask.Initialize();Application.Run(new WakeForm());}
        catch(Exception e){MessageBox.Show(e.Message,"WakeMe");}
    }
}

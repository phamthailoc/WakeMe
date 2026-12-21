$ErrorActionPreference='Stop'
[void][Reflection.Assembly]::LoadFrom((Resolve-Path .\WakeMe.exe))
if([WakeTask]::Next()){throw 'existing schedule'}
try{
 foreach($m in 3,15){
 [WakeTask]::Save([WakeTask]::After($m))
 $t=Get-ScheduledTask -TaskName AutoWake_Once_me
 $t.Settings|Format-List WakeToRun,DisallowStartIfOnBatteries
 ($t|Get-ScheduledTaskInfo).NextRunTime
 }
}finally{[WakeTask]::Save($null)}

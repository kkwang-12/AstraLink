using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Threading;

// Called only for an explicit disable, after any handoff and durable configuration change.
// No shutdown work runs on startup, deletion, background checks or in preview.
static class ClientExit {
 [DllImport("advapi32.dll",SetLastError=true)]
 static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

 static bool SameUser(Process process,SecurityIdentifier sid){
  IntPtr token;
  if(!OpenProcessToken(process.Handle,8,out token))return false;
  try{using(var identity=new WindowsIdentity(token))return sid.Equals(identity.User);}
  finally{CloseHandle(token);}
 }
 static bool Gone(Process p){
  try{return p.HasExited;}catch{return false;}
 }
 static void Wait(List<Process> targets,int ms){
  var clock=Stopwatch.StartNew();
  while(clock.ElapsedMilliseconds<ms&&targets.Any(p=>!Gone(p)))Thread.Sleep(50);
 }
 static bool CanTarget(string path){
  if(string.IsNullOrEmpty(path)||!Path.IsPathRooted(path))return false;
  string system=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\";
  return !path.StartsWith(system,StringComparison.OrdinalIgnoreCase)&&
   !Route.Same(path,System.Windows.Forms.Application.ExecutablePath)&&
   Route.Same(Path.GetExtension(path),".exe");
 }
 static bool Shared(string path,Route[] others){
  return others.Any(x=>Route.Same(path,x.PathOf(x.App))||Route.Same(path,x.Listener??x.PathOf(x.Core)));
 }
 // Keep the original process handles until all waits and exit checks finish.
 // A matching name is only a lookup hint, never sufficient for termination.
 static bool Collect(List<Process> list,string path,int? owner,int session,SecurityIdentifier sid){
  bool safe=true;
  foreach(Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path))){
   bool keep=false;
   try{
    if(owner.HasValue&&p.Id!=owner.Value||p.SessionId!=session)continue;
    if(p.Handle==IntPtr.Zero||!Route.Same(p.MainModule.FileName,path))continue;
    if(!SameUser(p,sid)){safe=false;continue;}
    if(p.HasExited||!Route.Same(p.MainModule.FileName,path))continue;
    list.Add(p);keep=true;
   }catch{if(!Gone(p))safe=false;}
   finally{if(!keep)p.Dispose();}
  }
  return safe;
 }
 static void Finish(List<Process> targets,Func<bool> inUse){
  foreach(var p in targets){
   if(inUse())return;
   try{if(!Gone(p))p.Kill();}catch{}
  }
  Wait(targets,600);
 }
 public static string Stop(Route route,Route[] others,Func<bool> inUse){
  const string partial="已停用，但仍有进程未退出，请检查客户端权限";
  const string protectedClient="已停用，已保留无法确认归属或正在使用的进程";
  var app=new List<Process>();var core=new List<Process>();
  try{
   if(route.Enabled||inUse())return protectedClient;
   string launcher=route.PathOf(route.App),listener=route.Listener??route.PathOf(route.Core);
   if(!CanTarget(launcher)||Shared(launcher,others))return protectedClient;
   int session;
   using(var me=Process.GetCurrentProcess())session=me.SessionId;
   int owner=route.Owner();
   bool separate=!Route.Same(launcher,listener);
   bool shared=separate&&Shared(listener,others);
   bool coreAllowed=separate&&!shared&&CanTarget(listener);
   bool verified;
   using(var current=WindowsIdentity.GetCurrent()){
    verified=Collect(app,launcher,null,session,current.User);
    // Custom clients may use a separate executable for unrelated instances.
    // Only the verified listener on this particular port is eligible.
    if(coreAllowed&&(route.Kind!="custom"||owner>0))
     verified&=Collect(core,listener,owner>0?(int?)owner:null,session,current.User);
   }
   if(inUse())return protectedClient;
   bool requested=false;
   foreach(var p in app){
    if(inUse())return protectedClient;
    try{if(!Gone(p))requested|=p.CloseMainWindow();}catch{}
   }
   // Tray apps often translate WM_CLOSE to "hide". Allow time for a normal
   // exit, then finish just the original, verified processes if still alive.
   Wait(app,requested?1200:100);
   Finish(app,inUse);
   if(inUse())return protectedClient;
   if(app.Any(p=>!Gone(p)))return partial;
   Wait(core,350);
   Finish(core,inUse);
   if(inUse())return protectedClient;
   // The TCP table may still report a listener for a short period after
   // its process signals exit. Recheck briefly; never chase a new PID.
   int remaining=route.Owner();
   if(!shared&&owner>0&&remaining!=0){
    for(int retry=0;retry<8&&(remaining==owner||remaining<0);retry++){
     Thread.Sleep(75);
     remaining=route.Owner();
    }
   }
   if(!verified||core.Any(p=>!Gone(p))||route.Running())return partial;
   if(shared&&remaining>0)return "已停用，保留共享代理核心";
   if(remaining>0)return protectedClient;
   if(remaining<0&&owner>0)return partial;
   return app.Count+core.Count>0?"已停用并退出 "+route.Name:"已停用 "+route.Name;
  }catch{return partial;}
  finally{foreach(var p in app)p.Dispose();foreach(var p in core)p.Dispose();}
 }
}

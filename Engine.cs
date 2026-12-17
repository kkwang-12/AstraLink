using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.IO.Pipes;
using System.Web.Script.Serialization;

static class Japan {
 static readonly System.Text.RegularExpressions.Regex JP=new System.Text.RegularExpressions.Regex("日本|东京|東京|大阪|🇯🇵|Japan|Tokyo|Osaka|(?:^|[^A-Z])JP(?:[^A-Z]|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
 static string PipeName(){
  string key=@"external-controller-pipe: \\.\pipe\";
  string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"io.github.clash-verge-rev.clash-verge-rev\clash-verge.yaml");
  string value=File.ReadLines(file).First(l=>l.StartsWith(key)).Substring(key.Length).Trim();
  if(!System.Text.RegularExpressions.Regex.IsMatch(value,"^verge-mihomo-[a-zA-Z0-9_-]+$"))throw new IOException();
  return value;
 }
 static byte[] Unchunk(byte[] data,int pos){
  using(var ms=new MemoryStream()){
   while(pos<data.Length){
    int i=Array.IndexOf(data,(byte)13,pos);
    if(i<0||i-pos>16)throw new IOException();
    int n=Convert.ToInt32(Encoding.ASCII.GetString(data,pos,i-pos).Split(';')[0],16);
    if(n==0)break;
    ms.Write(data,i+2,n);pos=i+2+n+2;
   }
   return ms.ToArray();
  }
 }
 static Dictionary<string,object> Call(string pipe,string path,string body=null){
  using(var stream=new NamedPipeClientStream(".",pipe,PipeDirection.InOut,PipeOptions.Asynchronous,System.Security.Principal.TokenImpersonationLevel.Identification)){
   stream.Connect(1400);
   string head=(body==null?"GET ":"PUT ")+path+" HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\nContent-Type: application/json\r\nContent-Length: "+Encoding.UTF8.GetByteCount(body??"")+"\r\n\r\n";
   byte[] input=Encoding.UTF8.GetBytes(head+body);stream.Write(input,0,input.Length);
   using(var mem=new MemoryStream()){
    if(!stream.CopyToAsync(mem).Wait(6200))throw new TimeoutException();
    byte[] data=mem.ToArray(); string first=Encoding.ASCII.GetString(data,0,Math.Min(8192,data.Length));
    int end=first.IndexOf("\r\n\r\n",StringComparison.Ordinal);
    if(end<0||!first.StartsWith("HTTP/1.1 2"))throw new IOException();
    if(body!=null)return null;
    string output=first.Substring(0,end).ToLowerInvariant().Contains("chunked")?Encoding.UTF8.GetString(Unchunk(data,end+4)):Encoding.UTF8.GetString(data,end+4,data.Length-end-4);
    return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(output);
   }
  }
 }
 static int Delay(string pipe,string n,int site){
  try{return Convert.ToInt32(Call(pipe,"/proxies/"+Uri.EscapeDataString(n)+"/delay?timeout=3700&url="+Uri.EscapeDataString(Net.Sites[site]))["delay"]);}catch{return 0;}
 }
 class Test{
  public string Name;public int[] T;public int Count,Median,Range;public double Cost;
  public void Calculate(string folder,bool record){
   int[] list=T.Where(t=>t>0).OrderBy(t=>t).ToArray();Count=list.Length;
   if(Count>0){Median=(list[Count/2]+list[(Count-1)/2])/2;Range=list.Last()-list.First();}
   var h=new List<int>();
   try{
    string file;
    using(var hash=System.Security.Cryptography.SHA256.Create())file=Path.Combine(folder,"jp-"+BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Name)),0,8).Replace("-","")+".txt");
    if(File.Exists(file))foreach(var item in File.ReadAllText(file).Split(',')){int n;if(int.TryParse(item,out n)&&n>=0&&n<=3)h.Add(n);}
    if(record){h.Add(Count);h=h.Skip(Math.Max(0,h.Count-20)).ToList();Directory.CreateDirectory(folder);File.WriteAllText(file,string.Join(",",h));}
   }catch{}
   Cost=Median+0.38*Math.Min(1000,Range)+400*(3-Count)+750*(1.0-(h.Sum()+6.0)/(3*h.Count+9));
  }
 }
 public static string Select(Route r,string folder,bool change,bool force){
  try{
   int pid=r.Owner();if(pid<=0)return "未监听";
   string pipe=PipeName();
   var map=(Dictionary<string,object>)Call(pipe,"/proxies")["proxies"];
   var pool=new HashSet<string>(map.Where(p=>JP.IsMatch(p.Key)&&!(p.Value as Dictionary<string,object>).ContainsKey("all")).Select(p=>p.Key));
   string group=null,current=null;string[] names=new string[0];
   foreach(var pair in map){
    var obj=(Dictionary<string,object>)pair.Value;
    if(pair.Key=="GLOBAL"||!obj.ContainsKey("all")||Convert.ToString(obj["type"])!="Selector")continue;
    var parts=((System.Collections.IEnumerable)obj["all"]).Cast<object>().Select(o=>Convert.ToString(o)).Where(pool.Contains).Distinct().ToArray();
    if(parts.Length<=names.Length)continue;group=pair.Key;names=parts;current=Convert.ToString(obj["now"]);
   }
   if(group==null)return "未找到日本组";
   if(!change&&!force)return JP.IsMatch(current)?current:"当前节点";
   var tests=names.Select(n=>new Test{Name=n,T=new int[3]}).ToArray();
   Parallel.For(0,tests.Length*3,new ParallelOptions{MaxDegreeOfParallelism=6},k=>{int i=k%tests.Length;int site=k/tests.Length;tests[i].T[site]=Delay(pipe,tests[i].Name,site);});
   bool any=tests.Any(t=>t.T.Any(x=>x>0));
   foreach(var t in tests)t.Calculate(folder,change&&any);
   var best=tests.Where(x=>x.Count>=2).OrderBy(x=>x.Cost).FirstOrDefault();
   var prev=tests.FirstOrDefault(x=>x.Name==current);
   if(!force&&prev!=null&&prev.Count>=2&&best!=null&&prev.Count==best.Count&&prev.Cost<=best.Cost+35)best=prev;
   string describe=string.Join("    ",tests.Select(t=>t.Name+"  "+t.Count+"/3  "+(t.Median>0?t.Median+" ms":"—")));
   if(change)try{Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,"verge-japan.txt"),DateTime.Now.ToString("HH:mm:ss")+"    "+describe);}catch{}
   if(best==null)return JP.IsMatch(current)?current+" · 待复测":"日本暂不可用";
   if(change&&best.Name!=current&&r.Owner()==pid){
    string addr="/proxies/"+Uri.EscapeDataString(group);
    if(Convert.ToString(Call(pipe,addr)["now"])!=current)return "节点已变更";
    Call(pipe,addr,new JavaScriptSerializer().Serialize(new {name=best.Name}));
    current=Convert.ToString(Call(pipe,addr)["now"]);
    if(current!=best.Name)return "切换待确认";
   }
   if(!change)return "tested="+tests.Length+" best="+best.Name+"  "+describe;
   return current+" · "+best.Median+" ms";
  }catch(Exception e){return "节点检查失败 "+e.GetType().Name;}
 }
}

partial class Route {
 public bool Live; public string Name,App,Core; public string Node="节点检查中"; public int Port;
 public Route(string n,int p,string a,string c){Name=n;Port=p;App=a;Core=c;Kind=Same(a,"clash-verge")?"verge":Same(a,"firefly")?"firefly":Same(a,"tcatcloud")?"ermao":"custom";}
 public string Dir {get{return Path.GetDirectoryName(Exe);}}
 public string PathOf(string file){return file==App?Exe:Listener;}
 public bool Running(){foreach(var p in Process.GetProcessesByName(App)){using(p){try{if(string.Equals(p.MainModule.FileName,PathOf(App),StringComparison.OrdinalIgnoreCase))return true;}catch{return true;}}}return false;}
 public int Owner(){
  try{
   int size=0;
   Net.GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,3,0);
   IntPtr b=Marshal.AllocHGlobal(size);
   try{
    if(Net.GetExtendedTcpTable(b,ref size,false,2,3,0)!=0)return -1;
    for(int j=0;j<Marshal.ReadInt32(b);j++){
     int o=4+24*j;
     if((Marshal.ReadByte(b,o+8)*256+Marshal.ReadByte(b,o+9))!=Port)continue;
     int addr=Marshal.ReadInt32(b,o+4);
     if(addr!=0&&addr!=0x0100007f)continue;
     using(var p=Process.GetProcessById(Marshal.ReadInt32(b,o+20))){
      return string.Equals(p.MainModule.FileName,Listener??PathOf(Core),StringComparison.OrdinalIgnoreCase)?p.Id:-1;
     }
    }
   }finally{Marshal.FreeHGlobal(b);}
  }catch{return -1;}
  return 0;
 }
 public int[] Times=new int[0]; public int Id; public int Wins{get{return Times.Count(t=>t>0);}}
 public bool Good{get{return Id>0&&Wins>=2;}}
 public int Median{get{var a=Times.Where(x=>x>0).OrderBy(x=>x).ToArray();return a.Length==0?0:(a[a.Length/2]+a[(a.Length-1)/2])/2;}}
 public List<int> Hist=new List<int>();
 public double Rate {get{return Hist.Count==0?0:Hist.Sum()/(3.0*Hist.Count);}}
 public double Score {get{return !Good?-1:50*Wins/3.0+35*(Hist.Sum()+6)/(Hist.Count*3.0+9)+15*500.0/(500+Median);}}
 public void Record(){if(Id<=0||Times.Length!=3)return; Hist.Add(Wins);if(Hist.Count>30)Hist.RemoveAt(0);}
 public async Task Probe(){
  Id=await Task.Run(()=>Owner());Times=new int[0];if(Id<1||!Enabled)return;
  int[] times=await Task.WhenAll(Net.Sites.Select((s,i)=>Task.Run(()=>Net.Fetch(Port,i))));
  if(Id!=await Task.Run(()=>Owner())){Id=0;return;} Times=times;
 }
}
static class Net {
 public static int[] Managed=new int[0];
 public static int Dormant;
 public static int ReadPort(string addr,bool on){
  if(!on&&(addr==""||Dormant>0&&addr=="127.0.0.1:"+Dormant))return 0;
  foreach(int n in Managed)if(addr=="127.0.0.1:"+n)return on?n:0;
  return -1;
 }
 [DllImport("iphlpapi.dll")]public static extern int GetExtendedTcpTable(IntPtr b,ref int s,bool sorted,int family,int type,int reserved);
 [DllImport("wininet.dll",SetLastError=true)]static extern bool InternetSetOption(IntPtr h,int opt,IntPtr data,int len);
 public const string Key=@"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
 public static string[] Sites={"https://www.gstatic.com/generate_204","https://www.google.com/generate_204","https://cp.cloudflare.com/generate_204"};
 public static int Fetch(int port,int idx){
  try{
   string p=port==0?"--noproxy \"*\" -4":"--proxy http://127.0.0.1:"+port;
   string url=port==0?"https://www.baidu.com/":Sites[idx];
   var si=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"curl.exe"),"-q "+p+" -s -o NUL --connect-timeout 4 --max-time 6 -w \"%{http_code} %{time_total}\" "+url);
   si.CreateNoWindow=true;si.UseShellExecute=false;si.RedirectStandardOutput=true;
   si.EnvironmentVariables["NO_PROXY"]="";si.EnvironmentVariables["no_proxy"]="";
   using(var proc=Process.Start(si)){
    if(!proc.WaitForExit(7600)){try{proc.Kill();}catch{}return 0;}
    string[] parts=proc.StandardOutput.ReadToEnd().Trim().Split(' ');
    if(proc.ExitCode!=0||parts.Length!=2||(port==0?!parts[0].StartsWith("2"):parts[0]!="204"))return 0;
    return Math.Max(1,(int)(1000*double.Parse(parts[1],CultureInfo.InvariantCulture)));
   }
  }catch{return 0;}
 }
 public static int Active(){
  try{using(var k=Registry.CurrentUser.OpenSubKey(Key)){
   if(!string.IsNullOrEmpty((string)k.GetValue("AutoConfigURL","")))return -1;
   string addr=(string)k.GetValue("ProxyServer","");
   return ReadPort(addr,Convert.ToInt32(k.GetValue("ProxyEnable",0))!=0);
  }}catch{return -1;}
 }
 public static bool Write(int from,int to){
  if(from<0||Active()!=from||to!=0&&!Managed.Contains(to))return false;
  using(var k=Registry.CurrentUser.OpenSubKey(Key,true)){
   if(to!=0)k.SetValue("ProxyServer","127.0.0.1:"+to);
   k.SetValue("ProxyEnable",to==0?0:1,RegistryValueKind.DWord);
  }
  foreach(int o in new[]{39,37})InternetSetOption(IntPtr.Zero,o,IntPtr.Zero,0);
  return Active()==to;
 }
 public static bool Online(){
  try{return NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.OperationalStatus==OperationalStatus.Up&&(n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211||n.NetworkInterfaceType==NetworkInterfaceType.Ethernet)&&n.GetIPProperties().GatewayAddresses.Count>0);}catch{return NetworkInterface.GetIsNetworkAvailable();}
 }
 public static void Flush(){
  try{
   string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"io.github.clash-verge-rev.clash-verge-rev\clash-verge.yaml");
   string key=@"external-controller-pipe: \\.\pipe\";
   string value=File.ReadLines(file).First(l=>l.StartsWith(key)).Substring(key.Length).Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(value,"^verge-mihomo-[a-zA-Z0-9_-]+$"))return;
   using(var pipe=new NamedPipeClientStream(".",value,PipeDirection.InOut,PipeOptions.Asynchronous,System.Security.Principal.TokenImpersonationLevel.Identification)){
    pipe.Connect(700);byte[] b=Encoding.ASCII.GetBytes("POST /cache/dns/flush HTTP/1.1\r\nHost: localhost\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
    pipe.Write(b,0,b.Length);pipe.ReadAsync(b,0,b.Length).Wait(1200);
   }
  }catch{}
 }
}
partial class Desk:Form{
 // Fixtures are only used by the offline UI and regression tests.
 static Route[] SampleRoutes(){
  return new[]{
   Route.Custom("Clash Verge",@"C:\Demo\clash-verge.exe",@"C:\Demo\verge-mihomo.exe",7877),
   Route.Custom("Firefly",@"C:\Demo\firefly.exe",@"C:\Demo\fireflyCore.exe",7878),
   Route.Custom("二猫云",@"C:\Demo\tcatcloud.exe",@"C:\Demo\tcatcloudCore.exe",7892)
  };
 }
 Route[] lines=new Route[0],clients=new Route[0];
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string RunName="AstraLineAssistant";
 static string LoginCommand(){return "\""+Application.ExecutablePath+"\" /login";}
 static bool TrayOnly(string[] args){return args.Contains("/tray")&&!args.Contains("/login");}
 bool needsFirstSelection=true;
 int readyCount=-1;
 static ProcessStartInfo HiddenClient(Route r){return new ProcessStartInfo(r.PathOf(r.App)){UseShellExecute=false,WorkingDirectory=r.Dir,WindowStyle=ProcessWindowStyle.Hidden};}
 static bool FirstPass(bool initial,bool waiting,bool enabled,bool userPaused,int current){
  return initial||(waiting&&enabled&&!userPaused&&current>=0);
 }
 string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AstraLineAssistant");
 NotifyIcon tray;System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 bool busy,closing,auto=true,boot,online,starting=true,pending,paused,quiet;
 int port,bad,chosen=-1,lead,streak;string detail="正在准备客户端…",stamp="尚未检测",eventText="已开启本机监测";
 DateTime next=DateTime.Now,lastTick=DateTime.Now,changed=DateTime.MinValue,switchAt=DateTime.MinValue;
 void Save(string file,string data){try{Directory.CreateDirectory(folder);File.WriteAllText(Path.Combine(folder,file),data,Encoding.UTF8);}catch{eventText="本地记录写入失败";}}
 string Read(string file){try{return File.ReadAllText(Path.Combine(folder,file),Encoding.UTF8);}catch{return "";}}
 void Note(string text){eventText=DateTime.Now.ToString("HH:mm:ss")+"   "+text;Save("events.txt",string.Join(Environment.NewLine,new[]{DateTime.Now.ToString("MM-dd ")+eventText}.Concat(Read("events.txt").Split(new[]{Environment.NewLine},StringSplitOptions.RemoveEmptyEntries)).Take(60)));}
 void Info(string t){if(detail==t)return;detail=t;RequestView();}
 void Notify(string text){Note(text);tray.ShowBalloonTip(3000,"Astra 线路助手",text,ToolTipIcon.Info);}
 void Front(){Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;Activate();}
 bool polling;
 DateTime lastAdapterCheck=DateTime.MinValue;
 // Address and availability events invalidate the stable-state cache. Always
 // sample on reconnect, before a scheduled pass, and after wake or clock drift.
 static bool NeedAdapterSample(bool connected,DateTime now,DateTime sampled,DateTime due,DateTime change){
  return !connected||change!=DateTime.MinValue||now>=due||now<sampled||now-sampled>=TimeSpan.FromSeconds(10);
 }
 async void Tick(){
  if(closing||polling||lines.Length==0)return;
  var now=DateTime.Now;
  bool ok=online;
  if(NeedAdapterSample(online,now,lastAdapterCheck,busy?DateTime.MaxValue:next,changed)){
   polling=true;
   try{ok=await Task.Run(()=>Net.Online());}
   catch{return;}
   finally{polling=false;}
   if(closing||IsDisposed)return;
   lastAdapterCheck=now;
   now=DateTime.Now;
  }
  if(!ok){if(online){Note("网络断开，暂停测速");bad=0;RequestView();}online=false;lastTick=now;Info("等待热点连接，保留当前线路");return;}
  if(!online||(now-lastTick).TotalSeconds>25){online=true;changed=now;RequestView();}
  lastTick=now;
  if(changed!=DateTime.MinValue&&(now-changed).TotalSeconds>=6){changed=DateTime.MinValue;pending=true;bad=0;next=now;Note("检测到网络变化，重新检查已启用的线路");}
  if(busy)return;
  if(Net.Active()!=port){Sync();bad=0;if(port==0){paused=true;needsFirstSelection=false;}else if(port>0)paused=false;next=now.AddSeconds(4);}
  if(refreshClients&&now>=next&&changed==DateTime.MinValue){refreshClients=false;Run("手动测速",false,false);return;}
  if(now>=next&&changed==DateTime.MinValue)Run(pending?"热点重连":"定时检查",false,false);
 }
 bool Launch(Route r){
  if(r.Enabled&&!r.Running()&&r.Owner()==0&&File.Exists(r.PathOf(r.App))){
   var si=HiddenClient(r);
   using(var proc=Process.Start(si)){if(proc==null)return false;}
   Note("已在后台启动 "+r.Name);return true;
  }
  return false;
 }
 async Task<bool> ApplyRoute(Route dest,int before){
  if(closing||!dest.Enabled||!dest.Good)return false;
  bool connected=await Task.Run(()=>Net.Online());
  if(closing||!connected||dest.Owner()!=dest.Id)return false;
  if(before==dest.Port)return Net.Active()==before;
  if(!Net.Write(before,dest.Port))return false;
  Info("正在复核 "+dest.Name);
  var pass=await Task.WhenAll(Enumerable.Range(0,3).Select(i=>Task.Run(()=>Net.Fetch(dest.Port,i))));
  if(Net.Active()!=dest.Port)return false;
  if(pass.Count(t=>t>0)<2||dest.Owner()!=dest.Id){
   bool restored=Net.Write(dest.Port,before);Note(restored?"复核失败，已恢复原线路":"复核失败，请检查系统代理");return false;
  }
  paused=false;bad=0;streak=0;switchAt=DateTime.Now;Notify("已切换至 "+dest.Name+"，复核通过 "+pass.Count(t=>t>0)+"/3");return true;
 }
 void SelectLine(int i){if(busy)return;chosen=i;Run("指定线路",false,false);}
 static bool ShouldChange(bool autoOn,bool stop,bool initial,int active,int errors,double cooldown){return autoOn&&!stop&&(initial&&active==0||active>0&&errors>=2&&cooldown>=45);}
 static async Task ProbeAll(Route[] routes){
  // Bound concurrent curl processes even when the list grows beyond three.
  for(int start=0;start<routes.Length;start+=3)
   await Task.WhenAll(routes.Skip(start).Take(3).Select(r=>r.Probe()));
 }
 static Route Winner(Route[] routes){return routes.Where(r=>r.Enabled&&r.Good).OrderByDescending(r=>r.Score).FirstOrDefault();}
 async void Run(string reason,bool prefer,bool initial){
  if(busy||closing||lines.Length==0)return;
  refreshClients=false;busy=true;int old=Net.Active();int pick=chosen;chosen=-1;bool recheck=pending;pending=false;
  int wait=120;
  bool first=FirstPass(initial,needsFirstSelection,auto,paused,old);
  try{
   Sync();Info(reason+"  ·  正在对比已启用的线路…");
   if(old<0){Info("检测到其他代理或 PAC，仅测速，保留现有配置");}
   bool launched=false;
   if(old>=0&&(initial||first&&recheck||prefer||pick>=0||reason=="手动测速"||recheck&&auto&&!paused&&old>0)){
    var targets=pick>=0?new[]{lines[pick]}:lines;
    foreach(var r in targets){
     try{if(Launch(r))launched=true;}catch{Note("未能启动 "+r.Name);}
    }
    if(launched||initial&&await Task.Run(()=>targets.Any(r=>r.Running()&&r.Owner()==0))){
     for(int i=0;i<20&&!closing;i++){
      readyCount=await Task.Run(()=>targets.Count(t=>t.Owner()>0));if(closing)return;
      Info("后台启动中   ·   "+readyCount+" / "+targets.Length+" 个本机端口已就绪");
      if(launched&&old>0&&!paused&&Net.Active()==0&&lines.Any(t=>t.Port==old&&t.Owner()>0)) Net.Write(0,old);
      if(readyCount==targets.Length||readyCount>0&&i>=8)break;
      await Task.Delay(500);
     }
     if(closing)return;
     if(launched&&old>0&&!paused&&Net.Active()==0){
      if(lines.Any(t=>t.Port==old&&t.Owner()>0))Net.Write(0,old);
      else if(first&&auto)old=0;
     }
    }
   }
   if(closing)return;
   bool connected=await Task.Run(()=>Net.Online());if(closing)return;
   if(!connected){Info("等待热点连接，联网后自动检查线路");wait=10;return;}
   var verge=lines.FirstOrDefault(r=>r.Kind=="verge");
   if(recheck&&verge!=null)await Task.Run(()=>{if(verge.Owner()>0)Net.Flush();});
   if(closing)return;
   Info("正在检测节点和分组…");
   bool mayChange=old>=0&&(prefer||pick>=0&&lines[pick]==verge||auto&&(old>0||first)&&!paused);
   await Task.WhenAll(lines.Select(r=>Task.Run(()=>{
    if(r.Kind=="verge"&&Route.Same(r.Core,"verge-mihomo"))r.Node=Japan.Select(r,folder,mayChange,prefer||first&&mayChange);
    else r.Node="本地代理 · "+r.Port;
   })));
   if(closing)return;
   Info("正在复核线路连通性…");
   var direct=Task.Run(()=>Net.Fetch(0,0));
   await ProbeAll(lines);
   bool baseOk=await direct>0;
   if(closing)return;
   readyCount=lines.Count(r=>r.Id>0);stamp=DateTime.Now.ToString("HH:mm:ss");
   connected=await Task.Run(()=>Net.Online());if(closing)return;
   if(!connected||(!baseOk&&lines.All(r=>r.Wins==0))){Info("热点或移动数据暂不可用，稍后自动复测");bad=0;wait=18;return;}
   foreach(var r in lines){r.Record();Save(r.HistoryFile,string.Join(",",r.Hist));}
   Route top=Winner(lines);
   var cur=lines.FirstOrDefault(a=>a.Port==old);
   string line=string.Join("    ",lines.Select(a=>a.Name+" "+(a.Id<=0?"—":a.Wins+"/3")));
   Note(reason+"   "+line);
   if(old<0||Net.Active()!=old){needsFirstSelection=false;Info("系统代理已变化或由其他程序管理，保留原设置");return;}
   if(cur!=null&&!cur.Good){bad++;wait=bad<2?8:25;}else bad=0;
   if(pick>=0)top=lines[pick].Good?lines[pick]:null;
   if(top==null){Info(pick>=0?"所选线路未通过至少两项，保留原代理":"没有线路通过两项测试，保留原设置并重试");wait=20;return;}
   bool leading=cur!=null&&cur.Good&&top!=cur&&top.Score>=cur.Score+7;
   if(leading&&top.Port==lead)streak++;else{lead=top.Port;streak=leading?1:0;}
   bool upgrade=auto&&!paused&&old>0&&(first||streak>=2&&(DateTime.Now-switchAt).TotalSeconds>300);
   bool automatic=upgrade||ShouldChange(auto,paused,first,old,bad,(DateTime.Now-switchAt).TotalSeconds);
   if(prefer||pick>=0||automatic){
    if(await ApplyRoute(top,old)){needsFirstSelection=false;Info(top.Name+"  ·  已通过验证，正在使用");wait=120;}
    else{Info("未完成切换，请查看当前代理状态");wait=18;}
   }else if(old==0){needsFirstSelection=false;Info("系统代理已关闭   ·   推荐 "+top.Name+"，点击一键选优启用");}
   else if(bad>0){Info((auto?"当前线路不稳定，将复测后再决定是否切换":"当前线路不稳定，线路切换已关闭")+"   ·   备用 "+top.Name);}
   else Info(top==cur?"当前线路可用，综合排名第一":"当前线路可用   ·   本轮推荐 "+top.Name+"，需要时可一键选优");
  }catch(Exception ex){Info("本轮检查未完成，稍后重试");Note("检查异常  "+ex.GetType().Name);wait=25;}
  finally{starting=false;busy=false;next=DateTime.Now.AddSeconds(wait);if(!closing)Sync();}
 }
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 [STAThread]static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  if(args.Contains("/render")){RenderTests();return;}
  if(args.Contains("/verify")){Verify();return;}
  if(args.Contains("/preview")){Application.Run(new Desk(false,true));return;}
  if(args.Contains("/test")){Verify();return;}
  
  using(var mutex=new Mutex(false,@"Local\AstraLineDesk_v1")){
   using(var ev=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\AstraLineDesk_show")){
    bool acquired;try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}
    if(!acquired){ev.Set(); CheckOtherVersion();return;}
    var d=new Desk(TrayOnly(args));var reg=ThreadPool.RegisterWaitForSingleObject(ev,(s,t)=>{try{d.BeginInvoke((Action)d.Front);}catch{}},null,-1,false);
    Application.Run(d);reg.Unregister(null);mutex.ReleaseMutex();
   }
  }
 }
 static List<string> VerifyOffline(){
  var routes=SampleRoutes();var log=new List<string>();
  if(TrayOnly(new[]{"/login"})||!TrayOnly(new[]{"/tray"})||!LoginCommand().EndsWith(" /login")||routes.Any(r=>HiddenClient(r).WindowStyle!=ProcessWindowStyle.Hidden||HiddenClient(r).WorkingDirectory!=r.Dir))throw new Exception("login");
  bool reconnect=FirstPass(false,true,true,false,0);
  CheckClients(log);
  if(!reconnect||!ShouldChange(true,false,reconnect,0,0,100)||FirstPass(false,false,true,false,0)||FirstPass(false,true,true,true,0)||FirstPass(false,true,false,false,0)||FirstPass(false,true,true,false,-1))throw new Exception("first-selection");
  log.Add("foreground login, hidden clients, offline login, later reconnect, manual stop, foreign proxy passed");
  foreach(var r in routes){r.Id=1;r.Times=new[]{20,0,0};}
  if(Winner(routes)!=null)throw new Exception("unhealthy");
  routes[1].Times=new[]{200,180,140};routes[2].Times=new[]{100,0,101};
  if(Winner(routes)!=routes[1])throw new Exception("wins");
  for(int i=0;i<35;i++)routes[1].Record();
  if(routes[1].Hist.Count!=30||routes[1].Median!=180)throw new Exception("history");
  routes[2].Times=new[]{40,60,54};routes[2].Hist=new List<int>(Enumerable.Repeat(0,10));
  if(Winner(routes)!=routes[1])throw new Exception("stability");
  routes[1].Id=0;
  if(Winner(routes)!=routes[2])throw new Exception("stale");
  if(ShouldChange(true,false,false,7877,1,120)||ShouldChange(false,false,false,7877,2,120)||ShouldChange(true,true,false,7877,2,120)||ShouldChange(true,false,false,0,2,120)||ShouldChange(true,false,false,7877,2,30)||!ShouldChange(true,false,false,7877,2,65))throw new Exception("failover");
  log.Add("selection, median, history, stability, stale, retry, cooldown, pause, disabled, failover passed");
  return log;
 }
 static void Verify(){File.WriteAllLines("check.txt",VerifyOffline());}
}

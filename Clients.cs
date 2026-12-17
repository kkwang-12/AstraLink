using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

partial class Route {
 public bool Enabled=true;
 public string Kind,Exe,Listener;
 public string Key {get{return Kind=="custom"?"custom-"+Port:Kind;}}
 public string HistoryFile {get{return Kind=="custom"?Key+".txt":Port+".txt";}}
 public static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
 public static Route Custom(string name,string exe,string listener,int port){
  return new Route(name,port,Path.GetFileNameWithoutExtension(exe),Path.GetFileNameWithoutExtension(listener)){
   Exe=exe,Listener=listener,Node="本地代理 · "+port
  };
 }
}
partial class Desk {
 sealed class Entry{
  public string Kind{get;set;} public bool Enabled{get;set;}
  public string Name{get;set;} public string Exe{get;set;} public string Listener{get;set;} public int Port{get;set;}
 }
 sealed class ClientFile{
  public int Version{get;set;} public int Dormant{get;set;} public Entry[] Items{get;set;}
 }
 const string Catalog="clients.json";
 bool configError;
 static bool ValidExe(string p){
  return !string.IsNullOrEmpty(p)&&p.Length>3&&p[1]==':'&&p[2]=='\\'&&p.IndexOf(':',2)<0&&
   Route.Same(Path.GetExtension(p),".exe")&&Route.Same(Path.GetFullPath(p),p)&&!Route.Same(p,Application.ExecutablePath);
 }
 static bool Duplicate(Route[] items,Route item){
  return items.Any(x=>x.Key==item.Key||x.Port==item.Port||Route.Same(x.PathOf(x.App),item.PathOf(item.App))||Route.Same(x.Name,item.Name));
 }
 static string Encode(Route[] items,int dormant){
  return new JavaScriptSerializer().Serialize(new ClientFile{Version=1,Dormant=dormant,Items=items.Select(r=>new Entry{
   Name=r.Name,Kind=r.Kind,Port=r.Port,Enabled=r.Enabled,Exe=r.Exe,Listener=r.Listener
  }).ToArray()});
 }
 static Route[] Decode(string data,out int dormant){
  var file=new JavaScriptSerializer().Deserialize<ClientFile>(data);
  if(file==null||file.Version!=1||file.Items==null)throw new InvalidDataException();
  dormant=file.Dormant;
  var result=new List<Route>();
  foreach(var item in file.Items){
   if(item==null||item.Port<1||item.Port>65535||string.IsNullOrWhiteSpace(item.Name)||item.Name.Length>32||item.Name.Any(char.IsControl))throw new InvalidDataException();
   if(!ValidExe(item.Exe)||!ValidExe(item.Listener))throw new InvalidDataException();
   var r=Route.Custom(item.Name,item.Exe,item.Listener,item.Port);
   if(Duplicate(result.ToArray(),r))throw new InvalidDataException();
   r.Enabled=item.Enabled;result.Add(r);
  }
  return result.ToArray();
 }
 static Route[] Participating(Route[] list){return list.Where(r=>r.Enabled).ToArray();}
 void InstallList(Route[] list){
  clients=list;lines=Participating(list);
  if(!demo)Net.Managed=lines.Select(r=>r.Port).ToArray();
  readyCount=-1;chosen=-1;lead=bad=streak=0;
  if(lines.Length==0){starting=false;detail=clients.Length==0?"请添加客户端":"请启用客户端";}
 }
 static Route[] ReadCatalog(string directory,out int dormant){
  dormant=0;
  try{return Decode(File.ReadAllText(Path.Combine(directory,Catalog)),out dormant);}
  catch(FileNotFoundException){return new Route[0];}
  catch(DirectoryNotFoundException){return new Route[0];}
 }
 void LoadClients(){
  try{
   InstallList(ReadCatalog(folder,out Net.Dormant));
   foreach(var r in clients)LoadHistory(r);
  }catch{configError=true;InstallList(new Route[0]);alert="客户端配置读取失败，已暂停自动启动并保留原文件";}
 }
 void LoadHistory(Route r){
  foreach(string item in Read(r.HistoryFile).Split(',')){int v;if(int.TryParse(item,out v)&&v>=0&&v<=3)r.Hist.Add(v);}
  if(r.Hist.Count>30)r.Hist=r.Hist.Skip(r.Hist.Count-30).ToList();
 }
 static void AtomicList(string folder,string data){
  Directory.CreateDirectory(folder);
  string path=Path.Combine(folder,Catalog),tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,data);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{try{if(File.Exists(tmp))File.Delete(tmp);}catch{}}
 }
 void CommitClients(Route[] list){
  if(!demo){
   if(configError)throw new IOException();
   int dormant=Net.Dormant;
   if(Net.Active()==0){
    int previous=ProxyPort(false);
    if(lines.Any(r=>r.Port==previous)&&!list.Any(r=>r.Enabled&&r.Port==previous))dormant=previous;
   }
   AtomicList(folder,Encode(list,dormant));Net.Dormant=dormant;
  }
  InstallList(list);
 }
 static int ProxyPort(bool enabled){
  try{using(var key=Registry.CurrentUser.OpenSubKey(Net.Key)){
   if((Convert.ToInt32(key.GetValue("ProxyEnable",0))!=0)!=enabled)return 0;
   string a=Convert.ToString(key.GetValue("ProxyServer",""));int n;
   if(a.StartsWith("127.0.0.1:")&&int.TryParse(a.Substring(10),out n)&&n>0&&n<=65535)return n;
  }}catch{}return 0;
 }
 static Route Alternative(Route[] list,Route old){return Winner(list.Where(r=>r!=old).ToArray());}
 async Task<bool> HandOff(Route current){
  Route[] others=lines.Where(r=>r!=current).ToArray();
  if(others.Length==0)return false;
  if(demo){var winner=Alternative(lines,current);if(winner==null)return false;port=winner.Port;return true;}
  if(!await Task.Run(()=>Net.Online())||closing||Net.Active()!=current.Port)return false;
  foreach(var r in others)try{Launch(r);}catch{}
  for(int i=0;i<12&&!closing;i++){
   if(await Task.Run(()=>others.Any(r=>r.Owner()>0)))break;
   await Task.Delay(400);
  }
  if(closing||Net.Active()!=current.Port)return false;
  await ProbeAll(others);
  if(closing)return false;
  stamp=DateTime.Now.ToString("HH:mm:ss");
  foreach(var r in others.OrderByDescending(r=>r.Score)){
   if(!r.Good||Net.Active()!=current.Port)continue;
   if(await ApplyRoute(r,current.Port))return true;
  }
  return false;
 }
 static bool InUse(int port){
  try{
   using(var key=Registry.CurrentUser.OpenSubKey(Net.Key)){
    if(key==null)return true;
    if(Convert.ToInt32(key.GetValue("ProxyEnable",0))==0)return false;
    string address=Convert.ToString(key.GetValue("ProxyServer",""));
    foreach(var entry in address.Split(';')){
     string endpoint=entry.Substring(entry.LastIndexOf('=')+1).Trim();
     Uri uri;
     if(Uri.TryCreate(endpoint.Contains("://")?endpoint:"http://"+endpoint,UriKind.Absolute,out uri)&&uri.IsLoopback&&uri.Port==port)return true;
    }
    return false;
   }
  }catch{return true;}
 }
 bool refreshClients,exitingClient;
 async void Manage(string command,string key){
  var r=clients.FirstOrDefault(x=>x.Key==key);
  if(r==null||busy||closing||configError)return;
  bool remove=command=="delete",enable=command=="enable";
  if(!remove&&r.Enabled==enable)return;
  bool change=false,original=r.Enabled;
  try{
   if(!demo)port=Net.Active();
   if(!enable&&r.Port==port){
    busy=true;Info("正在验证备用线路…");Publish();
    if(!await HandOff(r)){
     if(!closing)alert=(demo?port:Net.Active())==r.Port?"没有可用的备用线路，已保留当前连接":"系统代理已变化，操作已取消";
     return;
    }
   }
   if(closing)return;
   if(!enable&&!demo&&(Net.Active()==r.Port||!remove&&InUse(r.Port))){alert="线路正在使用，操作已取消";return;}
   if(!remove)r.Enabled=enable;
   CommitClients(remove?clients.Where(x=>x!=r).ToArray():clients);
   change=true;
   if(remove){
    if(!demo)try{File.Delete(Path.Combine(folder,r.HistoryFile));}catch{}
    alert="已从 Astra 删除 "+r.Name;
   }else if(!demo){
    r.Id=0;r.Times=new int[0];if(enable)r.Node=r.Kind=="custom"?"本地代理 · "+r.Port:"等待检测";
   }
   if(command=="disable"&&!demo){
    busy=exitingClient=true;
    r.Live=false;
    var others=clients.Where(x=>x!=r).ToArray();
    Info("正在退出 "+r.Name+"…");Publish();
    string result=await Task.Run(()=>ClientExit.Stop(r,others,()=>InUse(r.Port)));
    if(!closing){alert=detail=result;Note(result);}
    return;
   }
   if(enable&&!demo){refreshClients=true;next=DateTime.Now.AddSeconds(2);}
   detail=remove?"已删除 "+r.Name:(enable?"已启用 ":"已停用 ")+r.Name;
  }catch{alert="操作未完成，请检查当前代理和本地配置";}
  finally{
   if(!change)r.Enabled=original;
   exitingClient=false;
   busy=false;
   if(!closing){if(!change)detail=alert;Sync();}
  }
 }
 static void CheckClients(List<string> log){
  var a=SampleRoutes();int d;
  a[2].Enabled=false;
  var kept=Decode(Encode(a,7892),out d);
  if(Participating(kept).Length!=2||kept[2].Enabled||d!=7892)throw new Exception("disabled persistence");
  foreach(var r in kept){r.Times=new[]{45,46,47};r.Id=1;}
  kept[2].Times=new[]{1,1,1};
  if(Alternative(kept,kept[0])!=kept[1])throw new Exception("disabled fallback");
  kept[1].Enabled=false;
  if(Alternative(kept,kept[0])!=null)throw new Exception("last route");
  var other=Route.Custom("Demo",@"C:\Demo\test.exe",@"C:\Demo\core.exe",18181);
  var mixed=Decode(Encode(new[]{kept[1],other},0),out d);
  if(mixed.Length!=2||Participating(mixed).Single().Listener!=other.Listener||!Duplicate(mixed,other))throw new Exception("manual add");
  if(Decode(Encode(new Route[0],0),out d).Length!=0)throw new Exception("empty");
  var save=Net.Managed;Net.Managed=new[]{18181};
  if(Net.ReadPort("127.0.0.1:18181",true)!=18181||Net.ReadPort("127.0.0.1:7892",true)!=-1||Net.ReadPort("127.0.0.1:18182",true)!=-1)throw new Exception("foreign guard");
  Net.Managed=save;
  {
   string path=Path.Combine(Path.GetTempPath(),"Astra 客户端 "+Guid.NewGuid().ToString("N"));
   string file=Path.Combine(path,Catalog);
   try{
    if(ReadCatalog(path,out d).Length!=0||d!=0)throw new Exception("First start must be empty");
    var listener=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);
    try{
     listener.Start();
     int testPort=((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
     var route=Route.Custom("测试",Path.Combine(path,"客户端.exe"),Application.ExecutablePath,testPort);
     using(var current=Process.GetCurrentProcess()){
      if(route.Owner()!=current.Id)throw new Exception("Local listener ownership");
     }
     route.Listener=Path.Combine(path,"other.exe");
     if(route.Owner()!=-1)throw new Exception("Wrong listener accepted");
     AtomicList(path,Encode(new[]{route},0));
     var saved=ReadCatalog(path,out d).Single();
     if(saved.Port!=testPort||saved.Listener!=route.Listener||saved.Exe!=route.Exe)throw new Exception("Portable route");
    }finally{listener.Stop();}
    log.Add("Pass: clean first start, local port owner and mismatch, Unicode paths and persisted custom port.");
    AtomicList(path,Encode(a,0));
    var restart=Decode(File.ReadAllText(file),out d);
    if(string.Join(",",Participating(restart).Select(r=>r.Kind))!="verge,firefly")throw new Exception("restart with paused client");
    AtomicList(path,Encode(new[]{restart[1],other},0));
    var next=Decode(File.ReadAllText(file),out d);
    if(next.Length!=2||next.Any(x=>x.Kind=="verge"||x.Kind=="ermao")||next[1].Port!=18181)throw new Exception("restart replacement");
    AtomicList(path,Encode(new Route[0],0));
    if(Decode(File.ReadAllText(file),out d).Length!=0)throw new Exception("restart empty");
    log.Add("Pass: isolated clients.json create, replace, reload after pause/delete/add and empty list.");
   }finally{if(File.Exists(file))File.Delete(file);if(Directory.Exists(path))Directory.Delete(path);}
  }
  log.Add("Pass: persistent 2/1/0 clients, generic core, duplicate guard, enabled winner, active fallback, external proxy.");
 }

 // Discovery reads only the local listener table, on demand. No connections
 // are made. Only selected executable paths can be stored as launchers.
 sealed class Choice{
  public string name,path,kind;
  public int port;
  public string core;
 }
 static Dictionary<int,string> Listeners(){
  var result=new Dictionary<int,string>();
  int size=0;Net.GetExtendedTcpTable(IntPtr.Zero,ref size,false,2,3,0);
  if(size<4)return result;
  var buf=Marshal.AllocHGlobal(size);
  try{
   if(Net.GetExtendedTcpTable(buf,ref size,false,2,3,0)!=0)return result;
   for(int j=0;j<Marshal.ReadInt32(buf);j++){
    int o=4+j*24,ip=Marshal.ReadInt32(buf,o+4);
    if(ip!=0&&ip!=0x0100007f)continue;
    int n=256*Marshal.ReadByte(buf,o+8)+Marshal.ReadByte(buf,o+9);
    try{using(var proc=Process.GetProcessById(Marshal.ReadInt32(buf,o+20))){
     result[n]=proc.MainModule.FileName;
    }}catch{}
   }
   return result;
  }finally{Marshal.FreeHGlobal(buf);}
 }
 static Choice Identify(string path,Dictionary<int,string> local){
  string dir=Path.GetDirectoryName(path)+@"\";
  int current=ProxyPort(true);
  var hits=local.Where(pair=>pair.Value.StartsWith(dir,StringComparison.OrdinalIgnoreCase)).ToArray();
  int port=hits.Any(x=>x.Key==current)?current:hits.Length==1?hits[0].Key:0;
  var app=Path.GetFileNameWithoutExtension(path);
  var display=Route.Same(app,"clash-verge")?"Clash Verge":Route.Same(app,"firefly")?"Firefly":Route.Same(app,"tcatcloud")?"二猫云":app;
  return new Choice{name=display,path=path,kind="custom",port=port,core=port==0?path:local[port]};
 }
 static Choice[] Discover(Route[] existing){
  var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(string name in new[]{"clash-verge","firefly","tcatcloud","v2rayN","Clash for Windows","nekoray","nekobox","FlClash","Hiddify","Clash Nyanpasu","Mihomo Party","Sparkle","sing-box","Qv2ray","Shadowsocks"}){
   foreach(var p in Process.GetProcessesByName(name))using(p)try{paths.Add(p.MainModule.FileName);}catch{}
   foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})try{
    using(var k=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+name+".exe")){
     if(k!=null){string path=Convert.ToString(k.GetValue("","")).Trim('"');if(File.Exists(path))paths.Add(path);}
    }
   }catch{}
  }
  var local=Listeners();int activePort=ProxyPort(true);
  string owner;
  if(local.TryGetValue(activePort,out owner)&&!owner.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows)+@"\",StringComparison.OrdinalIgnoreCase))paths.Add(owner);
  return paths.Where(x=>ValidExe(x)&&!existing.Any(y=>Route.Same(x,y.PathOf(y.App))||Route.Same(x,y.Listener??y.PathOf(y.Core)))).Select(x=>Identify(x,local)).ToArray();
 }
 Choice[] offers=new Choice[0];int discovery;
 void Reply(object obj){if(!closing&&!IsDisposed&&ready)browser.CoreWebView2.PostWebMessageAsJson(json.Serialize(obj));}
 async void FindClients(string mode){
  int token=++discovery;
  try{
   Choice[] found;
   if(demo){
    found=SampleRoutes().Where(x=>!clients.Any(y=>y.Kind==x.Kind)).Select(x=>new Choice{kind=x.Kind,name=x.Name,path=x.PathOf(x.App),port=x.Port,core=x.PathOf(x.Core)})
     .Concat(new[]{new Choice{kind="custom",name="示例客户端",port=10809,path=@"C:\Demo\Example.exe",core=@"C:\Demo\Example.exe"}}).ToArray();
   }else if(mode=="find")found=await Task.Run(()=>Discover(clients));
   else{
    using(var dlg=new OpenFileDialog{Title=mode=="core"?"选择代理核心程序":"选择客户端程序",Filter="应用程序 (*.exe)|*.exe",CheckFileExists=true,RestoreDirectory=true}){
     if(dlg.ShowDialog(this)!=DialogResult.OK){Reply(new{eventName="cancel"});return;}
     string path=dlg.FileName;
     if(!ValidExe(path))throw new InvalidDataException();
     var picked=await Task.Run(()=>Identify(path,Listeners()));
     found=offers.Concat(new[]{picked}).ToArray();
    }
   }
   if(token!=discovery||closing)return;
   offers=found;
   Reply(new{eventName="choices",mode,offers});
  }catch{Reply(new{eventName="problem",message="无法识别，请选择本机的客户端 .exe 文件"});}
 }
 bool adding;
 async void AddClient(string message){
  if(adding||closing)return;
  if(configError||busy){Reply(new{eventName="problem",message="请等待本轮检查完成后重试"});return;}
  adding=true;
  try{
   var data=json.Deserialize<Dictionary<string,string>>(message);
   var x=offers[int.Parse(data["choice"])];
   string name=data["name"].Trim();
   int number;
   if(name.Length==0||name.Length>32||name.Any(char.IsControl))throw new InvalidDataException("请输入 1 至 32 个字符的名称");
   if(!int.TryParse(data["port"],out number)||number<1||number>65535)throw new InvalidDataException("端口应在 1 至 65535 之间");
   if(!demo&&!File.Exists(x.path))throw new InvalidDataException("程序不存在，请重新选择");
   Route r;
   if(demo&&x.kind!="custom"&&number==x.port&&data["core"]=="-1"){
    r=SampleRoutes().Single(a=>a.Kind==x.kind);
   }else{
    int idx=int.Parse(data["core"]);
    string core=idx<0?x.core:offers[idx].path;
    if(!demo){
     if(!ValidExe(core)||!File.Exists(core))throw new InvalidDataException("请重新选择代理核心");
     var local=await Task.Run(()=>Listeners());if(closing)return;
     string owner;
     if(local.TryGetValue(number,out owner)){
      if(idx<0&&owner.StartsWith(Path.GetDirectoryName(x.path)+@"\",StringComparison.OrdinalIgnoreCase))core=owner;
      if(!Route.Same(owner,core))throw new InvalidDataException("端口由其他程序使用，请检查端口或选择对应的代理核心");
     }
    }
    r=Route.Custom(name,x.path,core,number);
   }
   if(Duplicate(clients,r))throw new InvalidDataException("名称、程序或端口已添加，请检查现有线路");
   if(busy)throw new InvalidDataException("正在测速，请稍后再试");
   if(!demo&&r.Owner()<0)throw new InvalidDataException("端口归属不匹配，请检查代理核心");
   CommitClients(clients.Concat(new[]{r}).ToArray());
   if(demo){r.Id=1;r.Times=new[]{121,130,110};r.Record();r.Node="本地代理 · "+r.Port;}
   else{refreshClients=true;next=DateTime.Now.AddSeconds(1);}
   detail="已添加 "+r.Name;alert=detail;Sync();Reply(new{eventName="added"});
  }catch(InvalidDataException ex){Reply(new{eventName="problem",message=ex.Message});}
  catch{Reply(new{eventName="problem",message="添加失败，请检查程序、端口和配置文件"});}
  finally{adding=false;}
 }
}

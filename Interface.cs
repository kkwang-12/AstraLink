using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
partial class Desk {
 const string Title="Astra 线路助手";
 readonly WebView2 browser=new WebView2();
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 bool demo,ready,loaded;
 string alert="",last="";

 Icon smallIcon,winIcon;
 float dpi;
 public Desk(bool hidden,bool sample=false){
  quiet=hidden;demo=sample;
  Text=Title+(demo?" · 交互预览":"");
  AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None; SizeGripStyle=SizeGripStyle.Hide;
  StartPosition=FormStartPosition.Manual;BackColor=Color.FromArgb(247,247,250);
  using(var g=CreateGraphics())dpi=g.DpiX/96;
  var a=Screen.PrimaryScreen.WorkingArea;
  MinimumSize=new Size((int)(420*dpi),(int)(378*dpi));
  Size=new Size(Math.Min(a.Width-36,(int)(930*dpi)),Math.Min(a.Height-36,(int)(844*dpi)));
  if(Boot.render){
   Location=new Point(-10000,-10000);
   MinimumSize=new Size(350,350);ClientSize=new Size(1200,970);ShowInTaskbar=false;
  }
  using(var st=new MemoryStream(Boot.Get("icons")))winIcon=new Icon(st,SystemInformation.IconSize);
  using(var st=new MemoryStream(Boot.Get("icons")))smallIcon=new Icon(st,SystemInformation.SmallIconSize);
  Icon=winIcon;browser.Dock=DockStyle.Fill;browser.DefaultBackgroundColor=acrylic?Color.Transparent:BackColor;Controls.Add(browser);
  Shown+=StartBrowser;
  if(demo){InstallList(SampleRoutes());Sample();return;}
  auto=Read("mode.txt")!="manual";needsFirstSelection=auto;
  LoadClients();
  tray=new NotifyIcon{Text=Title,Icon=smallIcon,Visible=true};tray.DoubleClick+=(s1,e)=>Front();
  var menu=new ContextMenuStrip();
  menu.Items.Add("打开线路助手",null,(s1,e)=>Front());
  menu.Items.Add("一键选优",null,(s1,e)=>{if(!busy&&port>=0)Run("托盘选优",true,false);});
  menu.Items.Add("退出监测，保留代理",null,(s1,e)=>{closing=true;Close();});
  tray.ContextMenuStrip=menu;
  FormClosing+=(s1,e)=>{if(!closing&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;if(ready&&Visible)browser.CoreWebView2.PostWebMessageAsString("confirm");else Hide();}else{closing=true;timer.Stop();tray.Visible=false;tray.Dispose();menu.Dispose();}};

  online=Net.Online();port=Net.Active();
  timer.Interval=2000;timer.Tick+=(s1,e)=>Tick();
  NetworkChange.NetworkAddressChanged+=AddressChanged;
  NetworkChange.NetworkAvailabilityChanged+=AvailabilityChanged;
  Shown+=(s1,e)=>{if(quiet)Hide();else Front();timer.Start();Run("启动检查",false,true);};
  Sync();
 }

 // CreateGraphics creates the HWND before the DPI-scaled Size is assigned.
 // Place it only on a hidden -> visible transition, with its final dimensions.
 bool openedOnce;
 static Point CenteredOrigin(Rectangle work,Size size){
  return new Point(work.Left+Math.Max(0,(work.Width-size.Width)/2),
                   work.Top+Math.Max(0,(work.Height-size.Height)/2));
 }
 void PlaceBeforeShow(){
  if(!Boot.render&&WindowState==FormWindowState.Normal){
   var screen=openedOnce?Screen.FromRectangle(Bounds):Screen.PrimaryScreen;
   Location=CenteredOrigin(screen.WorkingArea,Size);
   openedOnce=true;
  }
 }

 void AddressChanged(object sender,EventArgs args){
  if(!IsHandleCreated||closing)return;
  try{BeginInvoke((Action)(()=>{changed=DateTime.Now;lastAdapterCheck=DateTime.MinValue;}));}
  catch(InvalidOperationException){}
 }
 void AvailabilityChanged(object sender,NetworkAvailabilityEventArgs args){AddressChanged(sender,args);}
 protected override void Dispose(bool disposing){
  if(disposing){if(!demo){NetworkChange.NetworkAddressChanged-=AddressChanged;NetworkChange.NetworkAvailabilityChanged-=AvailabilityChanged;}timer.Dispose();if(smallIcon!=null)smallIcon.Dispose();if(winIcon!=null)winIcon.Dispose();}
  base.Dispose(disposing);
 }
 void Sync(){
  if(!demo){
   port=Net.Active();var r=lines.FirstOrDefault(a=>a.Port==port);
   tray.Text=Title+" · "+(r==null?"未接管":r.Name)+(auto?" · 自动":" · 手动");
   foreach(var x in lines)x.Live=x.Id>0||x.Running();
  }
  RequestView();
 }
 void ToggleAuto(){
  if(busy)return;
  auto=!auto;needsFirstSelection=false;bad=0;
  if(!demo){Save("mode.txt",auto?"auto":"manual");Note(auto?"已启用自动优选":"只测速，不自动更换线路");}
  Sync();
 }
 void ToggleProxy(){
  if(port<0||busy||lines.Length==0)return;
  if(demo){port=port==0?lines[0].Port:0;detail=port==0?"系统代理已关闭":"当前线路可用，综合排名第一";RequestView();return;}
  if(port==0){Run("重新选优",true,false);return;}
  try{
   if(Net.Write(port,0)){paused=true;needsFirstSelection=false;Note("已关闭系统代理，选择线路后恢复");Info("系统代理已关闭");}
   else alert="系统代理已变化，未能关闭";
  }catch{alert="无法关闭系统代理";}
  Sync();
 }
 static string NodeName(Route r){
  if(r.Node.StartsWith("tested="))return "日本 · 仅测速";
  int i=r.Node.LastIndexOf(" · ",StringComparison.Ordinal);
  return i>0&&r.Node.EndsWith(" ms")?r.Node.Substring(0,i):r.Node;
 }
 static string DelayText(Route r){
  if(r.Node.StartsWith("tested="))return "—";
  string n=NodeName(r);return n.Length<r.Node.Length?r.Node.Substring(n.Length+3):"—";
 }
 static void CheckOtherVersion(){
  if(Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Application.ExecutablePath)).Length>1)return;
  MessageBox.Show("旧版线路助手正在运行。请在旧版托盘菜单选择“退出监测，保留代理”，再打开新版。","Astra 线路助手",MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 void Publish(){
  if(!ready||closing||browser.IsDisposed)return;
  dirty=true;if(interactive||background||!Visible)return;dirty=false;
  string data=json.Serialize(new{
   demo,online,busy,exitingClient,starting,auto,detail,stamp,alert,configError,foreign=port<0,active=Array.FindIndex(clients,x=>x.Port==port),
   zoom=WindowState==FormWindowState.Maximized,
   routes=clients.Select((r,i)=>new{
    key=r.Key,kind=r.Kind,enabled=r.Enabled,
    name=r.Name,node=NodeName(r),delay=DelayText(r),median=r.Id>0?r.Median:0,
    rate=r.Hist.Count==0?"—":(100*r.Rate).ToString("0"),hist=r.Hist.ToArray(),
    pass=r.Id>0&&r.Times.Length==3?r.Wins:-1,good=r.Good,owner=Math.Sign(r.Id),run=r.Live
   }).ToArray()
  });
  if(data==last)return;
  browser.CoreWebView2.PostWebMessageAsJson(data);last=data;
 }
 async void StartBrowser(object sender,EventArgs args){
  try{
   var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Boot.root,"Profile"));
   if(IsDisposed)return;
   await browser.EnsureCoreWebView2Async(env);
   var core=browser.CoreWebView2;
   edges=new WindowEdges(this);
   core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.AreDevToolsEnabled=false;
   core.Settings.IsStatusBarEnabled=false;core.Settings.IsZoomControlEnabled=false;
   core.Settings.AreBrowserAcceleratorKeysEnabled=false;core.Settings.AreHostObjectsAllowed=false;
   core.Settings.IsNonClientRegionSupportEnabled=true;
   core.Settings.IsPinchZoomEnabled=false;
   core.NewWindowRequested+=(s,e)=>e.Handled=true;
   core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
   core.NavigationStarting+=(s,e)=>{if((e.Uri!="about:blank"&&!e.Uri.StartsWith("data:text/html"))||loaded&&!Boot.render)e.Cancel=true;};
   core.WebMessageReceived+=(s,e)=>{
    if(e.Source!="about:blank")return;
    string msg;try{msg=e.TryGetWebMessageAsString();}catch{return;}
    if(msg=="ready"){loaded=ready=true;last="";SetVisibility();Publish();return;}
    if(ready&&!closing)Receive(msg);
   };
   if(Boot.render){await VerifyUI();return;}
   core.NavigateToString(Boot.Text("html"));
  }catch(Exception ex){
   if(Boot.render){File.WriteAllText("error.txt",ex.ToString());Environment.ExitCode=1;Close();return;}
   if(!closing&&!IsDisposed)MessageBox.Show(this,"请安装或修复 Microsoft Edge WebView2 Runtime 后重试。"+ex.Message,Title);
  }
 }
 protected override void OnResize(EventArgs e){
  base.OnResize(e);
  if(sizing)ResizeViewport();
  if(edges!=null&&!sizing)edges.Layout();
  SetVisibility();
  bool maximized=WindowState==FormWindowState.Maximized;
  if(ready&&maximized!=lastMaximized){lastMaximized=maximized;RequestView();}
 }
 bool lastMaximized;
 protected override CreateParams CreateParams {
  get{var p=base.CreateParams;p.Style|=0x40000|0x10000|0x20000|0x80000;return p;}
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Limits{public Point Reserved,MaxSize,MaxPosition,Minimum,Maximum;}
 protected override void WndProc(ref Message m){
  // The buffered WebView covers the entire client area. Avoid synchronously
  // erasing the underlying glass on every WM_SIZE. Repaint once on exit.
  if(buffered&&acrylic){
   if(m.Msg==0x14){m.Result=(IntPtr)1;return;}
   if(m.Msg==0xf&&m.WParam==IntPtr.Zero){ValidateRect(Handle,IntPtr.Zero);m.Result=IntPtr.Zero;return;}
  }
  switch(m.Msg){
   case WM_ENTERSIZEMOVE:inMoveLoop=true;break;
   case WM_MOVING:case WM_SIZING:BeginMotion(m.Msg==WM_SIZING);break;
   case WM_EXITSIZEMOVE:case WM_CANCELMODE:EndMotion();break;
  }
  if(m.Msg==0x84&&edges!=null&&WindowState==FormWindowState.Normal){
   long v=m.LParam.ToInt64();var p=PointToClient(new Point(unchecked((short)v),unchecked((short)(v>>16))));
   int hit=edges.Hit(p.X,p.Y);
   if(hit!=1){m.Result=(IntPtr)hit;return;}
  }
  if(m.Msg==0x31e||m.Msg==0x31a||m.Msg==0x1a){base.WndProc(ref m);SetGlass();return;}
  if(m.Msg==0x85){m.Result=IntPtr.Zero;return;}
  if(m.Msg==0x86)m.LParam=(IntPtr)(-1);
  if(m.Msg==0x83){m.Result=IntPtr.Zero;return;}
  if(m.Msg==0x24&&dpi>0){
   base.WndProc(ref m);
   var limits=(Limits)Marshal.PtrToStructure(m.LParam,typeof(Limits));
   var screen=Screen.FromHandle(Handle);var work=screen.WorkingArea;
   limits.MaxPosition=new Point(work.Left-screen.Bounds.Left,work.Top-screen.Bounds.Top);
   limits.MaxSize=new Point(work.Width,work.Height);limits.Minimum=new Point(MinimumSize.Width,MinimumSize.Height);
   Marshal.StructureToPtr(limits,m.LParam,false);m.Result=IntPtr.Zero;return;
  }
  base.WndProc(ref m);
 }
 [DllImport("user32.dll")]static extern bool ValidateRect(IntPtr hwnd,IntPtr rect);
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr a,IntPtr b);
 void Receive(string msg){
  if(msg=="zoom"){WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;RequestView();return;}
  if(msg=="hide"){if(!demo)Hide();return;}
  if(msg=="quit"&&demo){Close();return;}
  if(msg=="find"||msg=="pick"||msg=="core"){FindClients(msg);return;}
  if(msg.StartsWith("add:")){AddClient(msg.Substring(4));return;}
  alert="";
  if(!busy){
   if(msg.StartsWith("enable:")||msg.StartsWith("disable:")||msg.StartsWith("delete:")){
    int colon=msg.IndexOf(':');Manage(msg.Substring(0,colon),msg.Substring(colon+1));return;
   }
   if(msg=="auto")ToggleAuto();
   else if(msg=="proxy")ToggleProxy();
   else if(lines.Length>0&&(msg=="test"||msg=="best"||msg.StartsWith("use:"))){
    int i=msg=="test"?-1:msg=="best"?-2:Array.FindIndex(lines,x=>x.Key==msg.Substring(4));
    if(i==-1&&msg!="test")return;
    if(i!=-1&&port<0||i>=0&&(lines[i].Id<0||lines[i].Port==port||lines[i].Id>0&&!lines[i].Good))return;
    if(demo)Simulate(i);
    else if(i>=0)SelectLine(i);
    else Run(i==-1?"手动测速":"重新选优",i==-2,false);
   }
  }
  RequestView();
 }
 void Sample(){
  starting=false;online=auto=boot=true;port=7877;stamp="16:23:35";detail="当前线路可用，综合排名第一";
  for(int i=0;i<3;i++){
   var r=lines[i];int t=i==0?439:635;
   r.Node=i==0?"日本04-ipv6 · 206 ms":"日本 · 组内自动优选";r.Id=1;
   r.Times=i==2?new int[3]:new[]{t-38,t+50,t};
   r.Hist=Enumerable.Repeat(3,30).ToList();
  }
  lines[0].Hist[22]=2;
  lines[1].Hist=Enumerable.Repeat(2,12).Concat(Enumerable.Repeat(3,6)).Concat(new[]{3,2,3,1,3,2,3,3,1,3,2,3}).ToList();
  lines[2].Hist[29]=0;lines[2].Hist[24]=2;
 }
 async void Simulate(int i){
  busy=true;detail="正在检测已启用的线路…";Publish();
  await Task.Delay(i==-2?1750:780);if(IsDisposed)return;
  if(i!=-1)port=lines[Math.Max(0,i)].Port;
  else foreach(var x in lines){if(x.Times.Length==3&&x.Good)x.Times[2]+=7;if(x.Kind=="verge")x.Node="日本04-ipv6 · 216 ms";}
  stamp=DateTime.Now.ToString("HH:mm:ss");busy=false;detail="当前线路可用";
  RequestView();
 }
}

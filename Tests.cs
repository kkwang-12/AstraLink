using System;
using System.IO;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Drawing;
using Microsoft.Web.WebView2.Core;
partial class Desk{
 static void RenderTests(){
  File.WriteAllLines("report.txt",VerifyOffline());
  if(CenteredOrigin(new Rectangle(0,0,3120,1984),new Size(1860,1688))!=new Point(630,148) ||
     CenteredOrigin(new Rectangle(-1920,40,1920,1040),new Size(931,845))!=new Point(-1426,137) ||
     CenteredOrigin(new Rectangle(48,0,800,600),new Size(840,756))!=new Point(48,0))
   throw new Exception("work area centering");
  Log("Pass: centered startup at 200%, offset work area, negative origin, odd dimensions, oversized window.");
  Application.Run(new Desk(false,true));
 }
 static void Log(string msg){File.AppendAllText("report.txt",msg+Environment.NewLine);}
 async Task<string> JS(string script){return await browser.CoreWebView2.ExecuteScriptAsync(script);}
 async Task Shot(string name){
  await Task.Delay(750);
  Log(name+" "+await JS("[innerWidth,innerHeight,devicePixelRatio,document.body.scrollWidth,document.body.scrollHeight,document.getElementById('heroName').innerText]"));
  using(var f=File.Create(name+".png"))await browser.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,f);
 }
 async Task Navigate(string id){
  ready=false;loaded=false;
  var t=new TaskCompletionSource<bool>();
  EventHandler<CoreWebView2NavigationCompletedEventArgs> handler=(s,e)=>t.TrySetResult(e.IsSuccess);
  browser.CoreWebView2.NavigationCompleted+=handler;
  browser.CoreWebView2.NavigateToString(Boot.Text(id));
  if(await Task.WhenAny(t.Task,Task.Delay(6000))!=t.Task||!t.Task.Result)throw new Exception("navigation "+id);
  browser.CoreWebView2.NavigationCompleted-=handler;
  await Task.Delay(300);
 }
 async Task ActivateElement(string selector){
  if(await JS("(function(){let e=document.querySelector('"+selector+"');if(!e||e.disabled)return false;e.click();return true})()")!="true")throw new Exception("click "+selector);
  await Task.Delay(100);
 }
 async Task AssertJS(string js){
  if(await JS(js)!="true")throw new Exception(js);
 }
 async Task CheckMotion(int initialType){
  var now=new DateTime(2026,1,1);
  var due=now.AddMinutes(2);
  int checks=0;var prev=DateTime.MinValue;
  for(int j=0;j<60;j++){
   var at=now.AddSeconds(j*2);
   if(NeedAdapterSample(true,at,prev,due,DateTime.MinValue)){prev=at;checks++;}
  }
  if(checks!=12||!NeedAdapterSample(true,now,now,due,now)||!NeedAdapterSample(false,now,now,due,DateTime.MinValue)
     ||!NeedAdapterSample(true,due,due,due,DateTime.MinValue))throw new Exception("adapter sampling");
  Log("Stable schedule over 120s: "+checks+" adapter polls. Change, offline and deadline bypass cache.");
  await JS("window.sent=0;chrome.webview.addEventListener('message',e=>{if(typeof e.data==='object')window.sent++})");
  var pos=Location;var sz=Size;
  var box=System.Runtime.InteropServices.Marshal.AllocHGlobal(16);
  try{
   for(int i=0;i<4;i++)System.Runtime.InteropServices.Marshal.WriteInt32(box,4*i,-10000+(i>=2?900:0));
   foreach(int code in new[]{WM_MOVING,WM_SIZING,WM_MOVING}){
    SendMessage(Handle,WM_ENTERSIZEMOVE,IntPtr.Zero,IntPtr.Zero);
    for(int k=0;k<40;k++){
     SendMessage(Handle,code,(IntPtr)(code==WM_SIZING?2:0),box);
     if(code==WM_SIZING)Width=sz.Width+k;else Left=pos.X+k;
     Invalidate();RequestView();await Task.Delay(8);
    }
    if(code==WM_SIZING){
     foreach(Size s in new[]{new Size(490,680),new Size(770,782),new Size(1024,855),new Size(930,844)}){
      Size=s;await Task.Delay(125);
      await AssertJS("document.body.classList.contains('sizing')&&Math.abs(document.querySelector('main').getBoundingClientRect().width*devicePixelRatio-"+ClientSize.Width+")<1.1&&Math.abs(document.querySelector('main').getBoundingClientRect().height*devicePixelRatio-"+ClientSize.Height+")<1.1&&getComputedStyle(document.querySelector('.hero')).appRegion==='no-drag'");
      if(browser.Width<ClientSize.Width||browser.Height<ClientSize.Height)throw new Exception("surface coverage");
     }
    }
    int tmp;
    DwmGetWindowAttribute(Handle,DWMWA_SYSTEMBACKDROP_TYPE,out tmp,4);
    if(acrylic&&tmp!=DWMSBT_MAINWINDOW)throw new Exception("motion backdrop="+tmp);
    await AssertJS("sent===0&&document.body.classList.contains('motion')&&getComputedStyle(document.querySelector('.hero')).backdropFilter==='none'");
    SendMessage(Handle,code==WM_MOVING?WM_CANCELMODE:WM_EXITSIZEMOVE,IntPtr.Zero,IntPtr.Zero);
    SendMessage(Handle,WM_EXITSIZEMOVE,IntPtr.Zero,IntPtr.Zero);
    await Task.Delay(150);
    DwmGetWindowAttribute(Handle,DWMWA_SYSTEMBACKDROP_TYPE,out tmp,4);
    if(tmp!=initialType||interactive||edges.Hit(Width-1,Height-1)!=17)throw new Exception("motion restore");
    await AssertJS("!document.body.classList.contains('motion')&&getComputedStyle(document.querySelector('.hero')).backdropFilter.includes('20px')");
    if(buffered||browser.Dock!=DockStyle.Fill||browser.Size!=ClientSize)throw new Exception("viewport restoration");
    await AssertJS("!document.body.classList.contains('sizing')&&!document.getElementById('app').style.width&&getComputedStyle(document.querySelector('.hero')).appRegion==='drag'&&getComputedStyle(document.getElementById('btnRetest')).pointerEvents!=='none'");
    Size=sz;Location=pos;
   }
  }finally{System.Runtime.InteropServices.Marshal.FreeHGlobal(box);}
  Log("Motion: lightweight backdrop, no state pushes, restored on cancel and exit, resize grips passed.");
  string saved=stamp;
  Hide();await Task.Delay(65);Show();await Task.Delay(500);
  if(background||browser.CoreWebView2.IsSuspended||!browser.Visible)throw new Exception("fast restore");
  Hide();await Task.Delay(950);
  Log("Hidden suspension="+browser.CoreWebView2.IsSuspended);
  for(int k=0;k<100;k++){stamp="hidden"+k;RequestView();}
  if(!dirty||!background||queued)throw new Exception("hidden scheduling");
  Show();await Task.Delay(450);
  await AssertJS("sent===1&&document.getElementById('heroTime').textContent==='hidden99'");
  if(background||browser.CoreWebView2.IsSuspended||!browser.Visible)throw new Exception("resume");
  stamp=saved;RequestView();await Task.Delay(250);
  Log("Focus after reopen "+await JS("document.activeElement.tagName+' '+document.activeElement.id"));
  Log("Tray burst: 100 changes -> one latest state, rapid reopen and normal resume passed.");
 }
 async Task CheckAppearance(){
  await JS("window.cssOf=q=>getComputedStyle(document.querySelector(q));window.aligned=()=>{const r=Array.from(document.querySelectorAll('.op>:first-child'),e=>e.getBoundingClientRect().right);return r.length===3&&Math.max(...r)-Math.min(...r)<0.6}");
  await AssertJS("aligned()&&cssOf('.c-name').fontWeight==='500'&&[...document.querySelectorAll('.row:first-child .val')].every(v=>getComputedStyle(v).fontWeight==='600')");
  await AssertJS("cssOf('.conn').color==='rgb(22, 131, 75)'&&cssOf('.conn .dot').backgroundColor===cssOf('.in-use').color&&cssOf('.conn .dot').backgroundColor===cssOf('.conn').color");
  await AssertJS("['.hero-node','.c-node','.auto .d','.proxy .sub'].every(q=>parseFloat(cssOf(q).fontSize)<=13&&parseFloat(cssOf(q).fontSize)>=12)&&cssOf('.cols').color==='rgb(76, 80, 88)'");
  await AssertJS("cssOf('.row:nth-child(3) .val:last-child').color==='rgb(161, 98, 7)'&&cssOf('.row:nth-child(3) .val:first-child').color!=='rgb(161, 98, 7)'&&document.querySelector('#addClient').title==='添加客户端'&&!!document.querySelector('#tglAuto .bolt')");
  // Isolated /render fixtures. The application continues to supply unmodified values.
  var a=clients[0];var b=clients[1];var c=clients[2];
  var t=a.Times;var u=b.Times;var h=a.Hist;var k=c.Hist;
  a.Times=new[]{997,999,1001};b.Times=new[]{998,1000,1002};
  a.Hist=new System.Collections.Generic.List<int>{0,3,3,3,3,3,3,3,3,3};c.Hist=new System.Collections.Generic.List<int>();
  c.Enabled=false;Publish();await Task.Delay(350);
  await AssertJS("aligned()&&cssOf('.row.paused .switch-btn').opacity==='1'&&cssOf('.row.paused .switch-btn').paddingRight==='0px'");
  await AssertJS("document.querySelector('#heroSuccess').textContent==='90%'&&!document.querySelector('.row:first-child .amber,#heroMedian.amber,#heroSuccess.amber,.row.paused .amber')&&cssOf('.row:nth-child(2) .val b').color==='rgb(161, 98, 7)'&&cssOf('.row:nth-child(2) .val:nth-child(2)').color==='rgb(161, 98, 7)'");
  await Shot("Thresholds");
  Size=new Size(420,680);await Task.Delay(370);await AssertJS("aligned()");await Shot("CompactRows");
  Size=new Size(930,844);await Task.Delay(400);
  a.Times=b.Times;a.Hist=new System.Collections.Generic.List<int>{2,3,3};c.Enabled=true;Publish();await Task.Delay(270);
  await AssertJS("cssOf('#heroMedian').color==='rgb(161, 98, 7)'&&cssOf('#heroSuccess').color==='rgb(161, 98, 7)'&&!document.querySelector('#bigNum.amber,.row:last-child .val:nth-child(2).amber')");
  await ActivateElement(".row");await JS("document.activeElement.blur()");
  await AssertJS("document.querySelector('#sheetSuccess').textContent==='89%'&&cssOf('#sheetSuccess').color==='rgb(161, 98, 7)'&&cssOf('#sheetMedian').color==='rgb(161, 98, 7)'");
  await Shot("SlowDetail");
  await JS("const style=document.createElement('style');style.id='hoverTest';style.textContent=[...document.styleSheets].flatMap(s=>Array.from(s.cssRules)).filter(r=>r.selectorText?.includes(':hover')&&/sheetDelete|win-btn/.test(r.selectorText)).map(r=>r.cssText.replaceAll(':hover','.test-hover')).join(' ');document.head.append(style);document.querySelectorAll('#sheetDelete,.win-btn').forEach(el=>el.classList.add('test-hover'))");
  await Task.Delay(400);
  await AssertJS("cssOf('#sheetDelete').backgroundColor==='rgba(192, 57, 43, 0.07)'&&cssOf('#btnClose').color==='rgb(192, 57, 43)'&&cssOf('#btnMinimize').backgroundColor==='rgba(32, 33, 36, 0.12)'&&cssOf('#btnMaximize').backgroundColor===cssOf('#btnMinimize').backgroundColor");
  await JS("document.querySelectorAll('.test-hover').forEach(el=>el.classList.remove('test-hover'));document.getElementById('hoverTest').remove()");
  await ActivateElement("#sheetClose");
  a.Times=t;b.Times=u;a.Hist=h;c.Hist=k;Publish();await Task.Delay(300);
  await AssertJS("!document.querySelector('#heroMedian.amber,#heroSuccess.amber,.row:nth-child(2) .val:first-child.amber')&&aligned()");
  Log("Pass: 999/1000 ms, 90%/89%, missing values, 0/3, pine green state, 500/600 type, compact and full right alignment, hover colors and reset.");
 }
 async Task CheckTitleDescenders(){
  await JS("document.documentElement.style.background='#f2f3f5'");
  // The detail overlay has its own layout. Open it while checking its title.
  foreach(string id in new[]{"heroName","sheetName"}){
   bool detail=id=="sheetName";
   if(detail){await ActivateElement(".row");await JS("document.activeElement.blur()");await Task.Delay(400);}
   string select="document.getElementById('"+id+"')";
   var bounds=json.Deserialize<double[]>(await JS("(()=>{const t="+select+",r=t.getBoundingClientRect();return [r.left,r.top,r.right,r.bottom,devicePixelRatio]})()"));
   string name=detail?"DetailTitle":"MainTitle";
   await Shot(name);
   double nextTop=json.Deserialize<double>(await JS(select+".nextElementSibling.getBoundingClientRect().top"));
   await JS(select+".style.overflow='visible'");
   await Shot(name+"Unclipped");
   await JS(select+".style.overflow=''");
   await JS(select+".style.paddingBlockEnd='0';"+select+".style.marginBlockEnd='0'");
   double previousTop=json.Deserialize<double>(await JS(select+".nextElementSibling.getBoundingClientRect().top"));
   await Shot(name+"Before");
   await JS(select+".style.paddingBlockEnd='';"+select+".style.marginBlockEnd=''");
   if(Math.Abs(nextTop-previousTop)>.04)throw new Exception("Title fix shifted layout: "+id);
   int clippedPixels=0;
   using(var fixedShot=new Bitmap(name+".png"))
   using(var reference=new Bitmap(name+"Unclipped.png"))
   using(var previous=new Bitmap(name+"Before.png")){
    double scale=bounds[4];
    int right=Math.Min(fixedShot.Width,(int)Math.Ceiling((bounds[0]+220)*scale));
    int bottom=Math.Min(fixedShot.Height,(int)Math.Ceiling((bounds[3]+1)*scale));
    for(int y=(int)(bounds[1]*scale);y<bottom;y++){
     for(int x=(int)(bounds[0]*scale);x<right;x++){
      bool ink=fixedShot.GetPixel(x,y).R<110;
      if(ink!=(reference.GetPixel(x,y).R<110))throw new Exception("Title differs from unclipped reference: "+id);
      if(ink&&previous.GetPixel(x,y).R>=110)clippedPixels++;
     }
    }
   }

   Log("Pass: "+id+" matches the unclipped title without moving the next line ("+clippedPixels+" recovered pixels).");
   if(detail)await ActivateElement("#sheetClose");
  }
 }

 async Task VerifyUI(){
  using(var appIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)){
   foreach(var item in new[]{appIcon,winIcon,smallIcon}){
    using(var bitmap=item.ToBitmap()){
     var center=bitmap.GetPixel(bitmap.Width/2,bitmap.Height/2);
     if(bitmap.GetPixel(0,0).A>5||center.A<240||center.G<=center.R||center.G<=center.B)throw new Exception("Invalid application icon");
     bitmap.Save(item==appIcon?"Executable.png":item==winIcon?"Window.png":"Tray.png",System.Drawing.Imaging.ImageFormat.Png);
    }
   }
  }
  Log("Pass: executable, window "+winIcon.Width+"px and tray "+smallIcon.Width+"px icons have transparent corners and green center.");
  int type;int hr=DwmGetWindowAttribute(Handle,DWMWA_SYSTEMBACKDROP_TYPE,out type,4);
  Log("DWM acrylic="+acrylic+" query="+hr+" backdrop="+type+" WebView2 alpha="+browser.DefaultBackgroundColor.A+" dpi="+dpi);
  browser.ZoomFactor=1/dpi;Size=new Size(930,844);
  await Navigate("html");if(!ready)throw new Exception("No native connection");
  await Shot("Transparent");
  browser.ZoomFactor=1;Size=new Size((int)(930*dpi),(int)(844*dpi));await Task.Delay(650);
  Log("Native scale "+await JS("[innerWidth,innerHeight,devicePixelRatio,document.body.scrollHeight,innerHeight-document.getElementById('tglAuto').getBoundingClientRect().bottom]"));
  await AssertJS("document.body.scrollHeight<=innerHeight+1&&innerHeight-document.getElementById('tglAuto').getBoundingClientRect().bottom<30");
  await CheckTitleDescenders();
  browser.ZoomFactor=1/dpi;Size=new Size(930,844);await Task.Delay(500);
  Log(await JS("[getComputedStyle(document.querySelector('.hero')).backgroundColor,getComputedStyle(document.querySelector('.hero')).backdropFilter,innerHeight-document.getElementById('tglAuto').getBoundingClientRect().bottom]"));
  // CapturePreviewAsync sees the WebView layer only. Supply a light test surface for readable PNGs.
  await JS("document.documentElement.style.background='#f2f3f5'");
  await Shot("Network");await CheckAppearance();
  await CheckMotion(type);
  await JS("document.activeElement.blur()");
  foreach(int width in new[]{420,480,598,599,660,689,690,721,800,874,875,900,901,920,930,1024,1122,1500}){
   Size=new Size(width,width==420?680:760);
   await Task.Delay(410);
   string dimensions=await JS("(()=>{let v=document.querySelector('.view.open');return [innerWidth,innerHeight,v.scrollWidth,v.clientWidth,v.scrollHeight,v.clientHeight,getComputedStyle(document.querySelector('.c-name')).fontSize]})()");
   await AssertJS("(()=>{const mark=document.querySelector('.co-brand'),r=mark.getBoundingClientRect(),stop=document.querySelector(innerWidth<=598?'.win-controls':'#btnRetest').getBoundingClientRect();return r.width>=80&&r.right+8<=stop.left&&getComputedStyle(mark).pointerEvents==='none'&&getComputedStyle(document.querySelector('.topbar')).appRegion==='drag'&&document.querySelector('#partner-art').getAttribute('href').startsWith('data:image/png;base64,iVBOR')})()");
   Log("Window, content, panel and type "+dimensions);
   if(width==420||width==901||width==1500)await Shot("Width"+width);
   await AssertJS("document.querySelector('main').getBoundingClientRect().x===0&&document.querySelector('main').clientWidth===innerWidth&&document.querySelector('.view.open').scrollWidth<=document.querySelector('.view.open').clientWidth+1&&document.querySelector('.topbar').scrollWidth<=document.querySelector('.topbar').clientWidth+1&&getComputedStyle(document.querySelector('.c-name')).fontSize==='16px'");
  }
  Size=new Size(930,844);await Task.Delay(450);
  await AssertJS("!document.querySelector('.logo')&&getComputedStyle(document.querySelector('.hero')).appRegion==='drag'&&getComputedStyle(document.querySelector('button')).appRegion==='no-drag'");
  Log("Header mark, drag region, control clearance, fixed text size and panel overflow checks passed.");

  Log(await JS("Array.from(document.querySelectorAll('*')).filter(e=>e.getBoundingClientRect().bottom>innerHeight+.1).map(e=>[e.tagName,e.id,e.className,e.getBoundingClientRect().bottom]).slice(0,15)"));
  await AssertJS("document.body.scrollHeight<=innerHeight+1");
  await AssertJS("!document.querySelector('aside,nav,.sidebar,#drawerButton,#scrim,[data-view],#view-settings,#view-history,#tglLogin,#pages')&&document.querySelectorAll('.view').length===1&&document.querySelector('#pageTitle').tagName==='H1'");
  await JS("document.dispatchEvent(new KeyboardEvent('keydown',{key:'b',ctrlKey:true}))");await Task.Delay(420);
  await AssertJS("document.querySelector('main').getBoundingClientRect().x===0&&document.querySelector('main').clientWidth===innerWidth&&Math.abs(document.querySelector('.hero').getBoundingClientRect().width-850)<1");
  Size=new Size(660,900);await Task.Delay(550);await Shot("Narrow");
  await AssertJS("!document.querySelector('main').inert&&document.querySelector('.hero').getBoundingClientRect().width>510&&getComputedStyle(document.querySelector('.topbar')).appRegion==='drag'");
  Size=new Size(930,844);await Task.Delay(650);
  Log("Pass: network only, no drawer, no title menu, no extra pages, main occupies the entire width.");
  await AssertJS("document.querySelectorAll('.row').length===3&&document.querySelectorAll('.switch-btn')[1].disabled");
  await ActivateElement(".row");await ActivateElement("#sheetBars");await AssertJS("document.querySelectorAll('#sheetBars i').length===30");await ActivateElement("#sheetClose");
  await ActivateElement(".row:nth-child(2) .switch-btn");await Task.Delay(1000);
  await AssertJS("document.getElementById('heroName').innerText==='Firefly'");
  await JS("window.keepRows=Array.from(document.querySelectorAll('.row'))");
  await ActivateElement("#btnOptimize");await Task.Delay(480);await AssertJS("matchMedia('(prefers-reduced-motion:reduce)').matches||document.getElementById('scanbar').style.transform.includes('scaleX')");await Task.Delay(1500);await AssertJS("document.getElementById('heroName').innerText==='Clash Verge'");
  await AssertJS("keepRows.every((row,i)=>row===document.querySelectorAll('.row')[i])&&!document.querySelector('.scanning')");
  await ActivateElement("#btnRetest");await Task.Delay(1500);
  await AssertJS("document.getElementById('bigNum').innerText==='216'");
  await ActivateElement("#tglProxy");await ActivateElement("#tglAuto");
  await Task.Delay(400);await AssertJS("getComputedStyle(document.querySelector('#tglAuto .switch'),'::after').transform==='none'");
  if(port!=0||auto||!boot)throw new Exception("flags");
  await ActivateElement("#btnClose");await ActivateElement("#quitConfirm");await AssertJS("document.querySelector('.tray.show')!=null");await ActivateElement("#btnRestore");
  await ActivateElement("#btnMaximize");await AssertJS("document.body.classList.contains('maximized')");await ActivateElement("#btnMaximize");

  port=7877;auto=true;Size=new Size(930,844);Publish();await Task.Delay(250);
  await ActivateElement(".row:nth-child(3)");await Shot("Detail");await AssertJS("getComputedStyle(document.querySelector('#overlay .sheet')).backgroundColor==='rgb(255, 255, 255)'&&getComputedStyle(document.getElementById('sheetName')).fontSize==='31px'&&getComputedStyle(document.getElementById('sheetMedian')).fontSize==='23px'");await AssertJS("cssOf('#sheetDelete').backgroundColor==='rgba(0, 0, 0, 0)'&&cssOf('#sheetDelete').color==='rgb(192, 57, 43)'&&cssOf('#sheetDelete').borderTopWidth==='0px'&&getComputedStyle(document.getElementById('sheetToggle')).backgroundColor==='rgb(29, 29, 31)'");
  await AssertJS("document.querySelectorAll('.client-actions button').length===2&&!document.getElementById('sheetUse')");
  await ActivateElement("#sheetToggle");await Shot("Paused");await AssertJS("cssOf('#sheetToggle').height==='46px'&&cssOf('#sheetToggle').fontSize==='15px'&&cssOf('#sheetToggle').fontWeight==='600'&&getComputedStyle(document.getElementById('sheetToggle')).backgroundColor==='rgb(29, 29, 31)'");
  Size=new Size(420,378);await Task.Delay(300);await Shot("Compact");await AssertJS("document.getElementById('sheetDelete').getBoundingClientRect().bottom<=innerHeight&&document.querySelector('#overlay .sheet').scrollWidth<=document.querySelector('#overlay .sheet').clientWidth+1");Log("Pass: solid white card, display and metric type size, compact dialog fits.");
  await AssertJS("document.getElementById('sheetToggle').getBoundingClientRect().right<innerWidth&&document.getElementById('sheetDelete').getBoundingClientRect().right<innerWidth");
  Size=new Size(930,844);await Task.Delay(300);
  await AssertJS("document.getElementById('sheetToggle').innerText==='启用'&&document.querySelector('#overlay.open')!==null&&document.querySelectorAll('.row.paused').length===1");
  if(lines.Length!=2||clients[2].Enabled)throw new Exception("exclude");
  await ActivateElement("#sheetToggle");await AssertJS("document.getElementById('sheetToggle').innerText==='停用'");
  await ActivateElement("#sheetDelete");await JS("document.activeElement.blur()");await Shot("Confirm");await AssertJS("cssOf('#sheetDelete').backgroundColor==='rgba(0, 0, 0, 0)'&&cssOf('#sheetDelete').color==='rgb(192, 57, 43)'");Log("Palette: neutral toggle in both states, text-only dark red delete and confirmation passed.");await ActivateElement("#sheetToggle");if(clients.Length!=3)throw new Exception("cancel delete");
  await ActivateElement("#sheetDelete");await ActivateElement("#sheetDelete");await Task.Delay(180);
  if(lines.Length!=2||clients.Length!=2)throw new Exception("remove");
  await ActivateElement(".row");await ActivateElement("#sheetToggle");await Task.Delay(150);
  if(port!=7878||lines.Length!=1)throw new Exception("fallback");
  await ActivateElement("#sheetClose");await ActivateElement(".row:nth-child(2)");await ActivateElement("#sheetToggle");
  if(lines.Length!=1||port!=7878)throw new Exception("last active guard");
  await ActivateElement("#sheetClose");await ActivateElement("#addClient");await Task.Delay(250);await Shot("Add");
  await ActivateElement("#addSave");await Task.Delay(200);
  if(clients.Length!=3||clients[2].Kind!="ermao")throw new Exception("restore");
  await ActivateElement("#addClient");await ActivateElement("#pickFile");await ActivateElement("#addSave");await Task.Delay(220);
  if(clients.Length!=4||clients[3].Kind!="custom")throw new Exception("manual");
  await ActivateElement(".row:nth-child(4) .switch-btn");await Task.Delay(950);
  if(port!=10809)throw new Exception("select fourth");
  await ActivateElement("#addClient");await ActivateElement("#addSave");
  await AssertJS("document.getElementById('addHelp').classList.contains('problem')");
  await ActivateElement("#addClose");await ActivateElement("#tglProxy");
  for(int n=4;n>0;n--){await ActivateElement(".row");await ActivateElement("#sheetDelete");await ActivateElement("#sheetDelete");}
  await AssertJS("!document.getElementById('emptyList').hidden&&document.getElementById('btnOptimize').disabled");
  await ActivateElement("#emptyList");await ActivateElement("#addSave");
  if(clients.Length!=1)throw new Exception("empty recovery");
  Log("Pass: in-place toggle both ways, cancel and confirm delete, fallback, last connected guard, rediscovery, duplicate, 4th client, 0 -> 1.");
  port=-1;Publish();await Task.Delay(250);await AssertJS("document.querySelector('#tglProxy').disabled&&document.querySelector('#btnOptimize').disabled");
  Log("Pass: native bridge, disabled route, detail 12/30, select, optimize, test, toggles, preview tray, zoom, foreign proxy.");
  Close();
 }
}

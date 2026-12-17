using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

partial class Desk {
 const int WM_ENTERSIZEMOVE=0x231, WM_EXITSIZEMOVE=0x232, WM_MOVING=0x216, WM_SIZING=0x214, WM_CANCELMODE=0x1f;
 const int DWMSBT_MAINWINDOW=2;
 bool inMoveLoop,interactive,sizing,lightBackdrop;
 bool queued,dirty,sleepPending,background;
 int visibilityEpoch;

 // During interactive sizing, keep a reusable, parent-clipped WebView surface.
 // Layout follows the exact client size. Only grow the surface when needed.
 bool buffered;
 System.Drawing.Size sentSize;
 void ResizeViewport(){
  if(!buffered||closing||!Visible||WindowState!=FormWindowState.Normal)return;
  var size=ClientSize;
  if(size.Width<1||size.Height<1||sentSize==size)return;
  sentSize=size;
  browser.CoreWebView2.PostWebMessageAsString("viewport "+size.Width+" "+size.Height);
  var canvas=browser.Size;
  int pad=(int)(160*dpi);
  if(size.Width>canvas.Width)canvas.Width=size.Width+pad;
  if(size.Height>canvas.Height)canvas.Height=size.Height+pad;
  if(canvas!=browser.Size)browser.Size=canvas;
 }
 void BeginMotion(bool resize){
  if(!inMoveLoop||interactive||closing||!Visible)return;
  interactive=true;sizing=resize;
  if(acrylic)lightBackdrop=SetDwm(DWMWA_SYSTEMBACKDROP_TYPE,DWMSBT_MAINWINDOW)==0;
  if(ready)browser.CoreWebView2.PostWebMessageAsString("motion");
  if(ready&&resize&&WindowState==FormWindowState.Normal){
   browser.Dock=DockStyle.None;buffered=true;sentSize=System.Drawing.Size.Empty;ResizeViewport();
  }
 }
 // Windows moves the whole HWND tree. Coalesce managed LocationChanged
 // subscribers (including WebView2's position sync) during a pure move.
 bool moved;
 protected override void OnLocationChanged(EventArgs e){
  if(interactive&&!sizing){moved=true;return;}
  base.OnLocationChanged(e);
 }
 void EndMotion(){
  inMoveLoop=false;
  if(!interactive)return;
  interactive=false;sizing=false;
  if(buffered){buffered=false;browser.Dock=DockStyle.Fill;Invalidate();}
  if(lightBackdrop){
   lightBackdrop=false;
   if(acrylic&&SetDwm(DWMWA_SYSTEMBACKDROP_TYPE,DWMSBT_TRANSIENTWINDOW)!=0)SetGlass();
  }
  if(moved){moved=false;base.OnLocationChanged(EventArgs.Empty);}
  if(edges!=null)edges.Layout();
  if(!ready||closing||browser.IsDisposed)return;
  browser.CoreWebView2.PostWebMessageAsString("rest");
  if(dirty)RequestView();
 }

 // A business-state change requests a single snapshot on the next UI turn.
 // Paint, resize and shadow invalidations never serialize routes.
 void RequestView(){
  if(!ready||closing||IsDisposed||Disposing)return;
  dirty=true;
  if(queued||interactive||background||!Visible)return;
  queued=true;
  BeginInvoke((Action)(()=>{
   queued=false;
   if(dirty)Publish();
  }));
 }
 void SetVisibility(){
  if(!ready||closing||IsDisposed||Disposing||browser.IsDisposed)return;
  bool hide=!Visible||WindowState==FormWindowState.Minimized;
  if(hide==background)return;
  background=hide;
  ++visibilityEpoch;
  if(hide){
   EndMotion();
   browser.Visible=false;
   SleepAfterHide(visibilityEpoch);
  }else{
   browser.Visible=true;
   WakeView();
  }
 }
 void WakeView(){
  var core=browser.CoreWebView2;
  try{core.Resume();}catch(COMException){}catch(InvalidOperationException){}catch(NotImplementedException){}
  if(dirty)Publish();
 }
 async void SleepAfterHide(int epoch){
  // Avoid sleeping on a brief minimize/restore. The monitor stays independent.
  await Task.Delay(350);
  if(epoch!=visibilityEpoch||!background||sleepPending||closing||IsDisposed||browser.IsDisposed)return;
  sleepPending=true;
  try{
   await browser.CoreWebView2.TrySuspendAsync();
  }catch(COMException){}catch(InvalidOperationException){}catch(NotImplementedException){}
  finally{sleepPending=false;}
  if(closing||IsDisposed||browser.IsDisposed)return;
  if(!background)WakeView();
  else if(epoch!=visibilityEpoch)SleepAfterHide(visibilityEpoch);
 }
 // Hide the child while its parent is still visible so WebView2 receives
 // the visibility transition before suspension is requested.
 protected override void SetVisibleCore(bool value){
  if(!value&&browser!=null&&!browser.IsDisposed&&Visible)browser.Visible=false;
  if(value&&!Visible)PlaceBeforeShow();
  base.SetVisibleCore(value);
  if(value&&browser!=null&&!browser.IsDisposed&&!browser.Visible)browser.Visible=true;
 }
 protected override void OnVisibleChanged(EventArgs e){
  base.OnVisibleChanged(e);
  SetVisibility();
 }
}

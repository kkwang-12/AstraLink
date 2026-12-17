using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Desk {
 const int DWMWA_SYSTEMBACKDROP_TYPE=38, DWMSBT_TRANSIENTWINDOW=3;
 const int DWMWA_BORDER_COLOR=34, DWMWA_WINDOW_CORNER_PREFERENCE=33;
 [StructLayout(LayoutKind.Sequential)] struct Margins {public int left,right,top,bottom;}
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out int value,int size);
 [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd,ref Margins margins);
 bool acrylic;
 int SetDwm(int attr,int value){return DwmSetWindowAttribute(Handle,attr,ref value,sizeof(int));}
 void SetGlass(){
  if(!IsHandleCreated||IsDisposed||Disposing)return;
  bool ok=false;
  try {
   SetDwm(DWMWA_BORDER_COLOR,unchecked((int)0xfffffffe));
   SetDwm(DWMWA_WINDOW_CORNER_PREFERENCE,2);
   int type;
   if(!SystemInformation.HighContrast && SetDwm(DWMWA_SYSTEMBACKDROP_TYPE,DWMSBT_TRANSIENTWINDOW)==0 &&
       DwmGetWindowAttribute(Handle,DWMWA_SYSTEMBACKDROP_TYPE,out type,4)==0 && type==DWMSBT_TRANSIENTWINDOW){
    var all=new Margins{left=-1,right=-1,top=-1,bottom=-1};
    ok=DwmExtendFrameIntoClientArea(Handle,ref all)==0;
   }
   if(!ok){var reset=new Margins();DwmExtendFrameIntoClientArea(Handle,ref reset);}
  }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  acrylic=ok;
  if(browser!=null)browser.DefaultBackgroundColor=ok?Color.Transparent:BackColor;
  Invalidate();
 }
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);SetGlass();
 }
 // Clear only exposed pixels to transparent black on the extended frame.
 // GDI+ Graphics.Clear used to stall the native resize loop at high DPI.
 [DllImport("gdi32.dll")]static extern bool PatBlt(IntPtr dc,int x,int y,int width,int height,uint op);
 const uint BLACKNESS=0x42;
 protected override void OnPaintBackground(PaintEventArgs e){
  if(!acrylic){base.OnPaintBackground(e);return;}
  var area=e.ClipRectangle;
  if(area.Width<=0||area.Height<=0)return;
  var dc=e.Graphics.GetHdc();
  try{PatBlt(dc,area.Left,area.Top,area.Width,area.Height,BLACKNESS);}
  finally{e.Graphics.ReleaseHdc(dc);}
 }
}

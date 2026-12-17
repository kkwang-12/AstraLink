using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Desk{
 // A hollow, non-painting native child keeps WebView2 from taking mouse
 // capture at the perimeter. Windows runs the modal resize loop itself.
 sealed class WindowEdges:NativeWindow {
  readonly Desk host;
  int edge,corner,w,h;bool shown;
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
  [DllImport("user32.dll")]static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);
  [DllImport("user32.dll")]static extern bool ValidateRect(IntPtr hwnd,IntPtr area);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr o);
  internal WindowEdges(Desk owner){
   host=owner;
   CreateHandle(new CreateParams{Parent=owner.Handle,ClassName="STATIC",Style=0x40000000,ExStyle=0x08000020});
   Layout();
  }
  internal void Layout(){
   if(Handle==IntPtr.Zero||host.WindowState!=FormWindowState.Normal){
    if(shown&&Handle!=IntPtr.Zero)SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x97);shown=false;
    return;
   }
   if(shown&&w==host.ClientSize.Width&&h==host.ClientSize.Height)return;
   w=host.ClientSize.Width;h=host.ClientSize.Height;
   edge=(int)Math.Ceiling(7*host.dpi);corner=(int)Math.Ceiling(16*host.dpi);
   if(w<=2*corner||h<=2*corner)return;
   using(var r=new Region(new Rectangle(0,0,w,h))){
    r.Exclude(new Rectangle(edge,edge,w-edge*2,h-edge*2));
    foreach(int x in new[]{0,w-corner})foreach(int y in new[]{0,h-corner})r.Union(new Rectangle(x,y,corner,corner));
    using(var g=host.CreateGraphics()){
     var hrgn=r.GetHrgn(g);
     if(SetWindowRgn(Handle,hrgn,false)==0)DeleteObject(hrgn);
    }
   }
   shown=SetWindowPos(Handle,IntPtr.Zero,0,0,w,h,0x50);
  }
  internal int Hit(int x,int y){
   if(host.WindowState!=FormWindowState.Normal)return 1;
   if(x<corner&&y<corner)return 13;
   if(x>=w-corner&&y<corner)return 14;
   if(x<corner&&y>=h-corner)return 16;
   if(x>=w-corner&&y>=h-corner)return 17;
   return x<edge?10:x>=w-edge?11:y<edge?12:y>=h-edge?15:1;
  }
  protected override void WndProc(ref Message m){
   switch(m.Msg){
    case 0x84:
     var n=m.LParam.ToInt64();
     var pt=host.PointToClient(new Point(unchecked((short)n),unchecked((short)(n>>16))));
     m.Result=(IntPtr)Hit(pt.X,pt.Y);return;
    case 0x20:
     int ht=(int)(m.LParam.ToInt64()&65535);
     Cursor.Current=ht==10||ht==11?Cursors.SizeWE:ht==12||ht==15?Cursors.SizeNS:ht==13||ht==17?Cursors.SizeNWSE:Cursors.SizeNESW;
     m.Result=(IntPtr)1;return;
    case 0xa1:case 0xa3:
     ReleaseCapture();m.Result=SendMessage(host.Handle,m.Msg,m.WParam,m.LParam);return;
    case 0x14:m.Result=(IntPtr)1;return;
    case 0xf:ValidateRect(Handle,IntPtr.Zero);m.Result=IntPtr.Zero;return;
   }
   base.WndProc(ref m);
  }
 }
 WindowEdges edges;
}

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Runtime.CompilerServices;
using Microsoft.Web.WebView2.Core;

static class Boot {
 internal static bool render;
 internal static string root;
 public static byte[] Get(string id){
  using(var s=typeof(Boot).Assembly.GetManifestResourceStream(id))
  using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}
 }
 public static string Text(string id){return System.Text.Encoding.UTF8.GetString(Get(id)).TrimStart('\ufeff');}
 static Assembly Resolve(object o,ResolveEventArgs a){
  string name=new AssemblyName(a.Name).Name;
  return name=="Microsoft.Web.WebView2.Core"||name=="Microsoft.Web.WebView2.WinForms"?Assembly.Load(Get(name)):null;
 }
 [STAThread] static int Main(string[] args){
  AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  render=args.Contains("/render");
  try{
   root=render?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"qa"):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AstraLineAssistant",args.Contains("/preview")?"Preview":"Browser");
   var bytes=Get("loader");string hash;
   using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
   string sdk=Path.Combine(root,hash.Substring(0,16));
   Directory.CreateDirectory(sdk);
   var path=Path.Combine(sdk,"WebView2Loader.dll");
   if(!File.Exists(path)){
    string tmp=path+"."+Guid.NewGuid().ToString("N");
    File.WriteAllBytes(tmp,bytes);
    try{File.Move(tmp,path);}catch(IOException){if(!File.Exists(path))throw;File.Delete(tmp);}
   }
   if(!File.ReadAllBytes(path).SequenceEqual(bytes))throw new IOException("WebView2 加载组件校验失败。");
   Start(args,sdk);
   return Environment.ExitCode;
  }catch(Exception e){
   if(render||args.Contains("/verify"))File.WriteAllText("error.txt",e.ToString());
   else MessageBox.Show("无法启动线路助手。"+e.Message,"Astra");
   return 1;
  }
 }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static void Start(string[] args,string sdk){CoreWebView2Environment.SetLoaderDllFolderPath(sdk);Desk.StartApp(args);}
}
partial class Desk { internal static void StartApp(string[] args){Main(args);} }

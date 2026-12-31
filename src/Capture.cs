using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;

static class Capture {
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
 [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out Rectangle rect);
 [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref Point pt);
 [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")] static extern uint SendInput(uint n,Input[] inputs,int size);
 [StructLayout(LayoutKind.Explicit,Size=40)]
 struct Input {
  [FieldOffset(0)] public uint type;
  [FieldOffset(8)] public ushort key;
  [FieldOffset(10)] public ushort scan;
  [FieldOffset(12)] public uint flags;
 }
 public static IntPtr Game(){
  var h=GetForegroundWindow();uint id;
  if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out id)==0)return IntPtr.Zero;
  try{using(var p=Process.GetProcessById((int)id))
    return p.ProcessName.Equals("nightreign",StringComparison.OrdinalIgnoreCase)?h:IntPtr.Zero;}
  catch{return IntPtr.Zero;}
 }
 static void Require(IntPtr h,CancellationToken token){
  token.ThrowIfCancellationRequested();
  if(h==IntPtr.Zero||GetForegroundWindow()!=h)throw new Exception("游戏已失去焦点");
 }
 static Bitmap Frame(IntPtr h,CancellationToken token){
  Require(h,token);
  var old=SetThreadDpiAwarenessContext(new IntPtr(-4));
  try{
   Rectangle r;Point pt=Point.Empty;
   if(!GetClientRect(h,out r)||!ClientToScreen(h,ref pt)||r.Width<960||r.Height<540||r.Width>8192||r.Height>4608)
    throw new Exception("请使用 16:9 无边框或窗口模式");
   var im=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb);
   try{
    using(var g=Graphics.FromImage(im))g.CopyFromScreen(pt,Point.Empty,r.Size,CopyPixelOperation.SourceCopy);
    Require(h,token);return im;
   }catch{im.Dispose();throw;}
  }finally{if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old);}
 }
 static void Right(IntPtr h,CancellationToken token){
  Require(h,token);
  foreach(int k in new[]{16,17,18,91,92,37,39})
   if(GetAsyncKeyState(k)<0)throw new Exception("请松开方向键和修饰键");
  var input=new[]{new Input{type=1,scan=0x4D,flags=9}};
  if(SendInput(1,input,40)!=1)throw new Exception("右方向键发送失败");
  try{Thread.Sleep(68);}
  finally{input[0].flags=11;if(SendInput(1,input,40)!=1)throw new Exception("请按一下右方向键并松开");}
 }
 public static List<Shot> Start(IntPtr h,CancellationToken token,Action<int> report){
   return Collect(()=>Frame(h,token),()=>Right(h,token),ms=>{
     token.WaitHandle.WaitOne(ms);Require(h,token);
   },report);
 }
 // Normalize the strip against the detail frame. Only this mode needs the
 // upper carousel; manual file import still works with cropped images.
 static int ReadStrip(Bitmap im,Rectangle box,int index){
   using(var strip=new Bitmap(960,144)){
    float scale=96f/box.Width;
    using(var g=Graphics.FromImage(strip)){
     g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
     g.DrawImage(im,130-box.X*scale,235-box.Y*scale,im.Width*scale,im.Height*scale);
    }
    int slot=-1,peak=0,second=0;
    for(int i=0;i<6;i++){
     int best=0;
     for(int y=3;y<=27;y++){
      int v=0;
      for(int x=0;x<40;x++)v+=strip.GetPixel(108+i*134+x*2,y).G;
      best=Math.Max(best,v/40);
     }
     if(best>peak){second=peak;peak=best;slot=i;}else second=Math.Max(best,second);
    }
    if(peak<62||peak-second<20)return -1;
    Func<int,bool> arrow=x=>{
     int n=0;
     for(int y=37;y<91;y++)for(int j=x-17;j<=x+17;j++)if(strip.GetPixel(j,y).G>115)n++;
     return n>12;
    };
    bool left=arrow(76),right=arrow(891);
    if(!left&&!right)return -1;
    if(!left&&slot!=index||!right&&slot+4!=index)return -1;
    if(index==0&&(left||slot!=0)||index==9&&(right||slot!=5))return -1;
    if(slot>index||index-slot>4)return -1;
    return slot;
   }
 }
 static byte[] Signature(Bitmap im,Rectangle b){
   using(var tiny=new Bitmap(160,80)){
     using(var g=Graphics.FromImage(tiny)){
       g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
       g.DrawImage(im,new Rectangle(0,0,160,80),b.X+b.Width*1.3f,b.Y+b.Width*.53f,b.Width*3.5f,b.Width*1.82f,GraphicsUnit.Pixel);
     }
     var buf=new byte[160*80*3];
     var data=tiny.LockBits(new Rectangle(0,0,160,80),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
     Marshal.Copy(data.Scan0,buf,0,buf.Length);tiny.UnlockBits(data);return buf;
   }
 }
 static double Delta(byte[] a,byte[] b){
   int sum=0;for(int i=1;i<a.Length;i+=3)sum+=Math.Abs(a[i]-b[i]);
   return sum*3.0/a.Length;
 }
 public static List<Shot> Collect(Func<Bitmap> frame,Action move,Action<int> wait,Action<int> report){
  var items=new List<Shot>();byte[] previous=null;
  try{
   for(int i=0;i<10;i++){
    if(i>0)move();
    wait(i==0?120:340);
    string reason="画面不稳定"; Shot last=null;int lastSlot=-1;byte[] lastSig=null;
    for(int attempt=0;attempt<8;attempt++){
     if(attempt>0)wait(105);
     using(var im=frame()){
      Shot s;
      try{s=Shot.Measure(im,"自动截图-"+(i+1).ToString("00")+".png",true);}
      catch(Exception e){reason=e.Message;last=null;continue;}
      if(!s.Located||s.Score<.76||s.Neg>s.Size){reason="详情定位失败 "+s.Box+" 得分 "+s.Score.ToString("F2");last=null;continue;}
      int slot=ReadStrip(im,s.Box,i);
      if(slot<0){reason="上排选框或翻页箭头不符，详情坐标 "+s.Box.Location;last=null;continue;}
      reason="详情未切换或画面不稳定";var signature=Signature(im,s.Box);
      if(i>0&&previous!=null&&items[i-1].Icon==s.Icon&&Delta(previous,signature)<1.2){last=null;continue;}
      if(last!=null&&slot==lastSlot&&s.Icon==last.Icon&&s.Neg==last.Neg&&Delta(lastSig,signature)<1.6){
       wait(0);
       int pad=s.Box.Width/12;
       var crop=Rectangle.Intersect(new Rectangle(Point.Empty,im.Size),
         new Rectangle(s.Box.X-pad,s.Box.Y-pad,8*s.Box.Width,s.Box.Width*5/2));
       s.Detail=im.Clone(crop,PixelFormat.Format24bppRgb);
       items.Add(s);previous=signature;report(i+1);break;
      }
      last=s;lastSlot=slot;lastSig=signature;
     }
    }
    if(items.Count!=i+1)throw new Exception("第 "+(i+1)+" 颗："+reason);
   }
   return items;
  }catch{foreach(var s in items)s.Detail.Dispose();throw;}
 }
}

using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
class Shot {
 public string File; public int Icon,Neg; public double Score,Gap;
 public int Size {get{return Icon%3+1;}}
 public static string Name(int i){return "红蓝黄绿"[i/9]+" · "+"晶球卵"[i/3%3]+" · "+"小中大"[i%3];}
 public override string ToString(){return Path.GetFileName(File)+" "+Name(Icon)+" -"+Neg+" "+Score.ToString("F3")+" "+Gap.ToString("F3");}
 static double[][] feat=Features();
 static double[][] Features(){
   var res=new double[36][];
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("icons")){
    for(int i=0;i<36;i++){
     var f=res[i]=new double[432]; for(int p=0;p<f.Length;p++)f[p]=s.ReadByte()-12;
     double norm=Math.Sqrt(f.Sum(x=>x*x));for(int p=0;p<f.Length;p++)f[p]/=norm;
    }
   }return res;
 }
 public static Shot Read(string path){
   int w=960,h;
   byte[] b;
   using(var im=Image.FromFile(path)){
    h=(int)Math.Round(im.Height*(double)w/im.Width);
    if(h<220||h>1100)throw new Exception("请使用横向截图");
    using(var sm=new Bitmap(w,h,PixelFormat.Format24bppRgb)){
      using(var g=Graphics.FromImage(sm)){
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
        g.DrawImage(im,0,0,w,h);
      }
      var bits=sm.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
      b=new byte[bits.Stride*h];Marshal.Copy(bits.Scan0,b,0,b.Length);sm.UnlockBits(bits);
    }
   }
   var scores=new double[36];int bx=0,by=0,bs=0;
   double best=0;var sample=new int[432];
   Action<int,int,int> probe=(x,y,sz)=>{
     if(x<0||y<0||x+sz>=w||y+sz>=h)return;
     int n=0,pow=0;
     for(int j=0;j<12;j++)for(int i=0;i<12;i++){
       int off=3*((y+(2*j+1)*sz/24)*w+x+(2*i+1)*sz/24);
       for(int k=2;k>=0;k--){
         int v=((int)b[off+k]+b[off+k+3]+b[off+k+3*w]+b[off+k+3*w+3])/4-12;
         sample[n++]=v;pow+=v*v;
       }
     }
     if(pow<40000)return;
     double norm=Math.Sqrt(pow);
     for(int t=0;t<36;t++){
       double dot=0;var a=feat[t];
       for(int k=0;k<432;k++)dot+=sample[k]*a[k];
       dot/=norm;
       if(dot>scores[t])scores[t]=dot;
       if(dot>best){best=dot;bx=x;by=y;bs=sz;}
     }
   };
   int side=Math.Min(96,(int)(h*.18)),left=480-(int)(side*3.72);
   for(int sz=side-6;sz<=side+6;sz+=6)
    for(int x=left-32;x<=left+32;x+=5)
     for(int y=h/2-27;y<=h/2+27;y+=5)probe(x,y,sz);
   int xx=bx,yy=by,ss=bs;
   if(ss<30)throw new Exception("找不到详情图标");
   for(int sz=ss-4;sz<=ss+4;sz+=2)
    for(int x=xx-3;x<=xx+3;x+=2)for(int y=yy-3;y<=yy+3;y+=2)probe(x,y,sz);
   int icon=Array.IndexOf(scores,best);
   int last=-100,count=0;
   for(int y=by+bs/2;y<Math.Min(h,by+(int)(bs*2.43));y++){
     int blue=0;
     for(int x=bx+(int)(bs*1.40);x<Math.Min(w,bx+bs*4);x++){
       int p=3*(y*w+x);
       if(b[p]>74&&b[p]-b[p+2]>39&&b[p+1]-b[p+2]>21)blue++;
     }
     if(blue>=8){if(y-last>bs*.22)count++;last=y;}
   }
   return new Shot{File=path,Icon=icon,Neg=count,Score=best,Gap=best-scores.OrderByDescending(v=>v).ElementAt(1)};
 }
 public static void Write(IEnumerable<Shot> shots,string file){
   int[][] cut={new[]{0,838861,5033165,8388608},new[]{0,4194304,8388608},
    new[]{0,2516583,6710887,8388608},new[]{0,3355444,5872026,7549747,8388608}};
   var lines=new List<string>();
   foreach(var s in shots){
     int n=s.Size,k=s.Neg;
     if(k<0||k>n)throw new Exception("负面数超出槽位数，请核对："+s.File);
     int colorShape=s.Icon/9*3+s.Icon/3%3;
     lines.Add(cut[0][n-1]+" "+cut[0][n]);
     lines.Add(cut[n][k]+" "+cut[n][k+1]);
     lines.Add(((colorShape*8388608+11)/12)+" "+(((colorShape+1)*8388608+11)/12));
     for(int i=0;i<n+k;i++) lines.Add("0 8388608");
   }
   while(lines.Last()=="0 8388608")lines.RemoveAt(lines.Count-1);
   System.IO.File.WriteAllLines(file,lines);
 }
}

// Run on ten ordered full frames with the default 16:9 game layout.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
class TestImages{
 static int Main(string[] files){
  if(files.Length!=10)return 2;
  int errors=0;
  var full=new Shot[10];
  var mix=new Shot[10];
  for(int i=0;i<10;i++){
   using(var im=new Bitmap(files[i])){
    int w=im.Width,h=im.Height;
    var rects=new[]{
     new Rectangle(0,0,w,h),new Rectangle(0,h*44/100,w,h*56/100),
     new Rectangle(w/9,h*46/100,w*7/10,h*45/100),
     new Rectangle(w/10,h*45/100,w*46/100,h*48/100),
     new Rectangle(w/15,h*38/100,w*67/100,h*59/100)};
    for(int j=0;j<rects.Length;j++){
     using(var region=im.Clone(rects[j],PixelFormat.Format24bppRgb))
     using(var resized=new Bitmap(region,Math.Max(1,region.Width*2/3),Math.Max(1,region.Height*2/3))){
      foreach(var frame in new[]{region,resized}){
       try{
        Shot s=Shot.Measure(frame,files[i]);
        if(j==0&&frame==region){full[i]=s;Console.WriteLine("{0}: {1} {2} {3}",i,s.Icon,s.Neg,s.Located);}
        if(j==i%5&&frame==(i%2==0?region:resized))mix[i]=s;
        if(!s.Located||full[i]==null||full[i].Icon!=s.Icon||full[i].Neg!=s.Neg){
          Console.WriteLine("FAIL {0} crop {1} width {2} => {3} {4} {5}",i,j,frame.Width,s.Icon,s.Neg,s.Located);
          errors++;
        }
       }catch(Exception e){Console.WriteLine("FAIL {0} {1} {2}",i,j,e.Message);errors++;}
      }
     }
    }
   }
  }
  Console.WriteLine("100 cases: {0} errors",errors);
  if(errors==0){
   string a=Path.GetTempFileName(),b=Path.GetTempFileName();
   try{
    Shot.Write(full,a);Shot.Write(mix,b);
    if(File.ReadAllText(a)!=File.ReadAllText(b))return 3;
    Console.WriteLine("Mixed batch matches full batch.");
   }finally{File.Delete(a);File.Delete(b);}
  }
  using(var blank=new Bitmap(1200,520)){
   try{Shot.Measure(blank,"blank");return 4;}catch(Exception){Console.WriteLine("Blank rejected.");}
  }
  return errors==0?0:1;
 }
}

using System;
using System.IO;
using System.Drawing;
class Replay {
 static int Main(string[] files){
  if(files.Length!=10)return 2;
  foreach(int mode in new[]{0,1,2,3,4}){
   int index=mode==2?1:0,moves=0,ticks=0;
   try{
    var items=Capture.Collect(()=>{
     if(mode==4&&index==3)throw new OperationCanceledException();
     int k=(mode==1&&index>0&&ticks++==0)?index-1:index;
     if(mode==3){using(var im=new Bitmap(files[k]))return new Bitmap(im,im.Width/2,im.Height/2);}
     return new Bitmap(files[k]);
    },()=>{moves++;ticks=0;if(mode!=1||moves!=4)index++;},ms=>{},n=>Console.Write(n+" "));
    Console.WriteLine("moves="+moves);
    if(moves!=9||items.Count!=10||(mode!=0&&mode!=3))return 3;
    var a=Path.GetTempFileName();var b=Path.GetTempFileName();
    try{
      Shot.Write(items,a);Shot.Write(Array.ConvertAll(files,Shot.Read),b);
      if(File.ReadAllText(a)!=File.ReadAllText(b))return 4;
    }finally{File.Delete(a);File.Delete(b);foreach(var s in items)s.Detail.Dispose();}
   }catch(Exception e){
    Console.WriteLine("mode="+mode+" moves="+moves+" "+e.Message);
    if(!(mode==1&&moves==4||mode==2&&moves==0||mode==4&&moves==3&&e is OperationCanceledException))return 5;
   }
  }
  Console.WriteLine("PASS");return 0;
 }
}

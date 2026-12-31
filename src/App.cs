using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Reflection;
using System.Runtime.InteropServices;
[assembly:AssemblyVersion("1.3.1.0")]
[assembly:AssemblyFileVersion("1.3.1.0")]

class Jar : Form {
    static Color ink=Color.FromArgb(24,41,59),teal=Color.FromArgb(0,109,106);
    List<Shot> shots=new List<Shot>();
    ListView list=new ListView();
    PictureBox preview=new PictureBox();
    ComboBox icon=new ComboBox(),neg=new ComboBox(),window=new ComboBox();
    Label status,info,gpu;
    bool gpuReady;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    const int HotId=3107;
    Timer watch=new Timer{Interval=220};
    bool registered,autoRun;
    Label hint;
    System.Threading.CancellationTokenSource capture;
    void Watch(){
        bool game=global::Capture.Game()!=IntPtr.Zero;
        if(game&&!registered)registered=RegisterHotKey(Handle,HotId,0x4000,(uint)Keys.F7);
        if(!game&&registered){UnregisterHotKey(Handle,HotId);registered=false;}
        if(!game&&capture!=null)capture.Cancel();
        hint.Text=game&&!registered?"F7 已被其他程序占用，请释放快捷键或手动导入截图。":
            "F7  游戏前台：十连选中第一颗后按一次，自动截图并搜索；再按停止。也可拖入十张截图。";
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&m.WParam.ToInt32()==HotId){
            if(capture!=null||autoRun){Stop();return;}
            var h=global::Capture.Game();
            if(!busy&&h!=IntPtr.Zero&&Enabled)Auto(h);
            return;
        }
        base.WndProc(ref m);
    }
    void ClearShots(){
        list.Items.Clear();
        if(preview.Image!=null){preview.Image.Dispose();preview.Image=null;}
        foreach(var s in shots)if(s.Detail!=null)s.Detail.Dispose();
        shots.Clear();
    }
    void Fill(List<Shot> data){
        ClearShots();shots=data;
        for(int i=0;i<10;i++){list.Items.Add(new ListViewItem(new[]{"","","",""}));RefreshRow(i);}
        list.Items[0].Selected=true;
    }
    async void Auto(IntPtr h){
        if(!gpuReady){status.Text="请先确认显卡可用。";System.Media.SystemSounds.Exclamation.Play();return;}
        busy=true;InvalidateSeed();
        var cts=capture=new System.Threading.CancellationTokenSource();
        Enable();status.Text="正在确认第一颗，保持游戏在前台，不要操作方向键。";
        bool ready=false;
        try{
            var report=new Progress<int>(n=>{
                if(capture!=cts||IsDisposed)return;
                status.Text="已确认 "+n+"/10 颗  ·  保持游戏前台  ·  F7 停止";
                progress.Value=n*100;
            });
            var data=await Task.Run(()=>global::Capture.Start(h,cts.Token,n=>((IProgress<int>)report).Report(n)));
            if(cts.IsCancellationRequested||IsDisposed){
                foreach(var item in data)item.Detail.Dispose();
                throw new OperationCanceledException();
            }
            Fill(data);ready=true;
        }catch(OperationCanceledException){status.Text="已停止。请手动回到第一颗，再按 F7。";}
        catch(Exception e){status.Text="已停止："+e.Message;System.Media.SystemSounds.Exclamation.Play();}
        finally{capture=null;cts.Dispose();busy=false;if(!IsDisposed)Enable();}
        if(ready){autoRun=true;Run();}
    }
    TextBox seed=new TextBox();
    Button add,start,cancel,copy,up,down;
    ProgressBar progress=new ProgressBar();
    Process worker;
    bool busy,stopped,selecting;
    string[] paths;
    string dir=AppDomain.CurrentDomain.BaseDirectory;
    int Selected {get{return list.SelectedIndices.Count>0?list.SelectedIndices[0]:-1;}}
    T Put<T>(T ctrl,int x,int y,int w,int h) where T:Control{
        ctrl.SetBounds(x,y,w,h);Controls.Add(ctrl);return ctrl;
    }
    Label Txt(string s,int x,int y,int w,int h,float size=10,bool bold=false){
        var l=Put(new Label(),x,y,w,h);l.Text=s;l.TextAlign=ContentAlignment.MiddleLeft;l.Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular);return l;
    }
    Button Btn(string s,int x,int y,int w,Action action,bool accent=false){
        var b=Put(new Button(),x,y,w,36); b.Text=s;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=accent?teal:Color.FromArgb(222,231,237);b.ForeColor=accent?Color.White:ink;
        b.Click+=(o,e)=>action();return b;
    }
    void Combo(ComboBox b,int x,int y,int w,string[] a){
        Put(b,x,y,w,32);b.DropDownStyle=ComboBoxStyle.DropDownList;b.Items.AddRange(a);
        b.SelectedIndex=0;
    }
    public Jar(){
        Text="小壶识种  |  JarSeed 1.3.1 预览版"; BackColor=Color.FromArgb(246,249,250);ForeColor=ink;
        Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(1000,696);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        StartPosition=FormStartPosition.CenterScreen; AllowDrop=true;
        Txt("小壶识种",24,14,220,44,20,true);
        Txt("暗淡情景原石  /  新池十连",206,19,233,40,11).ForeColor=teal;
        gpu=Txt("正在检测 NVIDIA 显卡…",442,19,357,40,9,true);
        gpu.ForeColor=teal;
        Shown+=(o,e)=>DetectGpu();
        add=Btn("选择十张截图",810,20,166,Pick,true);
        hint=Txt("F7  游戏前台：十连选中第一颗后按一次，自动截图并搜索；再按停止。也可拖入十张截图。",26,62,950,32);
        watch.Tick+=(o,e)=>Watch();Shown+=(o,e)=>watch.Start();
        Put(list,26,109,438,351);list.View=View.Details;list.FullRowSelect=true;list.HideSelection=false;
        list.MultiSelect=false;list.HeaderStyle=ColumnHeaderStyle.Nonclickable;list.BorderStyle=BorderStyle.FixedSingle;
        list.SmallImageList=new ImageList{ImageSize=new Size(1,29)};
        list.Columns.Add("#",44);list.Columns.Add("文件名",155);list.Columns.Add("颜色 · 形状 · 大小",153);list.Columns.Add("负面",72);
        list.SelectedIndexChanged+=(o,e)=>ShowSelected();
        Put(preview,483,109,493,280);preview.SizeMode=PictureBoxSizeMode.Zoom;preview.BackColor=ink;
        preview.Cursor=Cursors.Hand; preview.Click+=(o,e)=>Zoom();
        info=Txt("点选左侧行核对，点击预览可放大",484,392,490,30);
        Combo(icon,484,430,232,Enumerable.Range(0,36).Select(Shot.Name).ToArray());
        Combo(neg,732,430,138,new[]{"0 条负面","1 条负面","2 条负面","3 条负面"});
        icon.SelectedIndexChanged+=(o,e)=>UpdateShot();neg.SelectedIndexChanged+=(o,e)=>UpdateShot();
        up=Btn("上移",26,470,85,()=>MoveShot(-1));down=Btn("下移",119,470,85,()=>MoveShot(1));
        Txt("橙色行请重点核对",217,470,244,36).ForeColor=Color.DarkOrange;
        Txt("形状：晶＝晶簇，球＝旋涡，卵＝枝叶包裹。",483,470,495,36);
        Txt("游标范围",26,525,90,36,10,true);
        Combo(window,120,529,171,new[]{"前 4096（推荐）","前 8192","前 16384","前 32768"});
        start=Btn("开始 GPU 搜索",306,524,160,()=>Run(),true);
        cancel=Btn("停止",477,524,80,Stop);
        Put(progress,26,578,950,10);progress.Maximum=1000;
        Txt("进程种子",590,523,85,38,10,true);
        Put(seed,676,525,177,33);seed.ReadOnly=true;seed.Font=new Font("Consolas",15,FontStyle.Bold);
        seed.BackColor=Color.White;
        copy=Btn("复制",865,524,111,CopySeed,true);
        status=Txt("等待截图  ·  自动模式只在游戏前台采集，截图仅保留在内存。",26,602,950,40,11,true);
        status.ForeColor=teal;
        Txt("种子仅对应本次游戏进程。复制到 Omnitreign 后，请按原流程重新校准游标。",26,644,950,30);
        DragEnter+=(o,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
        DragDrop+=(o,e)=>Import((string[])e.Data.GetData(DataFormats.FileDrop));
        FormClosing+=(o,e)=>{watch.Stop();if(registered)UnregisterHotKey(Handle,HotId);Stop();};
        Enable();
    }
    void Enable(){
        add.Enabled=window.Enabled=!busy;
        start.Enabled=gpuReady&&!busy&&shots.Count==10;cancel.Enabled=worker!=null||capture!=null;
        up.Enabled=down.Enabled=icon.Enabled=neg.Enabled=!busy&&Selected>=0;
        copy.Enabled=!busy&&seed.Text.Length>0;
    }
    string GpuError(string err){
        if(err.Contains("no supported GPU"))return "未找到兼容显卡，需要 GeForce RTX 30、40 或 50 系列。";
        if(err.Contains("driver")||err.Contains("no CUDA"))return "未检测到可用 CUDA 设备，请检查 NVIDIA 驱动并更新至兼容 CUDA 13 的版本。";
        return "GPU 检测失败："+err.Trim();
    }
    async void DetectGpu(){
        try{
            string file=Path.Combine(dir,"JarGPU.exe");
            if(!File.Exists(file))throw new Exception("缺少 JarGPU.exe，请完整解压新版压缩包。");
            using(var p=Process.Start(new ProcessStartInfo(file,"--probe"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true})){
                var output=p.StandardOutput.ReadToEndAsync();
                var errors=p.StandardError.ReadToEndAsync();
                if(!await Task.Run(()=>p.WaitForExit(20000))){
                    p.Kill();throw new Exception("显卡检测超时，请检查 NVIDIA 驱动。");
                }
                string text=await output,err=await errors;
                if(p.ExitCode!=0&&err.Length>0)throw new Exception(GpuError(err));
                var m=Regex.Match(text.Trim(),@"^device=\d+ sm=(\d+) batch=(\d+) name=(.+)$");
                if(!m.Success)throw new Exception("计算组件版本不符，请同时更新两个 EXE。");
                gpu.Text=m.Groups[3].Value+"  ·  sm_"+m.Groups[1].Value+"  ·  批次 "+m.Groups[2].Value;
                gpuReady=true;
            }
        }catch(Exception e){
            gpu.ForeColor=Color.Firebrick;gpu.Text=e.Message;gpuReady=false;
        }
        if(!IsDisposed)Enable();
    }
    void Pick(){
        using(var d=new OpenFileDialog{Multiselect=true,Filter="截图|*.png;*.jpg;*.jpeg;*.bmp"}){
            if(d.ShowDialog()==DialogResult.OK)Import(d.FileNames);
        }
    }
    void InvalidateSeed(){seed.Clear();copy.Enabled=false;progress.Value=0;}
    async void Import(string[] files){
        if(busy)return;
        if(files==null||files.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=10||files.Length!=10){
            MessageBox.Show("请一次选中十张不同的截图。");return;
        }
        busy=true;InvalidateSeed();Enable();status.Text="正在识别十张截图…";
        try{
            paths=files.OrderBy(f=>Regex.Replace(Path.GetFileName(f),@"\d+",m=>m.Value.PadLeft(16,'0')),StringComparer.OrdinalIgnoreCase).ToArray();
            var data=await Task.Run(()=>paths.Select(Shot.Read).ToList());
            Fill(data);
            status.Text="自动定位 "+shots.Count(s=>s.Located)+"/10  ·  请核对顺序和负面数。换行的蓝字仍只算一条。";
        }catch(Exception ex){ClearShots();info.Text="请重新选择十张截图";status.Text="识别失败："+ex.Message;}
        finally{busy=false;Enable();}
    }
    void RefreshRow(int i){
        var s=shots[i];var r=list.Items[i];r.Text=(i+1).ToString("00");
        string name=Path.GetFileNameWithoutExtension(s.File);
        r.SubItems[1].Text=name.Length>15?"…"+name.Substring(name.Length-13):name;
        r.SubItems[2].Text=Shot.Name(s.Icon);r.SubItems[3].Text=s.Neg.ToString();
        r.BackColor=!s.Located||s.Neg>s.Size||s.Score<.79||s.Gap<.006?Color.FromArgb(255,225,182):Color.White;
    }
    void ShowSelected(){
        int i=Selected;Enable();if(i<0||i>=shots.Count)return;
        var s=shots[i];selecting=true;
        icon.SelectedIndex=s.Icon;neg.SelectedIndex=s.Neg>3?-1:s.Neg;selecting=false;
        if(preview.Image!=null){preview.Image.Dispose();preview.Image=null;}
        try{if(s.Detail!=null)preview.Image=new Bitmap(s.Detail);else using(var im=Image.FromFile(s.File))preview.Image=new Bitmap(im);}
        catch{info.Text="无法预览，源文件可能已移动。";return;}
        info.Text="第 "+(i+1)+" 颗  ·  "+(s.Located?"自动定位":"全屏回退，请核对")+"  ·  相似度 "+s.Score.ToString("P0")+"  ·  点击放大";
    }
    void Zoom(){
        if(preview.Image==null)return;
        using(var f=new Form{Text="点击图片关闭",WindowState=FormWindowState.Maximized,BackColor=ink}){
            var p=new PictureBox{Image=preview.Image,Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
            p.Click+=(o,e)=>f.Close();f.Controls.Add(p);f.ShowDialog(this);
        }
    }
    void UpdateShot(){
        int i=Selected;if(selecting||busy||i<0)return;
        shots[i].Icon=icon.SelectedIndex;shots[i].Neg=neg.SelectedIndex;
        InvalidateSeed();RefreshRow(i);status.Text="已修改第 "+(i+1)+" 颗，请重新搜索。";
    }
    void MoveShot(int delta){
        int i=Selected,j=i+delta;if(i<0||j<0||j>=shots.Count)return;
        var item=shots[i];shots[i]=shots[j];shots[j]=item;RefreshRow(i);RefreshRow(j);
        list.Items[j].Selected=true;list.Items[j].EnsureVisible();InvalidateSeed();status.Text="已调整顺序，请重新搜索。";
    }
    void Stop(){stopped=true;if(capture!=null)capture.Cancel();try{if(worker!=null&&!worker.HasExited)worker.Kill();}catch{}}
    void CopySeed(){
        try{Clipboard.SetText(seed.Text);status.Text="已复制种子 "+seed.Text+"，请在 Omnitreign 中校准游标。";}
        catch{seed.SelectAll();seed.Focus();status.Text="剪贴板忙，请按 Ctrl+C。";}
    }
    async void Run(){
        if(busy||shots.Count!=10)return;
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".txt");
        int range=4096<<window.SelectedIndex;
        busy=true;stopped=false;InvalidateSeed();Enable();
        try{
            Shot.Write(shots,path);
            var psi=new ProcessStartInfo(Path.Combine(dir,"JarGPU.exe"),"\""+path+"\" 0 4294967296 "+range+" auto"){
                CreateNoWindow=true,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
            var clock=Stopwatch.StartNew();
            worker=Process.Start(psi);Enable();status.Text="正在初始化 GPU…";
            var errors=worker.StandardError.ReadToEndAsync();
            string line,found="";int hits=-1;
            while((line=await worker.StandardOutput.ReadLineAsync())!=null){
                if(line.StartsWith("progress ")){
                    int n=int.Parse(line.Split(' ')[1]);progress.Value=n;
                    status.Text=String.Format("GPU 搜索  {0:F1}%    ·    已用 {1:F0} 秒    ·    预计剩余 {2:F0} 秒",n/10.0,clock.Elapsed.TotalSeconds,clock.Elapsed.TotalSeconds*(1000-n)/Math.Max(1,n));
                }
                var m=Regex.Match(line,@"hits=(\d+)");if(m.Success)hits=int.Parse(m.Groups[1].Value);
                m=Regex.Match(line,@"^seed=(\d+) ");if(m.Success)found=m.Groups[1].Value;
            }
            worker.WaitForExit();var err=await errors;
            if(stopped){status.Text="已停止搜索。";return;}
            if(worker.ExitCode!=0||hits<0)throw new Exception("GPU 错误："+err);
            progress.Value=1000;
            if(hits==1&&found!=""){
                seed.Text=found;status.Text="找到唯一匹配  ·  "+clock.Elapsed.TotalSeconds.ToString("F1")+" 秒  ·  点击复制后重新校准。";
            }else status.Text=hits==0?"未命中，请核对截图顺序、形状和负面数，再扩大游标范围。":"有 "+hits+" 个候选，无法唯一确认。请核对输入。";
        }catch(Exception ex){status.Text=ex.Message;}
        finally{if(worker!=null)worker.Dispose();worker=null;busy=false;autoRun=false;Enable();try{File.Delete(path);}catch{}}
    }
    [STAThread]static void Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        var form=new Jar();if(args.Length>0)form.Shown+=(s,e)=>form.Import(args);
        Application.Run(form);
    }
}

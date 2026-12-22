using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading.Tasks;

class Cleaner : Form {
 static string Clean(string file){
  string dir=Path.Combine(Path.GetDirectoryName(file),"Cleaned");
  string dst=Path.Combine(dir,Path.GetFileName(file));
  if(File.Exists(dst)) return "跳过已有副本";
  byte[] header=new byte[12];
  byte[] b;
  string kind;
  using(var stream=File.OpenRead(file)){
   if(stream.Read(header,0,12)!=12 || (kind=Parser.Detect(header))==null)return "未识别，跳过";
   if(stream.Length>536870912)throw new InvalidDataException("超过 512 MiB");
   stream.Position=0;
   b=new BinaryReader(stream).ReadBytes((int)stream.Length);
   if(b.Length!=stream.Length)throw new IOException("读取不完整");
  }
  byte[] result=new Parser(b).Strip(kind);
  if(Parser.Detect(result)!=kind)throw new InvalidDataException("格式不匹配");
  Directory.CreateDirectory(dir);
  string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
  try{
   using(var s=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)) s.Write(result,0,result.Length);
   File.Move(tmp,dst);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
  return "已处理 "+kind;
 }
 static int Batch(string[] paths,Action<string> log){
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  int ok=0,err=0;
  foreach(string path in paths){
   try{
    string full=Path.GetFullPath(path);
    foreach(string f in Directory.Exists(full)?Directory.GetFiles(full):new[]{full}){
     if(!seen.Add(f))continue;
     try{string r=Clean(f); if(r.StartsWith("已处理"))ok++;log(r+"    "+Path.GetFileName(f));}
     catch(Exception e){err++;log("失败    "+f+"   "+e.Message);}
    }
   }catch(Exception e){err++;log("失败    "+e.Message);}
  }
  log(String.Format("共 {0} 个文件    新建 {1} 份    失败 {2}",seen.Count,ok,err));
  return err;
 }
 TextBox report=new TextBox();
 Button files=new Button(),folder=new Button();
 bool busy;
 async void Run(string[] paths){
  if(busy)return;
  busy=true;files.Enabled=folder.Enabled=false;report.Text="正在检查…";
  var lines=new List<string>();
  IProgress<int> progress=new Progress<int>(n=>report.Text="已检查 "+n+" 个文件…");
  await Task.Run(()=>Batch(paths,line=>{
   lines.Add(line);
   if(lines.Count%100==0)progress.Report(lines.Count);
  }));
  lines.Reverse();report.Lines=lines.ToArray();
  busy=false;files.Enabled=folder.Enabled=true;
 }
 void AddProfile(string title,string url,int x){
  var link=new LinkLabel{
   Text=title,AutoSize=true,Location=new Point(x,378),AccessibleDescription=url,
   LinkColor=Color.FromArgb(20,87,166),LinkBehavior=LinkBehavior.HoverUnderline
  };
  link.LinkClicked+=(sender,e)=>{
   try{
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
   }catch(Exception){
    MessageBox.Show(this,"无法启动浏览器，请手动打开 "+url,"ImageCleaner");
   }
  };
  Controls.Add(link);
 }
 Cleaner(string[] args){
  Text="ImageCleaner  |  图片元数据清理"; Font=new Font("Microsoft YaHei UI",10);
  ClientSize=new Size(590,420); StartPosition=FormStartPosition.CenterScreen;
  FormBorderStyle=FormBorderStyle.FixedSingle; MaximizeBox=false;AllowDrop=true;
  var label=new Label{Text="拖入图片或文件夹，自动识别图片格式。\r\n仅处理当前层，副本保存到原图旁的 Cleaned 文件夹。同名跳过。",AutoSize=true,Location=new Point(18,16)};
  files.Text="选择图片（可多选）";folder.Text="选择文件夹";
  files.SetBounds(20,80,190,40);folder.SetBounds(222,80,150,40);
  report.Multiline=true;report.SetBounds(20,136,550,228);report.ReadOnly=true;report.ScrollBars=ScrollBars.Vertical;report.BackColor=Color.White;
  report.Text="PNG · JPEG · GIF · WebP · TIFF · BMP · ICO · AVIF · HEIF · JP2 · JXL\r\n移除常见隐私信息，保留必要的显示数据。原图保持不变。";
  Controls.AddRange(new Control[]{label,files,folder,report});
  Controls.Add(new Label{Text="Buchile67",AutoSize=true,ForeColor=Color.DimGray,Location=new Point(18,378)});
  AddProfile("Pixiv 主页","https://www.pixiv.net/en/users/118035672",362);
  AddProfile("GitHub 主页","https://github.com/Buchile67",464);
  files.Click+=(s,e)=>{using(var d=new OpenFileDialog{Multiselect=true,Filter="所有文件|*.*"})if(d.ShowDialog()==DialogResult.OK)Run(d.FileNames);};
  folder.Click+=(s,e)=>{using(var d=new FolderBrowserDialog())if(d.ShowDialog()==DialogResult.OK)Run(new[]{d.SelectedPath});};
  DragEnter+=(s,e)=>{if(!busy&&e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
  DragDrop+=(s,e)=>Run((string[])e.Data.GetData(DataFormats.FileDrop));
  FormClosing+=(s,e)=>e.Cancel=busy;
  Shown+=(s,e)=>{if(args.Length>0)Run(args);};
 }
 [STAThread] static int Main(string[] args){
  if(args.FirstOrDefault()=="--batch"){
   Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
   if(args.Length<2)return 2;
   return Batch(args.Skip(1).ToArray(),Console.WriteLine);
  }
  Application.EnableVisualStyles();Application.Run(new Cleaner(args));return 0;
 }
}

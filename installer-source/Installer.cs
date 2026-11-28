using System;using System.IO;using System.IO.Compression;using System.Linq;using System.Text;using System.Security.Cryptography;using System.Reflection;using System.Diagnostics;using System.Drawing;using System.Threading.Tasks;using System.Windows.Forms;
public static class PatchCore{
 public const string OriginalHash="107a4796b0adf8811d7e5a6e3ea6036c86e7ccd0f36075a853453de19baca83c",PatchedHash="2b3f65589fb0aa38303badeba7326e26910bd3ad32ab4f95baa0ef98d743b98d",PayloadHash="9c30ee5fc8219c42f9e71b0a5928649ce5c67f107d72ef9851d6f4a8b90d47b5",ReleaseUrl="https://yuanxinghh.github.io/dawn-of-corruption-zh/";
 static readonly string[] OlderPatchHashes={"9774877e67e2f82c738374ce8bd90fd031b7e37086ca87ce791b2f9bd66b2200","d5d04cea7c1a758e7da96e8f2669b16af7074ecc81430b4713efd294d2a7c18e","a868ba13123246852d0007edb1c74fa4d83f015e560250569a53c13aacc7337e"};
 public const string GameName="Dawn of Corruption.exe",BackupName=".dorr-zh-original.exe";
 public static string Hash(string p){using(var f=File.OpenRead(p))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 static string HashBytes(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
 public static string Root(string path){if(String.IsNullOrWhiteSpace(path))throw new Exception("请选择游戏目录。");string root=Path.GetFullPath(path.Trim().Trim('"'));if(!File.Exists(Path.Combine(root,GameName)))throw new Exception("请选择包含 Dawn of Corruption.exe 的原版游戏目录。");return root;}
 static void CheckClosed(string target){foreach(var p in Process.GetProcessesByName("Dawn of Corruption")){try{if(String.Equals(p.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase))throw new IOException("请保存进度并退出游戏，再执行安装或恢复。");}catch(System.ComponentModel.Win32Exception){throw new IOException("无法确认游戏是否已退出，请关闭游戏后重试。");}finally{p.Dispose();}}}
 static byte[] Payload(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("PatchDelta"))using(var ms=new MemoryStream()){if(stream==null)throw new Exception("补丁资源缺失。");stream.CopyTo(ms);byte[] data=ms.ToArray();if(HashBytes(data)!=PayloadHash)throw new Exception("补丁校验失败，请重新下载。");return data;}}
 public static void Reconstruct(string original,string output,byte[] compressed){
  if(Hash(original)!=OriginalHash)throw new Exception("原版文件与已核验的 1.0.2 不符，已停止操作。");
  using(var memory=new MemoryStream(compressed))using(var gz=new GZipStream(memory,CompressionMode.Decompress))using(var reader=new BinaryReader(gz,Encoding.UTF8))using(var source=File.OpenRead(original))using(var target=new FileStream(output,FileMode.CreateNew,FileAccess.Write)){
   if(Encoding.ASCII.GetString(reader.ReadBytes(8))!="DORRZH01")throw new Exception("补丁格式不正确。");
   if(BitConverter.ToString(reader.ReadBytes(32)).Replace("-","").ToLowerInvariant()!=OriginalHash||BitConverter.ToString(reader.ReadBytes(32)).Replace("-","").ToLowerInvariant()!=PatchedHash)throw new Exception("补丁版本信息错误。");
   long size=reader.ReadInt64();uint count=reader.ReadUInt32();if(size<=0||size>128*1024*1024||count>1000000)throw new Exception("补丁尺寸无效。");
   byte[] buffer=new byte[65536];long written=0;
   for(uint i=0;i<count;i++){
    byte op=reader.ReadByte();long offset=0;if(op==0)offset=reader.ReadInt64();else if(op!=1)throw new Exception("补丁指令无效。");
    uint length=reader.ReadUInt32();if(length==0||written+length>size||op==0&&(offset<0||offset+length>source.Length))throw new Exception("补丁范围无效。");
    if(op==0)source.Position=offset;long remain=length;
    while(remain>0){int ask=(int)Math.Min(buffer.Length,remain),got=op==0?source.Read(buffer,0,ask):reader.Read(buffer,0,ask);if(got<=0)throw new EndOfStreamException("补丁不完整。");target.Write(buffer,0,got);remain-=got;}written+=length;
   }
   if(written!=size||reader.Read()!=-1)throw new Exception("补丁长度校验失败。");
  }
  if(Hash(output)!=PatchedHash)throw new Exception("生成的文件校验失败，原版未替换。");
 }
 public static void Install(string input,Action<string> report){
  string root=Root(input),game=Path.Combine(root,GameName),backup=Path.Combine(root,BackupName);CheckClosed(game);string hash=Hash(game);
  if(hash==PatchedHash){report("此目录已安装中文补丁。");return;}
  if(hash!=OriginalHash&&!(OlderPatchHashes.Contains(hash)&&File.Exists(backup)&&Hash(backup)==OriginalHash))throw new Exception("游戏 EXE 与已核验的 1.0.2 不一致，请勿对其他版本使用此补丁。");
  if(File.Exists(backup)&&Hash(backup)!=OriginalHash)throw new Exception("现有备份校验不符，已停止操作。");
  string temp=Path.Combine(root,".dorr-zh-new-"+Guid.NewGuid().ToString("N"));
  try{report("正在校验并生成中文文件……");Reconstruct(hash==OriginalHash?game:backup,temp,Payload());if(!File.Exists(backup))File.Copy(game,backup,false);if(Hash(backup)!=OriginalHash)throw new Exception("原版备份校验失败。");report("正在替换游戏文件……");File.Replace(temp,game,null);report("中文补丁已安装。请从原版入口启动游戏。");}finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static void Uninstall(string input,Action<string> report){
  string root=Root(input),game=Path.Combine(root,GameName),backup=Path.Combine(root,BackupName);CheckClosed(game);string hash=Hash(game);
  if(hash==OriginalHash){report("此目录已是原版文件。");return;}
  if(hash!=PatchedHash&&!OlderPatchHashes.Contains(hash))throw new Exception("游戏文件已被其他程序修改，停止恢复以免覆盖其他更改。");
  if(!File.Exists(backup)||Hash(backup)!=OriginalHash)throw new Exception("没有可校验的原版备份，无法自动恢复。");
  string temp=Path.Combine(root,".dorr-zh-restore-"+Guid.NewGuid().ToString("N"));try{File.Copy(backup,temp,false);if(Hash(temp)!=OriginalHash)throw new Exception("恢复文件校验失败。");File.Replace(temp,game,null);report("已恢复原版。原版备份已保留。");}finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
public sealed class InstallerForm:Form{
 TextBox folder=new TextBox();Button install=new Button(),remove=new Button(),browse=new Button();Label status=new Label();ProgressBar progress=new ProgressBar();bool busy;
 public InstallerForm(){Text="腐化黎明 · 简体中文补丁 | 多尔博士";ClientSize=new Size(700,422);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;Font=new Font("Microsoft YaHei UI",10);BackColor=Color.FromArgb(232,239,234);ForeColor=Color.FromArgb(18,35,41);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(new Label{Text="腐化黎明 · 简体中文补丁",Font=new Font(Font.FontFamily,23,FontStyle.Bold),Location=new Point(28,24),Size=new Size(650,48)});Controls.Add(new Label{Text="Steam Windows 1.0.2  ·  需本机已安装原版",Location=new Point(30,82),AutoSize=true});Controls.Add(new Label{Text="原版游戏目录",Location=new Point(30,122),AutoSize=true});
 folder.SetBounds(30,151,510,30);folder.Text=FindGame();Controls.Add(folder);browse.Text="选择目录";browse.SetBounds(551,148,115,35);browse.Click+=(s,e)=>{using(var d=new FolderBrowserDialog{Description="选择包含 Dawn of Corruption.exe 的游戏目录",SelectedPath=folder.Text})if(d.ShowDialog(this)==DialogResult.OK)folder.Text=d.SelectedPath;};Controls.Add(browse);
 install.Text="安装中文补丁";install.SetBounds(30,208,190,45);install.BackColor=Color.FromArgb(233,197,134);install.FlatStyle=FlatStyle.Flat;install.Click+=async(s,e)=>await Run(false);Controls.Add(install);remove.Text="卸载并恢复";remove.SetBounds(236,208,170,45);remove.Click+=async(s,e)=>await Run(true);Controls.Add(remove);
 progress.SetBounds(30,274,635,8);Controls.Add(progress);status.SetBounds(30,295,635,42);status.Text="安装前保存并退出游戏。仅替换游戏 EXE，不修改存档。";Controls.Add(status);
 var link=new LinkLabel{Text="发布页面",Location=new Point(30,350),Size=new Size(100,25),LinkColor=Color.FromArgb(30,90,78)};link.LinkClicked+=(s,e)=>{try{Process.Start(new ProcessStartInfo(PatchCore.ReleaseUrl){UseShellExecute=true});}catch{}};Controls.Add(link);Controls.Add(new Label{Text="反馈：drchenjunpeng@hotmail.com",Location=new Point(30,380),AutoSize=true,Font=new Font(Font.FontFamily,9)});
 }
 static string FindGame(){string here=AppDomain.CurrentDomain.BaseDirectory;if(File.Exists(Path.Combine(here,PatchCore.GameName)))return here;string expected=@"E:\Program Files (x86)\Steam\steamapps\common\Dawn of Corruption";return Directory.Exists(expected)?expected:"";}
 async Task Run(bool uninstall){if(String.IsNullOrWhiteSpace(folder.Text)){MessageBox.Show(this,"请先选择游戏目录。");return;}busy=true;install.Enabled=remove.Enabled=browse.Enabled=folder.Enabled=false;progress.Style=ProgressBarStyle.Marquee;string path=folder.Text;Action<string> report=s=>BeginInvoke(new Action(()=>status.Text=s));try{await Task.Run(()=>{using(var mutex=new System.Threading.Mutex(false,"Local\\DawnOfCorruptionChineseInstaller")){if(!mutex.WaitOne(0))throw new Exception("已有安装操作在运行。");try{if(uninstall)PatchCore.Uninstall(path,report);else PatchCore.Install(path,report);}finally{mutex.ReleaseMutex();}}});}catch(Exception ex){status.Text=ex.Message;MessageBox.Show(this,ex.Message,"未完成",MessageBoxButtons.OK,MessageBoxIcon.Information);}finally{busy=false;install.Enabled=remove.Enabled=browse.Enabled=folder.Enabled=true;progress.Style=ProgressBarStyle.Blocks;}}
 protected override void OnFormClosing(FormClosingEventArgs e){if(busy)e.Cancel=true;base.OnFormClosing(e);}
 [STAThread]public static void Main(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new InstallerForm());}
}

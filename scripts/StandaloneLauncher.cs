using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;

class StandaloneLauncher : Form {
  Label status=new Label(); TextBox cert=new TextBox(),key=new TextBox();
  CheckBox https=new CheckBox(); Button start=new Button(),stop=new Button(),open=new Button();
  Process child; string address,root,testOutput; bool closing;
  static string NativePath(string path){
    if(path.StartsWith(@"\\?\"))return path;
    return path.StartsWith(@"\\")?@"\\?\UNC\"+path.Substring(2):@"\\?\"+path;
  }
  static string Extract(string cacheBase=null){
    var asm=Assembly.GetExecutingAssembly();string hash;
    using(var s=asm.GetManifestResourceStream("server.zip"))using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();
    string cache=Path.GetFullPath(Path.Combine(cacheBase??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OCServer"),hash.Substring(0,16)));
    string marker=NativePath(Path.Combine(cache,"complete.txt"));
    using(var mutex=new Mutex(false,"Local\\OpenClassServerExtract")){
      try{mutex.WaitOne();}catch(AbandonedMutexException){}
      try{
        if(!File.Exists(marker)||File.ReadAllText(marker)!=hash){
          Directory.CreateDirectory(NativePath(cache));
          using(var s=asm.GetManifestResourceStream("server.zip"))using(var zip=new ZipArchive(s,ZipArchiveMode.Read)){
            foreach(var entry in zip.Entries){
              string rel=entry.FullName;int slash=rel.IndexOf('/');if(slash<0)continue;rel=rel.Substring(slash+1);if(rel.Length==0)continue;
              string target=Path.GetFullPath(Path.Combine(cache,rel));
              if(!target.StartsWith(cache+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new Exception("运行包路径无效");
              if(entry.FullName.EndsWith("/")){Directory.CreateDirectory(NativePath(target));continue;}
              Directory.CreateDirectory(NativePath(Path.GetDirectoryName(target)));
              using(var input=entry.Open())using(var output=File.Create(NativePath(target)))input.CopyTo(output);
            }
          }
          if(!File.Exists(NativePath(Path.Combine(cache,"runtime","node.exe"))))throw new Exception("运行库缺失");
          File.WriteAllText(marker,hash);
        }
      }finally{mutex.ReleaseMutex();}
    }
    return cache;
  }
  static string[] DetectServerPair(string runtimeRoot){
    var info=new ProcessStartInfo(Path.Combine(runtimeRoot,"runtime","node.exe"),
      "\""+Path.Combine(runtimeRoot,"electron","find-server-tls-pair.cjs")+"\"");
    info.WorkingDirectory=Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;
    info.StandardOutputEncoding=Encoding.UTF8;
    try{using(var process=Process.Start(info)){
      if(!process.WaitForExit(5000)){process.Kill();return null;}
      string[] paths=process.StandardOutput.ReadToEnd().Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
      return process.ExitCode==0 && paths.Length==2 ? paths : null;
    }}catch(System.ComponentModel.Win32Exception){return null;}
  }
  static Process Launch(string root,string cert,string key){
    string executable=Path.Combine(root,"runtime","node.exe");
    if(executable.Length>=240){
      // CreateProcess executable paths remain restricted on some Windows/.NET combinations.
      // Keep only the runtime in a short, content-addressed user cache; resources stay in place.
      string digest;using(var input=File.OpenRead(NativePath(executable)))using(var sha=SHA256.Create())digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").Substring(0,16);
      string runtimeDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OCServer");Directory.CreateDirectory(NativePath(runtimeDirectory));
      string shortExecutable=Path.Combine(runtimeDirectory,"node-"+digest+".exe");
      if(!File.Exists(NativePath(shortExecutable)))File.Copy(NativePath(executable),NativePath(shortExecutable));
      executable=shortExecutable;
    }
    var info=new ProcessStartInfo(executable,"\""+Path.Combine(root,"electron","standalone-server.cjs")+"\"");
    // Windows still limits the child working-directory field even with long-path IO enabled.
    // The server resolves all resources from __dirname, so a short drive root is sufficient.
    info.WorkingDirectory=Path.GetPathRoot(root);info.UseShellExecute=false;info.CreateNoWindow=true;info.RedirectStandardOutput=true;info.RedirectStandardError=true;info.StandardOutputEncoding=Encoding.UTF8;info.StandardErrorEncoding=Encoding.UTF8;
    info.EnvironmentVariables["OPENCLASS_SERVER_ENV_FILE"]=Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),".env");
    info.EnvironmentVariables.Remove("OPENCLASS_CLASSROOM_TLS_CERT");info.EnvironmentVariables.Remove("OPENCLASS_CLASSROOM_TLS_KEY");
    if(cert!=null){info.EnvironmentVariables["OPENCLASS_CLASSROOM_TLS_CERT"]=cert;info.EnvironmentVariables["OPENCLASS_CLASSROOM_TLS_KEY"]=key;}
    return Process.Start(info);
  }
  StandaloneLauncher(string testOutput=null){
    this.testOutput=testOutput;
    Text="OpenClass 独立课堂服务器";Size=new Size(640,340);MinimumSize=Size;StartPosition=FormStartPosition.CenterScreen;Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.Dpi;
    var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=3,RowCount=6};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,90));Controls.Add(layout);
    var intro=new Label{Text="无需打开 OpenClass。连接码和学生分组在浏览器管理页中操作。",AutoSize=true};layout.Controls.Add(intro,0,0);layout.SetColumnSpan(intro,3);
    https.Text="使用 HTTPS";https.AutoSize=true;layout.Controls.Add(https,0,1);layout.SetColumnSpan(https,3);
    AddFile(layout,"服务器证书",cert,2);AddFile(layout,"服务器私钥",key,3);
    var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};start.Text="启动 / 重启";stop.Text="停止服务";open.Text="打开管理页";foreach(var b in new[]{start,stop,open}){b.AutoSize=true;buttons.Controls.Add(b);}layout.Controls.Add(buttons,0,4);layout.SetColumnSpan(buttons,3);
    status.Dock=DockStyle.Fill;status.Text="正在准备运行资源，首次启动需要解压，请稍候…";layout.Controls.Add(status,0,5);layout.SetColumnSpan(status,3);
    start.Click+=(s,e)=>StartServer();stop.Click+=(s,e)=>StopServer();open.Click+=(s,e)=>OpenPage();
    FormClosing+=(s,e)=>{closing=true;StopServer();};Shown+=(s,e)=>{var worker=new System.ComponentModel.BackgroundWorker();string[] detected=null;worker.DoWork+=(a,b)=>{var extracted=Extract();detected=DetectServerPair(extracted);b.Result=extracted;};worker.RunWorkerCompleted+=(a,b)=>{if(b.Error!=null){status.Text="准备失败："+b.Error.Message;return;}root=(string)b.Result;if(detected!=null&&cert.Text.Length==0&&key.Text.Length==0){cert.Text=detected[0];key.Text=detected[1];}StartServer();};worker.RunWorkerAsync();};
    start.Enabled=false;stop.Enabled=false;open.Enabled=false;
  }
  void AddFile(TableLayoutPanel p,string title,TextBox input,int row){p.Controls.Add(new Label{Text=title,AutoSize=true},0,row);input.Dock=DockStyle.Fill;p.Controls.Add(input,1,row);var button=new Button{Text="选择…",AutoSize=true};p.Controls.Add(button,2,row);button.Click+=(s,e)=>{using(var picker=new OpenFileDialog{Filter="PEM 文件|*.pem;*.crt;*.key|所有文件|*.*"})if(picker.ShowDialog(this)==DialogResult.OK)input.Text=picker.FileName;};}
  void StartServer(){
    if(root==null)return;
    if(https.Checked&&(!File.Exists(cert.Text)||!File.Exists(key.Text))){MessageBox.Show(this,"请选择匹配服务器地址的证书及私钥。CA根证书不能代替服务器证书。");return;}
    StopServer();
    try{
      child=Launch(root,https.Checked?cert.Text:null,https.Checked?key.Text:null);var current=child;
      current.OutputDataReceived+=(s,e)=>{if(e.Data==null||closing)return;var m=Regex.Match(e.Data,@"http://127\.0\.0\.1:\d+/#\w+");if(m.Success)BeginInvoke((Action)(()=>{if(child!=current)return;address=m.Value;open.Enabled=true;status.Text="服务已启动（"+(https.Checked?"HTTPS":"HTTP")+"）。请在导出HTML中粘贴教师连接码并开启课堂。";if(testOutput==null)OpenPage();else{using(var bitmap=new Bitmap(Width,Height)){DrawToBitmap(bitmap,new Rectangle(0,0,Width,Height));bitmap.Save(testOutput+".png");}var pid=current.Id;stop.PerformClick();bool alive=false;try{alive=!Process.GetProcessById(pid).HasExited;}catch(ArgumentException){}File.WriteAllText(testOutput,alive?"FAIL: server remains running":"PASS: window start and stop completed");Close();}}));};
      current.ErrorDataReceived+=(s,e)=>{if(e.Data!=null&&!closing)BeginInvoke((Action)(()=>status.Text="服务提示："+e.Data));};
      current.EnableRaisingEvents=true;current.Exited+=(s,e)=>{if(!closing)BeginInvoke((Action)(()=>{if(child==current){open.Enabled=false;stop.Enabled=false;status.Text="服务已退出，请检查证书或重新启动。";}}));};
      current.BeginOutputReadLine();current.BeginErrorReadLine();start.Enabled=true;stop.Enabled=true;status.Text="正在启动服务…";
    }catch(Exception e){status.Text="启动失败："+e.Message;start.Enabled=true;}
  }
  void OpenPage(){if(address!=null)try{Process.Start(new ProcessStartInfo(address){UseShellExecute=true});}catch(Exception e){status.Text="无法打开浏览器："+e.Message;}}
  static void Shutdown(Process old,string url){if(old==null)return;try{if(!old.HasExited){if(url!=null)try{var u=new Uri(url);var req=(System.Net.HttpWebRequest)System.Net.WebRequest.Create(u.GetLeftPart(UriPartial.Authority)+"/admin");req.Method="POST";req.ContentType="application/json";req.Headers["Authorization"]="Bearer "+u.Fragment.Substring(1);req.Timeout=2000;byte[] bytes=Encoding.UTF8.GetBytes("{\"kind\":\"shutdown\"}");req.ContentLength=bytes.Length;using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);using(var response=req.GetResponse()){} }catch{}if(!old.WaitForExit(5000)){old.Kill();old.WaitForExit(5000);}}}catch{}old.Dispose();}
  void StopServer(){var old=child;var url=address;child=null;address=null;open.Enabled=false;stop.Enabled=false;Shutdown(old,url);if(!closing)status.Text="服务已停止。学生连接及本次课堂记录已结束。";}
  [STAThread] static int Main(string[] args){
    AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);
    AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
    if((args.Length==2||args.Length==3)&&args[0]=="--self-test"){
      Process p=null;string url=null;try{string root=Extract(args.Length==3?args[2]:null);p=Launch(root,null,null);var until=DateTime.UtcNow.AddSeconds(20);while(DateTime.UtcNow<until){string line=p.StandardOutput.ReadLine();if(line==null)break;var m=Regex.Match(line,@"http://127\.0\.0\.1:\d+/#\w+");if(m.Success){url=m.Value;break;}}if(url==null)throw new Exception("Server did not start");using(var web=new System.Net.WebClient()){string html=web.DownloadString(url.Split('#')[0]);if(!html.Contains("standalone-admin.js"))throw new Exception("Management page failed");}File.WriteAllText(args[1],"PASS\n"+root);return 0;}catch(Exception e){File.WriteAllText(args[1],"FAIL\n"+e.Message);return 1;}finally{Shutdown(p,url);}}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new StandaloneLauncher(args.Length==2&&args[0]=="--ui-test"?args[1]:null));return 0;
  }
}

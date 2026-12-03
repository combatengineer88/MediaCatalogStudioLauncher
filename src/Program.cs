using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace SuiteLauncher;
public class Program {
 [STAThread] public static void Main(){new Application().Run(new Hub());}
}
public record Studio(string Name,string Repo,string Exe,string Description,string Accent);
public class Hub:Window {
 static readonly Studio[] Apps=[
 new("Video Catalog Studio","MediaCatalogStudio","MediaCatalogStudio.exe","Movies, television, franchises and missing media","#4263EB"),
 new("Photo Catalog Studio","PhotoCatalogStudio","PhotoCatalogStudio.exe","Pictures, graphics, albums and duplicates","#0D9488"),
 new("Music Catalog Studio","MusicCatalogStudio","MusicCatalogStudio.exe","Artists, albums, tracks and audio metadata","#8754D9"),
 new("Launcher","MediaCatalogStudioLauncher","MediaCatalogStudioLauncher.exe","Suite management and launcher updates","#4263EB")];
 static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MediaCatalogStudioLauncher");
 static readonly string Config=Path.Combine(Data,"paths.json");
 readonly Dictionary<string,string> paths=new(StringComparer.OrdinalIgnoreCase);
 readonly Dictionary<string,TextBlock> labels=new();
 readonly Dictionary<string,Button> updates=new();
 readonly Dictionary<string,(string Url,string Digest,string Tag)> offers=new();
 readonly StackPanel cards=new();
 readonly TextBlock status=new(){Text="Ready",Foreground=Brush("#A9BBD5"),Margin=new(15)};
 readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(20)};
 bool busy;
 static SolidColorBrush Brush(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
 public Hub(){
 Title="Media Catalog Studio Launcher v1.0.0";Width=1100;Height=720;MinWidth=780;MinHeight=500;Background=Brush("#101827");FontFamily=new("Segoe UI");Foreground=Brush("#E5EDFA");
 Directory.CreateDirectory(Data);try{if(File.Exists(Config))foreach(var kv in JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(Config))??new())paths[kv.Key]=kv.Value;}catch(Exception ex){status.Text="Settings could not be read: "+ex.Message;}
 http.DefaultRequestHeaders.UserAgent.ParseAdd("MediaCatalogStudioLauncher/1.0.0");
 var root=new DockPanel();Content=root;var head=new StackPanel{Margin=new(24,20,24,12)};
 DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);head.Children.Add(new TextBlock{Text="Media Catalog Studio",FontSize=32,FontWeight=FontWeights.Bold,Foreground=Brush("#E5EDFA")});head.Children.Add(new TextBlock{Text="MULTIMEDIA MANAGEMENT SUITE  /  v1.0.0",Foreground=Brush("#A9BBD5"),Margin=new(0,5,0,10)});
 var toolbar=new WrapPanel();head.Children.Add(toolbar);toolbar.Children.Add(Action("Check all updates", "#4263EB",async()=>await CheckAll()));toolbar.Children.Add(Action("Refresh installations","#344760",()=>{Refresh();return Task.CompletedTask;}));DockPanel.SetDock(status,Dock.Bottom);root.Children.Add(status);
 root.Children.Add(new ScrollViewer{Content=cards,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});foreach(var a in Apps)AddCard(a);Refresh();
 }
 Button Action(string title,string color,Func<Task> action){var b=new Button{Content=title,Background=Brush(color),Foreground=Brush("#FFFFFF"),Padding=new(15,9,15,9),Margin=new(4),BorderThickness=new(0)};b.Click+=async(_,_)=>{if(busy)return;try{await action();}catch(Exception ex){status.Text=ex.Message;}};return b;}
 void AddCard(Studio a){var p=new StackPanel();var border=new Border{Background=Brush("#1B2739"),CornerRadius=new(14),Padding=new(18),Margin=new(20,5,20,5),Child=p};cards.Children.Add(border);p.Children.Add(new TextBlock{Text=a.Name,FontSize=21,FontWeight=FontWeights.SemiBold,Foreground=Brush("#E5EDFA")});p.Children.Add(new TextBlock{Text=a.Description,Foreground=Brush("#A9BBD5"),Margin=new(0,4,0,5)});var l=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brush("#E5EDFA")};labels[a.Repo]=l;p.Children.Add(l);var row=new WrapPanel();p.Children.Add(row);if(a.Repo!="MediaCatalogStudioLauncher"){row.Children.Add(Action("Launch",a.Accent,()=>{var path=Find(a);if(path==null)throw new IOException("Not installed. Locate an existing executable or check for an installer.");Process.Start(new ProcessStartInfo(path){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(path)!});return Task.CompletedTask;}));row.Children.Add(Action("Locate executable","#344760",()=>{var d=new OpenFileDialog{Filter="Application executable|*.exe",FileName=a.Exe};if(d.ShowDialog()==true){if(!Path.GetFileName(d.FileName).Equals(a.Exe,StringComparison.OrdinalIgnoreCase))throw new IOException("Select "+a.Exe);paths[a.Repo]=d.FileName;File.WriteAllText(Config,JsonSerializer.Serialize(paths));Refresh();}return Task.CompletedTask;}));}
 row.Children.Add(Action("Check release","#344760",async()=>await Check(a)));var install=Action("Install / update",a.Accent,async()=>await Install(a));install.IsEnabled=false;updates[a.Repo]=install;row.Children.Add(install);}
 string? Find(Studio a){if(a.Repo=="MediaCatalogStudioLauncher")return Environment.ProcessPath; if(paths.TryGetValue(a.Repo,out var saved)&&File.Exists(saved))return saved;var local=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",a.Repo,a.Exe);if(File.Exists(local))return local;foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine}){try{using var k=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\"+a.Repo+"_is1");var dir=k?.GetValue("InstallLocation") as string;if(!string.IsNullOrWhiteSpace(dir)&&File.Exists(Path.Combine(dir,a.Exe)))return Path.Combine(dir,a.Exe);}catch{}}return null;}
 Version Installed(Studio a){var p=Find(a);if(p==null)return new(0,0,0);var f=FileVersionInfo.GetVersionInfo(p);return new Version(Math.Max(0,f.FileMajorPart),Math.Max(0,f.FileMinorPart),Math.Max(0,f.FileBuildPart));}
 void Refresh(){foreach(var a in Apps){var p=Find(a);labels[a.Repo].Text=p==null?"Not installed":$"Installed {Installed(a)} • {p}";updates[a.Repo].IsEnabled=false;}offers.Clear();}
 async Task CheckAll(){foreach(var a in Apps){try{await Check(a);}catch(Exception ex){labels[a.Repo].Text="Check failed: "+ex.Message;}}}
 async Task Check(Studio a){busy=true;updates[a.Repo].IsEnabled=false;offers.Remove(a.Repo);try{using var r=await http.GetAsync($"https://api.github.com/repos/combatengineer88/{a.Repo}/releases/latest");if(r.StatusCode==System.Net.HttpStatusCode.NotFound){labels[a.Repo].Text="No published release yet.";return;}r.EnsureSuccessStatusCode();using var j=JsonDocument.Parse(await r.Content.ReadAsStringAsync());var root=j.RootElement;var tag=root.GetProperty("tag_name").GetString()??"";if(!Version.TryParse(tag.TrimStart('v'),out var v))throw new IOException("Invalid release version");var installed=Installed(a);labels[a.Repo].Text=$"Installed: {(Find(a)==null?"not installed":installed.ToString())} • Latest: {tag}";if(v<=installed)return;foreach(var asset in root.GetProperty("assets").EnumerateArray()){if(asset.GetProperty("name").GetString()!=$"{a.Repo}_{tag.TrimStart('v')}_Setup.exe")continue;var url=asset.GetProperty("browser_download_url").GetString()??"";if(!url.StartsWith($"https://github.com/combatengineer88/{a.Repo}/releases/download/{tag}/",StringComparison.Ordinal))continue;var digest=asset.TryGetProperty("digest",out var d)&&d.ValueKind==JsonValueKind.String?d.GetString()??"":"";offers[a.Repo]=(url,digest,tag);updates[a.Repo].IsEnabled=true;break;}}finally{busy=false;}}
 async Task Install(Studio a){if(!offers.TryGetValue(a.Repo,out var offer))return;if(MessageBox.Show($"Install {a.Name} {offer.Tag}? Close that application first. The installer will open for confirmation.","Install",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;busy=true;try{var dir=Path.Combine(Path.GetTempPath(),"CatalogSuite",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);var file=Path.Combine(dir,a.Repo+"_Setup.exe");using var response=await http.GetAsync(offer.Url,HttpCompletionOption.ResponseHeadersRead);response.EnsureSuccessStatusCode();using(var src=await response.Content.ReadAsStreamAsync())using(var dst=File.Create(file)){var buffer=new byte[65536];long total=0;int count;while((count=await src.ReadAsync(buffer))>0){await dst.WriteAsync(buffer.AsMemory(0,count));total+=count;status.Text=$"Downloading {a.Name}: {total/1048576.0:N1} MB";}}if(!offer.Digest.StartsWith("sha256:",StringComparison.OrdinalIgnoreCase))throw new IOException("Release has no SHA-256 digest. Use the official release page instead.");using(var stream=File.OpenRead(file)){var hash=Convert.ToHexString(await SHA256.HashDataAsync(stream));if(!hash.Equals(offer.Digest[7..],StringComparison.OrdinalIgnoreCase))throw new IOException("Installer checksum mismatch.");}var info=new ProcessStartInfo(file){UseShellExecute=true};var existing=Find(a);if(existing!=null)info.Arguments="/DIR=\""+Path.GetDirectoryName(existing)+"\"";var proc=Process.Start(info)??throw new IOException("Installer failed to start.");if(a.Repo=="MediaCatalogStudioLauncher"){Close();return;}await proc.WaitForExitAsync();Refresh();status.Text=proc.ExitCode==0?"Installer completed.":"Installer exited with code "+proc.ExitCode;}finally{busy=false;}}
}

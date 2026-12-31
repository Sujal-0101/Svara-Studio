using System;
using System.Windows;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

partial class Studio {
 long edited,stored;
 double nextBackup=15000;
 bool writingBackup;
 string RecoveryDir{get{return System.IO.Path.Combine(folder,"Recovery");}}
 static string[] BackupList(string dir){
  return Directory.Exists(dir)?Directory.GetFiles(dir,"Draft-*.svara").OrderByDescending(File.GetLastWriteTimeUtc).ToArray():new string[0];
 }
 static void StoreRecovery(Song snapshot,string dir){
  Directory.CreateDirectory(dir);
  string target=System.IO.Path.Combine(dir,"Draft-"+Guid.NewGuid().ToString("N")+".svara");
  string scratch=target+".tmp";
  try{
   using(var file=File.Create(scratch))snapshot.Write(file);
   File.Move(scratch,target);
   foreach(string p in BackupList(dir).Where(p=>p!=target&&System.Text.RegularExpressions.Regex.IsMatch(System.IO.Path.GetFileName(p),@"^Draft-[0-9a-f]{32}\.svara$")).Skip(2))File.Delete(p);
  }finally{if(File.Exists(scratch))File.Delete(scratch);}
 }
 async void CheckBackup(){
  nextBackup=Now+2500;
  if(!dirty||stored==edited||writingBackup||capturing||a.HasTrack||renderingExport||savingStems||Get("noRecovery")==1)return;
  var snapshot=song.Copy();var dir=RecoveryDir;long id=edited;
  writingBackup=true;
  try{await Task.Run(()=>StoreRecovery(snapshot,dir));stored=id;}
  catch(Exception e){notice.Text="Recovery copy failed. Save manually. "+e.Message;}
  finally{writingBackup=false;nextBackup=Now+30000;}
 }
 void Recovery(){
  var d=Dialog("Local recovery",523);
  T(d,"These are the last three drafts across projects, saved during idle time. Each can include private recordings. Opening a draft creates an unsaved copy.",30,78,592,102,16,dim);
  string[] paths;
  try{paths=BackupList(RecoveryDir);}catch(Exception ex){T(d,ex.Message,31,185,591,80,16,red);return;}
  if(paths.Length==0)T(d,"No saved drafts yet.",31,198,581,41,17,mint);
  for(int i=0;i<Math.Min(3,paths.Length);i++){
   string p=paths[i];var file=new FileInfo(p);
   Btn(d,file.LastWriteTime.ToString("ddd dd MMM   HH:mm:ss")+"      /      "+(file.Length/1048576.0).ToString("F2")+" MB   /   Open copy",30,180+i*62,593,53,()=>{
    if(!CanLeaveSong())return;
    try{Song recovered;using(var f=File.OpenRead(p))recovered=Song.Read(f);ReplaceSong(recovered,"");dirty=true;edited++;notice.Text="Recovered a draft. Save to choose a new project file.";}
    catch(Exception ex){MessageBox.Show(this,ex.Message,"Recovery");}
   },sub,mint);
  }
  Btn(d,Get("noRecovery")==1?"Auto recovery off":"Auto recovery on",30,386,287,51,()=>{Set("noRecovery",Get("noRecovery")==1?0:1);Save();Recovery();});
  Btn(d,"Open local folder",330,386,292,51,()=>{try{Directory.CreateDirectory(RecoveryDir);System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(RecoveryDir){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message);}});
  T(d,"Switching recovery off leaves existing copies in the folder.",30,456,590,45,15,dim);
 }
 static List<double> CleanReadings(List<double> input,byte[] raw){
  var result=new List<double>(input);
  if(input.Count<8||raw.Length<input.Count*1920)return result;
  double[] levels=new double[input.Count];
  for(int i=0;i<input.Count;i++){
   double energy=0;
   for(int j=i*1920;j<(i+1)*1920;j+=8){double x=(short)(raw[j]|raw[j+1]<<8)/32768.0;energy+=x*x;}
   levels[i]=Math.Sqrt(energy/240);
  }
  var sorted=levels.OrderBy(v=>v).ToArray();
  double floor=sorted[input.Count/10],voice=sorted[input.Count*9/10];
  if(voice<.0004)return result;
  double gate=Math.Min(.12*voice,Math.Max(floor*1.8,voice*.014));
  for(int i=1;i<input.Count;i++)if(levels[i-1]<gate&&levels[i]<gate)result[i]=0;
  for(int i=4;i+4<input.Count;i++){
   double before=Math.Max(levels[i-4],levels[i-3]),after=Math.Max(levels[i+3],levels[i+4]);
   double trough=Math.Min(before,after)*.18;
   if(levels[i]<trough&&levels[i+1]<trough&&before>gate*2&&after>gate*2)result[i]=result[i+1]=0;
  }
  return result;
 }
}

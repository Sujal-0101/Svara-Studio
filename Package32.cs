using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;
class Package {
 const string lib="msi.dll";
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiOpenDatabase(string path,IntPtr mode,out uint h);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiDatabaseOpenView(uint db,string sql,out uint view);
 [DllImport(lib)]static extern int MsiViewExecute(uint v,uint rec);
 [DllImport(lib)]static extern int MsiViewFetch(uint v,out uint rec);
 [DllImport(lib)]static extern int MsiRecordReadStream(uint rec,int field,byte[] bytes,ref int count);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiRecordGetString(uint rec,int field,StringBuilder value,ref int size);
 [DllImport(lib)]static extern int MsiViewClose(uint v);
 [DllImport(lib)]static extern int MsiCloseHandle(uint v);
 [DllImport(lib)]static extern uint MsiCreateRecord(int fields);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiRecordSetStream(uint r,int field,string file);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiRecordSetString(uint r,int field,string value);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiGetSummaryInformation(uint h,string path,int count,out uint sum);
 [DllImport(lib,CharSet=CharSet.Unicode)]static extern int MsiSummaryInfoSetProperty(uint h,int prop,int type,int val,IntPtr time,string text);
 [DllImport(lib)]static extern int MsiSummaryInfoPersist(uint h);
 [DllImport(lib)]static extern int MsiDatabaseCommit(uint h);
 static uint db,sum;
 static void Ok(int code){if(code!=0)throw new Exception("Installer error "+code);}
 static void Sql(string sql,uint rec=0,bool query=false){
  sql=System.Text.RegularExpressions.Regex.Replace(sql,@"\b(Key|File|Registry|Condition|Shortcut|Action|Sequence|Icon|Media|Target|Component|Description|Source)\b(?!')",m=>"`"+m.Value+"`");
  uint v;try{Ok(MsiDatabaseOpenView(db,sql,out v));Ok(MsiViewExecute(v,rec));
   if(query){uint r;Ok(MsiViewFetch(v,out r));MsiCloseHandle(r);}
   MsiViewClose(v);MsiCloseHandle(v);
  }catch{Console.WriteLine(sql);throw;}
 }
 static void Row(string table,string fields,string values){Sql("INSERT INTO "+table+" ("+fields+") VALUES ("+values+")");}
 static void Prop(string key,string value){Row("Property","Property, Value","'"+key+"', '"+value+"'");}
 static void Str(int id,string s){Ok(MsiSummaryInfoSetProperty(sum,id,30,0,IntPtr.Zero,s));}
 static void Num(int id,int i){Ok(MsiSummaryInfoSetProperty(sum,id,id==1?2:3,i,IntPtr.Zero,null));}
 static void Blob(string table,string name,string path){
  uint rec=MsiCreateRecord(2);Ok(MsiRecordSetString(rec,1,name));Ok(MsiRecordSetStream(rec,2,path));Sql("INSERT INTO "+table+" (Name, Data) VALUES (?, ?)",rec);MsiCloseHandle(rec);
 }
 static int Main(){try{Create();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}
 static void Create(){
  string msi=Path.GetFullPath("Svara-Studio-3.2.msi");Ok(MsiOpenDatabase(msi,(IntPtr)3,out db));
  Ok(MsiGetSummaryInformation(db,null,14,out sum));Num(1,1252);Str(2,"Installation Database");Str(3,"Svara Studio");Str(4,"Svara");Str(7,"x64;1033");Str(9,Guid.NewGuid().ToString("B").ToUpperInvariant());Num(14,500);Num(15,10);Num(19,2);Ok(MsiSummaryInfoPersist(sum));MsiCloseHandle(sum);
  Sql("CREATE TABLE Property (Property CHAR(72) NOT NULL, Value CHAR(0) NOT NULL LOCALIZABLE PRIMARY KEY Property)");
  Prop("ProductCode","{8E32B72D-0D4C-4B2D-977C-A3E943D882DF}");Prop("UpgradeCode","{BF6C363C-65F1-4A27-BE3C-B4E4AE106CF7}");
  Prop("ProductName","Svara Studio");Prop("Manufacturer","Svara");Prop("ProductVersion","3.2.0");Prop("ProductLanguage","1033");Prop("INSTALLLEVEL","1");Prop("ARPNOMODIFY","1");Prop("ARPPRODUCTICON","Svara.exe");
  Sql("CREATE TABLE Directory (Directory CHAR(72) NOT NULL, Directory_Parent CHAR(72), DefaultDir CHAR(255) NOT NULL LOCALIZABLE PRIMARY KEY Directory)");
  string fields="Directory, Directory_Parent, DefaultDir";Row("Directory","Directory, DefaultDir","'TARGETDIR', 'SourceDir'");
  Row("Directory",fields,"'LocalAppDataFolder','TARGETDIR','.'");Row("Directory",fields,"'Apps','LocalAppDataFolder','Programs'");Row("Directory",fields,"'APPDIR','Apps','Svara'");Row("Directory",fields,"'ProgramMenuFolder','TARGETDIR','.'");
  Sql("CREATE TABLE Feature (Feature CHAR(38) NOT NULL, Feature_Parent CHAR(38), Title CHAR(64) LOCALIZABLE, Description CHAR(255) LOCALIZABLE, Display SHORT, Level SHORT NOT NULL, Directory_ CHAR(72), Attributes SHORT NOT NULL PRIMARY KEY Feature)");
  Row("Feature","Feature, Title, Display, Level, Directory_, Attributes","'Studio','Svara Studio',1,1,'APPDIR',0");
  Sql("CREATE TABLE Component (Component CHAR(72) NOT NULL, ComponentId CHAR(38), Directory_ CHAR(72) NOT NULL, Attributes SHORT NOT NULL, Condition CHAR(255), KeyPath CHAR(72) PRIMARY KEY Component)");
  Row("Component","Component, ComponentId, Directory_, Attributes, KeyPath","'App','{80A2B7DA-0751-4161-9345-87508388077A}','APPDIR',260,'Marker'");
  Sql("CREATE TABLE Registry (Registry CHAR(72) NOT NULL, Root SHORT NOT NULL, Key CHAR(255) NOT NULL LOCALIZABLE, Name CHAR(255) LOCALIZABLE, Value CHAR(0) LOCALIZABLE, Component_ CHAR(72) NOT NULL PRIMARY KEY Registry)");
  Row("Registry","Registry, Root, Key, Name, Value, Component_",@"'Marker',1,'Software\Svara\Studio','Version','3.2.0','App'");
  Sql("CREATE TABLE FeatureComponents (Feature_ CHAR(38) NOT NULL, Component_ CHAR(72) NOT NULL PRIMARY KEY Feature_, Component_)");
  Row("FeatureComponents","Feature_, Component_","'Studio','App'");
  Sql("CREATE TABLE File (File CHAR(72) NOT NULL, Component_ CHAR(72) NOT NULL, FileName CHAR(255) NOT NULL LOCALIZABLE, FileSize LONG NOT NULL, Version CHAR(72), Language CHAR(20), Attributes SHORT, Sequence SHORT NOT NULL PRIMARY KEY File)");
  Row("File","File, Component_, FileName, FileSize, Version, Attributes, Sequence","'Svara.exe','App','Svara.exe',"+new FileInfo("Svara.exe").Length+",'3.2.0.0',16384,1");
  Sql("CREATE TABLE Media (DiskId SHORT NOT NULL, LastSequence SHORT NOT NULL, DiskPrompt CHAR(64) LOCALIZABLE, Cabinet CHAR(255), VolumeLabel CHAR(32), Source CHAR(72) PRIMARY KEY DiskId)");
  Row("Media","DiskId, LastSequence, Cabinet","1,1,'#studio.cab'");
  Sql("CREATE TABLE Icon (Name CHAR(72) NOT NULL, Data OBJECT NOT NULL PRIMARY KEY Name)");
  Blob("Icon","Svara.exe","Svara.ico");Blob("_Streams","studio.cab","studio.cab");
  Sql("CREATE TABLE Shortcut (Shortcut CHAR(72) NOT NULL, Directory_ CHAR(72) NOT NULL, Name CHAR(128) NOT NULL LOCALIZABLE, Component_ CHAR(72) NOT NULL, Target CHAR(72) NOT NULL, Arguments CHAR(255), Description CHAR(255) LOCALIZABLE, Hotkey SHORT, Icon_ CHAR(72), IconIndex SHORT, ShowCmd SHORT, WkDir CHAR(72) PRIMARY KEY Shortcut)");
  Row("Shortcut","Shortcut, Directory_, Name, Component_, Target, Description, ShowCmd, WkDir","'StartSvara','ProgramMenuFolder','Svara|Svara Studio','App','[#Svara.exe]','Learn music and turn a hum into a song',1,'APPDIR'");
  Prop("SecureCustomProperties","PRIORSTUDIO");
  Sql("CREATE TABLE Upgrade (UpgradeCode CHAR(38) NOT NULL, VersionMin CHAR(20), VersionMax CHAR(20), Language CHAR(255), Attributes LONG NOT NULL, Remove CHAR(255), ActionProperty CHAR(72) NOT NULL PRIMARY KEY UpgradeCode, VersionMin, VersionMax, Language, Attributes)");
  Row("Upgrade","UpgradeCode, VersionMin, VersionMax, Attributes, ActionProperty","'{BF6C363C-65F1-4A27-BE3C-B4E4AE106CF7}','2.0.0','3.2.0',256,'PRIORSTUDIO'");
  Sql("CREATE TABLE CustomAction (Action CHAR(72) NOT NULL, Type SHORT NOT NULL, Source CHAR(72), Target CHAR(255) PRIMARY KEY Action)");
  Row("CustomAction","Action, Type, Source, Target","'OpenStudio',210,'Svara.exe','--welcome'");
  Sql("CREATE TABLE InstallExecuteSequence (Action CHAR(72) NOT NULL, Condition CHAR(255), Sequence SHORT PRIMARY KEY Action)");
  Sql("CREATE TABLE InstallUISequence (Action CHAR(72) NOT NULL, Condition CHAR(255), Sequence SHORT PRIMARY KEY Action)");
  foreach(var item in "FindRelatedProducts:25 CostInitialize:800 FileCost:900 CostFinalize:1000 ExecuteAction:1300".Split(' ')){
   var x=item.Split(':');Row("InstallUISequence","Action, Sequence","'"+x[0]+"',"+x[1]);}
  foreach(var item in "FindRelatedProducts:25 CostInitialize:800 FileCost:900 CostFinalize:1000 InstallValidate:1400 InstallInitialize:1500 RemoveExistingProducts:1510 ProcessComponents:1600 UnpublishFeatures:1800 RemoveRegistryValues:2600 RemoveShortcuts:3200 RemoveFiles:3500 RemoveFolders:3600 CreateFolders:3700 InstallFiles:4000 CreateShortcuts:4500 WriteRegistryValues:5000 RegisterUser:6000 RegisterProduct:6100 PublishFeatures:6300 PublishProduct:6400 InstallFinalize:6600".Split(' ')){
   var x=item.Split(':');Row("InstallExecuteSequence","Action, Sequence","'"+x[0]+"',"+x[1]);}
  Row("InstallUISequence","Action, Condition, Sequence","'OpenStudio','NOT REMOVE AND NOT UPGRADINGPRODUCTCODE AND UILevel = 5',1400");
  Ok(MsiDatabaseCommit(db));MsiCloseHandle(db);Ok(MsiOpenDatabase(msi,IntPtr.Zero,out db));
  foreach(var t in new[]{"File","Shortcut","Media","Component","InstallExecuteSequence","InstallUISequence","Upgrade","CustomAction","Property","Registry","_Streams"})Sql("SELECT * FROM "+t,0,true);
  uint view,rec;Ok(MsiDatabaseOpenView(db,"SELECT `Data` FROM `_Streams` WHERE `Name`='studio.cab'",out view));Ok(MsiViewExecute(view,0));Ok(MsiViewFetch(view,out rec));
  using(var stream=File.Create("embedded.cab")){
   byte[] bytes=new byte[4096];int count;
   do{count=bytes.Length;Ok(MsiRecordReadStream(rec,1,bytes,ref count));stream.Write(bytes,0,count);}while(count==bytes.Length);
  }
  MsiCloseHandle(rec);MsiViewClose(view);MsiCloseHandle(view);
  Ok(MsiDatabaseOpenView(db,"SELECT `Name`,`Directory_`,`Target` FROM `Shortcut`",out view));Ok(MsiViewExecute(view,0));Ok(MsiViewFetch(view,out rec));
  for(int i=1;i<=3;i++){int len=512;var text=new StringBuilder(len);Ok(MsiRecordGetString(rec,i,text,ref len));Console.WriteLine(text);}
  MsiCloseHandle(rec);MsiViewClose(view);MsiCloseHandle(view);
  MsiCloseHandle(db);Console.WriteLine("Verified MSI database "+msi);
 }
}

using SQLite;
using System.Text.Json;
using System.Globalization;
using System.Text;
namespace GWCWorkoutTracker;
public class Session {
 [PrimaryKey] public string Id {get;set;} = Guid.NewGuid().ToString();
 [Indexed] public string Day {get;set;} = DateTime.Today.ToString("yyyy-MM-dd");
 public string Data {get;set;} = "{}";
 public Dictionary<string,string> Values() => JsonSerializer.Deserialize<Dictionary<string,string>>(Data) ?? new();
}
public record Field(string Key,string Label,bool Numeric = true,bool Integer = false);
public record Exercise(string Name, Field[] Fields);
public static class Card {
 static Field F(string name,string label,bool integer=false) => new(name,label,true,integer);
 static Exercise E(string name,string metric) => new(name,new[]{F("minutes","Minutes"),F(metric.ToLowerInvariant(),metric)});
 public static readonly Exercise[] Exercises = {
 new("Treadmill",new[]{F("minutes","Minutes"),F("speed","Speed"),F("grade","Grade (%)")}), E("Bike","Level"), E("Arm Bike","Level"), E("Biostep","Level"), E("Dual Bike","Level"), E("NuStep","Level"), E("Elliptical","Level"), E("Stair Climber","Level"), E("Rower","Watts"), new("Isometrics",new[]{F("minutes","Minutes"),new Field("type","Type",false)})};
 public static readonly string[] Machines = {"1A Tricep Curl","1B Bicep Curl","2 Lat Pull Down","3 Leg Curl","4 Leg Extension","5 Chest Press","6 Pec/Delt","7 Leg Press","8 Shoulder Press"};
 public static readonly Field[] Strength = {F("sets","Sets",true),F("reps","Reps",true),F("weight","Weight (lb)")};
 public static readonly Field[] Vitals = {F("pre_sys","Pre BP systolic",true),F("pre_dia","Pre BP diastolic",true),F("pre_hr","Pre heart rate",true),F("post_sys","Post BP systolic",true),F("post_dia","Post BP diastolic",true),F("post_hr","Post heart rate",true),F("body_weight","Body weight (lb)"),new("notes","Notes",false)};
 public static IEnumerable<string> Keys() => Exercises.SelectMany(e=>e.Fields.Select(f=>e.Name+"/"+f.Key)).Concat(Machines.SelectMany(m=>Strength.Select(f=>m+"/"+f.Key))).Concat(Vitals.Select(f=>f.Key));
}
public static class Store {
 static readonly string PathName = Path.Combine(FileSystem.AppDataDirectory,"workouts.db3");
 static readonly SQLiteAsyncConnection Db = new(PathName);
 static readonly Lazy<Task> Init = new(async ()=> { await Db.CreateTableAsync<Session>(); });
 public static async Task<List<Session>> All() { await Init.Value; return await Db.Table<Session>().OrderByDescending(s=>s.Day).ToListAsync(); }
 public static async Task Save(Session s) { await Init.Value; await Db.InsertOrReplaceAsync(s); }
 public static async Task Delete(Session s) { await Init.Value; await Db.DeleteAsync(s); }
 static string Csv(string s) { if(s.Length>0 && "=+-@\t\r\n".Contains(s[0])) s="'"+s; return "\""+s.Replace("\"","\"\"")+"\""; }
 public static async Task<string> Export() { var keys=Card.Keys().ToArray(); var b=new StringBuilder(); b.AppendLine(string.Join(",",new[]{"Date","Session ID"}.Concat(keys).Select(Csv))); foreach(var s in await All()){var v=s.Values(); b.AppendLine(string.Join(",",new[]{s.Day,s.Id}.Concat(keys.Select(k=>v.GetValueOrDefault(k,""))).Select(Csv)));} var p=Path.Combine(FileSystem.CacheDirectory,$"workouts-{Guid.NewGuid():N}.csv"); await File.WriteAllTextAsync(p,b.ToString(),new UTF8Encoding(true)); return p; }
 public static async Task<string> Backup() { var p=Path.Combine(FileSystem.CacheDirectory,$"workouts-{Guid.NewGuid():N}.db3"); using var dest=new SQLiteConnection(p); dest.CreateTable<Session>(); dest.InsertAll(await All()); return p; }
 // Read and validate an exported backup without modifying the live database.
 public static async Task<List<Session>> ReadBackup(string path)
 {
     return await Task.Run(() => {
         using var source = new SQLiteConnection(path, SQLiteOpenFlags.ReadOnly);
         if (source.ExecuteScalar<string>("PRAGMA integrity_check") != "ok")
             throw new InvalidDataException("The backup database is damaged.");
         var columns = source.GetTableInfo("Session");
         if (!new[]{"Id", "Day", "Data"}.All(name => columns.Any(c => c.Name == name)))
             throw new InvalidDataException("Not a GWC workout backup.");
         var rows = source.Table<Session>().ToList();
         var ids = new HashSet<string>();
         foreach (var row in rows)
         {
             if (string.IsNullOrWhiteSpace(row.Id) || !ids.Add(row.Id) ||
                 !DateTime.TryParseExact(row.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                     DateTimeStyles.None, out _) ||
                 JsonSerializer.Deserialize<Dictionary<string,string>>(row.Data) is not { } values ||
                 values.Values.Any(v => v == null))
                 throw new InvalidDataException("Invalid workout record in backup.");
         }
         return rows;
     });
 }
 public static async Task<string> Restore(List<Session> rows)
 {
     await Init.Value;
     var folder = Path.Combine(FileSystem.AppDataDirectory, "SafetyBackups");
     Directory.CreateDirectory(folder);
     var safety = Path.Combine(folder, $"before-restore-{Guid.NewGuid():N}.db3");
     await Db.RunInTransactionAsync(conn => {
         using (var backup = new SQLiteConnection(safety))
         {
             backup.CreateTable<Session>();
             backup.InsertAll(conn.Table<Session>().ToList());
         }
         conn.DeleteAll<Session>();
         foreach (var row in rows) conn.Insert(row);
     });
     return safety;
 }
}

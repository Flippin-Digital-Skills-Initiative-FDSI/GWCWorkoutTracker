namespace GWCWorkoutTracker;
public class HomePage : ContentPage {
 readonly VerticalStackLayout history = new(){Spacing=8};
 readonly Label status = new();
 bool busy;
 public HomePage(){Title="GWC Workout Tracker"; var layout=new VerticalStackLayout{Padding=20,Spacing=12}; layout.Add(new Label{Text="Workout sessions",FontSize=26,FontAttributes=FontAttributes.Bold}); layout.Add(Button("New workout",async()=>await Navigation.PushAsync(new EditPage(new Session())))); layout.Add(Button("Export CSV",async()=>await ShareFile(await Store.Export(),"Export workout history"))); layout.Add(Button("Export SQLite backup",async()=>await ShareFile(await Store.Backup(),"Export database backup"))); layout.Add(Button("Restore SQLite Backup", RestoreBackup)); layout.Add(Button("Exit Application", ExitApplication)); layout.Add(status); layout.Add(history); Content=new ScrollView{Content=layout}; }
 Button Button(string title,Func<Task> action){var b=new Button{Text=title}; b.Clicked+=async(_,_)=>await Run(action);return b;}
 async Task Run(Func<Task> action){if(busy)return;busy=true;try{await action();}catch(Exception ex){await DisplayAlert("Error",ex.Message,"OK");}finally{busy=false;}}
 static Task ShareFile(string path,string title)=>Share.Default.RequestAsync(new ShareFileRequest{Title=title,File=new ShareFile(path)});
 protected override async void OnAppearing(){base.OnAppearing();await Run(RefreshHistory);}
 async Task RefreshHistory(){var rows=await Store.All();history.Clear();status.Text=$"{rows.Count} saved sessions";foreach(var s in rows){var v=s.Values();var minutes=Card.Exercises.Sum(e=>double.TryParse(v.GetValueOrDefault(e.Name+"/minutes"),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var n)?n:0);history.Add(Button($"{s.Day} • {minutes:0.#} min • {v.GetValueOrDefault("body_weight","—")} lb",async()=>await Navigation.PushAsync(new EditPage(s,true))));}}
 private async Task RestoreBackup()
 {
     var file = await FilePicker.Default.PickAsync(new PickOptions
     {
         PickerTitle = "Select a GWC SQLite backup"
     });
     if (file == null) return;
     var temp = Path.Combine(FileSystem.CacheDirectory, $"restore-{Guid.NewGuid():N}.db3");
     try
     {
         using (var input = await file.OpenReadAsync())
         using (var output = File.Create(temp))
             await input.CopyToAsync(output);
         var rows = await Store.ReadBackup(temp);
         if (!await DisplayAlert("Restore SQLite Backup",
             $"Replace ALL current workouts with {rows.Count} sessions from this backup? A safety backup will be created first.",
             "Restore", "Cancel")) return;
         var safety = await Store.Restore(rows);
         await RefreshHistory();
         if (await DisplayAlert("Restore complete",
             $"{rows.Count} sessions restored. A safety backup is saved in the app's private storage. Export it now?",
             "Export safety backup", "Done"))
             await ShareFile(safety, "Export pre-restore backup");
     }
     finally { if (File.Exists(temp)) File.Delete(temp); }
 }
 private async Task ExitApplication()
 {
#if IOS
     await DisplayAlert("Exit Application", "To exit, use your iPhone's Home gesture or Home button.", "OK");
#else
     if (!await DisplayAlert("Exit Application", "Are you sure you want to exit the application?", "Yes", "No")) return;
#if ANDROID
     var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
     if (activity != null)
     {
         var intent = new Android.Content.Intent(Android.Content.Intent.ActionMain);
         intent.AddCategory(Android.Content.Intent.CategoryHome);
         intent.SetFlags(Android.Content.ActivityFlags.NewTask);
         activity.StartActivity(intent);
         activity.FinishAndRemoveTask();
     }
#elif WINDOWS
     Microsoft.Maui.Controls.Application.Current?.Quit();
#endif
#endif
 }
}

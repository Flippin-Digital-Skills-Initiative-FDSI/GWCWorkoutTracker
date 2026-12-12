# GWC Workout Tracker
Unofficial personal workout log based on the supplied Getterman Wellness Center card. C# code-only MAUI UI, SQLite local storage, Android and iOS. No account or cloud service.

## Build in Visual Studio 2022
1. Update VS 2022 to 17.14 and install the .NET Multi-platform App UI development workload, .NET 9 SDK and matching MAUI 9 workloads. Restore NuGet packages. Open GWCWorkoutTracker.sln.
2. Select Android emulator or USB-debugging-enabled Android device and Debug / Run. For iOS, pair to a Mac with a compatible Xcode version and MAUI workload, configure signing and select an iOS simulator or device. A physical iPhone or distribution may require Apple provisioning and developer membership.
3. .NET MAUI 9 is a legacy, out-of-support target as of December 2026, selected for VS 2022 compatibility. Current store submission requirements may require a newer IDE, SDK and Xcode. Do not assume store readiness.

## Use
New workout opens the card fields. Blank fields mean not performed/not measured. Save, then tap a history row to review or edit. Multiple sessions per date are allowed. CSV export shares a wide table (one row per session); SQLite backup exports a separate consistent database snapshot. Use the OS share sheet to save files to a location of your choice. No restore UI is provided. Export regularly before uninstalling. Body and machine weights assumed pounds; speed unit is user-consistent. Each strength exercise stores one sets/reps/weight combination, as on the card.

## Storage and source
Session table: Id (text primary key), Day (indexed ISO date), Data (JSON text containing card fields). Store.cs defines schema, card fields, and export. EditPage.cs is the entry screen; HomePage.cs is history/export. Data is stored in the app private directory, not separately encrypted. Exports contain personal health information; protect them. No medical interpretation is provided.

## Verification checklist (not executed here)
Build both targets; enter a session with treadmill, strength and vitals; save and reopen after app restart; edit and verify no duplicate; create a second session on the same day; export CSV and open in Excel; inspect SQLite backup; test blank, invalid and decimal values; test delete/cancel; test on physical phones. No .NET SDK or mobile emulator was available in the generation environment, so compilation and device behavior are unverified.
